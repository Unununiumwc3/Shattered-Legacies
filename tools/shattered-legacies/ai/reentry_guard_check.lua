-- Checks src/Warcraft.Cartographer/Lua/ReentryGuard.lua against mocked Warcraft natives (no game needed).
-- usage: texlua tools/shattered-legacies/ai/reentry_guard_check.lua src/Warcraft.Cartographer/Lua/ReentryGuard.lua
local shimPath = arg[1]

local nextId = 1000
local function handle(t) nextId = nextId + 1; t.hid = nextId; return t end

EVENT_PLAYER_UNIT_ISSUED_POINT_ORDER = handle({ name = "pointorder" })
EVENT_PLAYER_UNIT_DEATH = handle({ name = "death" })
EVENT_PLAYER_UNIT_ISSUED_ORDER = handle({ name = "order" })

local P = { handle({ id = 0 }), handle({ id = 3 }) }
function Player(i) for _, p in ipairs(P) do if p.id == i then return p end end end
function GetHandleId(h) return type(h) == "table" and h.hid or 0 end
function GetPlayerId(p) return p.id end

local registry = {}      -- event -> list of triggers
local ctx = {}           -- context stack: {unit=, event=, order=, abil=}
local files = {}
local preload = {}
local sleeping = {}
local clockT = 0

function CreateTrigger() return handle({ actions = {}, conds = {} }) end
function TriggerRegisterPlayerUnitEvent(t, p, e, f)
  registry[e] = registry[e] or {}
  table.insert(registry[e], t)
end
function TriggerAddAction(t, f) assert(type(f) == "function", "action must be a function"); table.insert(t.actions, f); return {} end
local condCache = {}
function Condition(f) if f == nil then return nil end; condCache[f] = condCache[f] or handle({ fn = f }); return condCache[f] end
function Filter(f) return Condition(f) end
function TriggerAddCondition(t, c) table.insert(t.conds, c) end
function GetTriggerUnit() local c = ctx[#ctx]; return c and c.unit end
function GetTriggerEventId() local c = ctx[#ctx]; return c and c.event end
function GetIssuedOrderId() local c = ctx[#ctx]; return (c and c.order) or 0 end
function GetSpellAbilityId() local c = ctx[#ctx]; return (c and c.abil) or 0 end
function GetEventDamageSource() return nil end
function GetKillingUnit() return nil end
function GetFilterUnit() return nil end
function GetEnumUnit() return nil end
function GetUnitTypeId(u) return u.typeId end
function GetOwningPlayer(u) return u.owner end
function GetUnitX(u) return u.x end
function GetUnitY(u) return u.y end
function CreateTimer() return handle({}) end
local timers = {}
function TimerStart(t, d, p, f) t.fn = f; table.insert(timers, t) end
function TimerGetElapsed(t) return clockT end
function PreloadGenClear() preload = {} end
function PreloadGenStart() end
function Preload(s) table.insert(preload, s) end
local writes = 0
function PreloadGenEnd(path)
  files[path] = preload
  writes = writes + 1
  if not preload[1]:find("new max", 1, true) then print("  [file " .. path .. "] " .. preload[1]) end
end
function TriggerSleepAction(s) coroutine.yield("sleep") end

-- the engine: fire an event synchronously, actions in their own coroutine (like Reforged), errors swallowed
local function fire(e, u, orderId)
  for _, t in ipairs(registry[e] or {}) do
    table.insert(ctx, { unit = u, event = e, order = orderId or 0 })
    local pass = true
    for _, c in ipairs(t.conds) do
      local ok, r = pcall(c.fn)
      if not ok then print("  engine: condition error: " .. tostring(r)); pass = false elseif not r then pass = false end
    end
    if pass then
      for _, a in ipairs(t.actions) do
        local co = coroutine.create(a)
        local ok, r = coroutine.resume(co)
        if not ok then print("  engine: action error: " .. tostring(r))
        elseif coroutine.status(co) == "suspended" then table.insert(sleeping, { co = co, ctx = { unit = u, event = e, order = orderId or 0 } }) end
      end
    end
    table.remove(ctx)
  end
end
function IssuePointOrder(u, o, x, y) fire(EVENT_PLAYER_UNIT_ISSUED_POINT_ORDER, u, o); return true end
function IssueImmediateOrder(u, o) fire(EVENT_PLAYER_UNIT_ISSUED_ORDER, u, o); return true end
function KillUnit(u) fire(EVENT_PLAYER_UNIT_DEATH, u) end
function SetWidgetLife(u, v) if v <= 0 then fire(EVENT_PLAYER_UNIT_DEATH, u) end end

local function runTimers() local list = timers; timers = {}; for _, t in ipairs(list) do if t.fn then t.fn() end end end
local function wake() local list = sleeping; sleeping = {}; for _, s in ipairs(list) do table.insert(ctx, s.ctx); assert(coroutine.resume(s.co)); table.remove(ctx) end end

dofile(shimPath)   -- the shim wraps the globals defined above

local footman = { typeId = ("hfoo"):byte(1) << 24 | ("hfoo"):byte(2) << 16 | ("hfoo"):byte(3) << 8 | ("hfoo"):byte(4), owner = P[2], x = 100.4, y = -200.7 }

local function helperIssueOrder(u)
  IssuePointOrder(u, 851983, 0, 0)
end

print("TEST 1: runaway order recursion is cut at 24 and logged with multi-frame caller + order id")
local t1 = CreateTrigger()
TriggerRegisterPlayerUnitEvent(t1, P[2], EVENT_PLAYER_UNIT_ISSUED_POINT_ORDER, nil)
TriggerAddAction(t1, function() helperIssueOrder(GetTriggerUnit()) end)   -- re-issues via helper on every order
local tm = CreateTimer()
TimerStart(tm, 0.25, true, function() IssuePointOrder(footman, 851983, 1, 1) end)
runTimers()
local f = files["ShatteredLegacies\\WLAI_reentry.txt"]
print("  depth after unwinding: " .. ReentryGuard.Depth() .. ", max " .. ReentryGuard.Max() .. ", cuts " .. ReentryGuard.Cuts() .. ", files written " .. writes)
assert(ReentryGuard.Depth() == 0 and ReentryGuard.Cuts() == 1 and ReentryGuard.Max() == 24)
local hasChain, hasOrd = false, false
for i = 1, #f do
  if f[i]:find(" <- ", 1, true) then hasChain = true end
  if f[i]:find("ord=851983", 1, true) then hasOrd = true end
end
assert(hasChain, "expected multi-frame caller chain (' <- ') in viaSite")
assert(hasOrd, "expected trigger order detail ('ord=851983')")
for i = 1, 5 do print("  | " .. f[i]) end
print("  | ...")
for i = #f - 3, #f do print("  | " .. f[i]) end

t1.actions = {}

print("TEST 2: an error inside a nested action leaves the depth at 0")
local t2 = CreateTrigger()
TriggerRegisterPlayerUnitEvent(t2, P[2], EVENT_PLAYER_UNIT_DEATH, nil)
TriggerAddAction(t2, function() error("boom") end)
TimerStart(CreateTimer(), 1, false, function() KillUnit(footman) end)
runTimers()
print("  depth " .. ReentryGuard.Depth())
assert(ReentryGuard.Depth() == 0)
t2.actions = {}

print("TEST 3: TriggerSleepAction inside a nested action keeps depth right and depth=0 never underflows")
local t3 = CreateTrigger()
TriggerRegisterPlayerUnitEvent(t3, P[2], EVENT_PLAYER_UNIT_ISSUED_ORDER, nil)
local stage = {}
TriggerAddAction(t3, function()
  stage[#stage + 1] = "before sleep depth=" .. ReentryGuard.Depth()
  TriggerSleepAction(1)
  stage[#stage + 1] = "after sleep depth=" .. ReentryGuard.Depth()
end)
TimerStart(CreateTimer(), 1, false, function() IssueImmediateOrder(footman, 851972) end)
runTimers()
stage[#stage + 1] = "timer done depth=" .. ReentryGuard.Depth()
wake()
stage[#stage + 1] = "woken depth=" .. ReentryGuard.Depth()
print("  " .. table.concat(stage, " | "))
assert(stage[1] == "before sleep depth=2" and stage[2] == "timer done depth=0"
  and stage[3] == "after sleep depth=1" and stage[4] == "woken depth=0")
-- sleep at depth 0 must not underflow to -1
local co0 = coroutine.create(function() TriggerSleepAction(1) end)
assert(coroutine.resume(co0))
assert(ReentryGuard.Depth() == 0)
assert(coroutine.resume(co0))
assert(ReentryGuard.Depth() == 0)
t3.actions = {}

print("TEST 4: Condition(f) returns the same boolexpr for the same f; conditions still filter")
local cf = function() return GetTriggerUnit() ~= nil end
assert(Condition(cf) == Condition(cf))
local t4 = CreateTrigger()
TriggerRegisterPlayerUnitEvent(t4, P[2], EVENT_PLAYER_UNIT_DEATH, nil)
local ran = 0
TriggerAddCondition(t4, Condition(function() return false end))
TriggerAddAction(t4, function() ran = ran + 1 end)
KillUnit(footman)
assert(ran == 0)
t4.actions = {}
t4.conds = {}

print("TEST 5: SetWidgetLife(u, 0) death recursion is tracked and cut cleanly")
local t5 = CreateTrigger()
TriggerRegisterPlayerUnitEvent(t5, P[2], EVENT_PLAYER_UNIT_DEATH, nil)
TriggerAddAction(t5, function() SetWidgetLife(GetTriggerUnit(), 0) end)
TimerStart(CreateTimer(), 1, false, function() SetWidgetLife(footman, 0) end)
runTimers()
assert(ReentryGuard.Depth() == 0 and ReentryGuard.Cuts() == 2)
t5.actions = {}

print("  ok")
print("ALL TESTS PASSED")

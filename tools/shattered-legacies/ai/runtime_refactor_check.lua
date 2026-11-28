-- From repo root: texlua tools/shattered-legacies/ai/runtime_refactor_check.lua artifacts/war3map.lua
-- Executes the generated Lua, including exception paths and lifecycle cleanup.
dofile('tools/shattered-legacies/ai/startup_check.lua')
local function method(class, name)
  for _, m in ipairs(class.__metadata__.methods) do if m[1] == name then return m[3] end end
  error('missing method: '..name)
end
local trace = MacroTools.Utils.RuntimeTrace
local events = {}
trace.Observer = function(s) events[#events+1] = s end
trace.Enter('outer'); trace.Enter('inner'); trace.Exit(); trace.Exit()
assert(#trace.Stack == 0 and trace.MaxDepth == 2)
assert(events[1]:find('depth=1 begin outer') and events[4]:find('depth=0 end outer'))
trace.Observer = function() error('diagnostic writer failed') end
trace.Enter('writer failure'); trace.Exit()
assert(#trace.Stack == 0 and trace.ObserverErrors == 2, 'diagnostics aborted gameplay')
trace.Observer = function(s) events[#events+1] = s end
MacroTools.Utils.Logger.LogError = function() end
local cb = MacroTools.GameTime.TurnCallback(1, 1, 1, function() error('callback failed') end, nil, 'test callback')
assert(cb:Advance(1) and #trace.Stack == 0, 'failed callback did not unwind')
local conditional = MacroTools.GameTime.TurnCallback(1, 1, 1, function() error('not due') end, function() return false end, 'condition')
assert(not conditional:Advance(1) and #trace.Stack == 0, 'false condition did not unwind')
print('Trace nesting, writer failure, callback exception and early return passed')

local portals = WarcraftLegacies.Source.Ai.AiPortals
local created, destroyed, cleared = 0, 0, 0
GetUnitTypeId = function(u) return u.id end
GetUnitState = function(u) return u.life end
GetUnitX = function(u) return u.x end
GetUnitY = function(u) return u.y end
Rect = function(a,b,c,d) return {a=a,b=b,c=c,d=d} end
SetRect = function(r,a,b,c,d) r.a,r.b,r.c,r.d=a,b,c,d end
GetRectCenterX = function(r) return (r.a+r.c)/2 end
GetRectCenterY = function(r) return (r.b+r.d)/2 end
CreateRegion = function() created=created+1; return {} end
RegionAddRect = function(r,b) r.x,r.y=GetRectCenterX(b),GetRectCenterY(b) end
RegionClearRect = function() cleared=cleared+1 end
CreateTrigger = function() return {} end
TriggerAddAction = function() end
TriggerRegisterEnterRegion = function(t,r) t.region=r end
RemoveRegion = function() destroyed=destroyed+1 end
DestroyTrigger = function() end
RemoveRect = function() end
local gate={id=1,life=100,x=100,y=200}
portals.Watch(gate); portals.Watch(gate)
assert(created==1 and cleared==0)
gate.x=500; portals.Watch(gate)
assert(created==1 and cleared==1, 'moving gate leaked or retained its old region')
gate.id=0; portals.Clean()
assert(destroyed==1, 'removed gate region leaked')
gate.id=1; portals.Watch(gate)
assert(created==2, 'removed gate remained in watcher registry')
print('Portal movement, duplicate registration, removal and re-registration passed')

local ai=WarcraftLegacies.Source.Ai
local scheduler=ai.AiScheduler
local slots={}
local current=0
ai.SimpleBot={BotBreak=false, OpUnits=0, WaveOps=0, ProdOps=0, OrdersIssued=0, Safe=function(_,run) run() end}
scheduler.Enforce=true
scheduler.LastSlotOps=401
for i=1,3 do
  scheduler.Add('work '..i, 1, 0, function()
    slots[current]=(slots[current] or 0)+1
    ai.SimpleBot.OpUnits=400
  end, true)
end
local tick=method(scheduler,'OnSlot')
for i=1,5 do current=i; tick() end
assert(slots[1]==nil and slots[2]==1 and slots[3]==1 and slots[4]==1 and slots[5]==1,
  'scheduler drained the entire backlog or executed a task twice')
print('Scheduler backlog stays bounded and carried tasks are not duplicated')

-- Default checkpoints stay lightweight; intensive modes preserve the active frame.
local function setUpvalue(fn,name,value)
  for i=1,100 do
    local key=debug.getupvalue(fn,i)
    if key==name then debug.setupvalue(fn,i,value); return end
  end
  error('missing upvalue: '..name)
end
local output={}
local writes=0
I2S=tostring
R2I=math.floor
GetLocalPlayer=function() return 1 end
PreloadGenClear=function() output={} end
PreloadGenStart=function() end
Preload=function(s) output[#output+1]=s end
PreloadGenEnd=function(path) assert(path=='WLAI_checkpoint.txt');writes=writes+1 end
ai.SimpleBot.TaskRing=System.Array(System.String)(128)
ai.SimpleBot.TaskRingPos=0
ai.SimpleBot.TimeTag=function() return '01:00' end
ai.SimpleBot.getClock=function() return 60 end
local observe=method(ai.AiDebug,'OnTrace')
setUpvalue(observe,'_autoDumpFor',1)
trace.Observer=observe
trace.Enter('combat');trace.Exit()
assert(writes==0, 'boundary mode wrote a file for an ordinary task')
trace.Enter('turn:1')
trace.Enter('turn-callback:sample');trace.Exit()
trace.Exit()
assert(writes==2, 'boundary mode should write exactly twice per turn')
setUpvalue(observe,'_traceMode','turn')
trace.Enter('turn-callback:sample')
assert(writes==3 and output[#output]:find('active 0 turn%-callback:sample'), 'writes='..writes..' output='..table.concat(output,' | ')..' observerErrors='..trace.ObserverErrors)
trace.Exit()
assert(writes==4 and #trace.Stack==0)
GetLocalPlayer=function() return 2 end
trace.Enter('turn:2');trace.Exit()
assert(writes==4, 'diagnostic file written on another player client')
assert(trace.ObserverErrors==2, 'checkpoint writer unexpectedly threw')
print('Checkpoint modes, active frames and local-only file writes passed')

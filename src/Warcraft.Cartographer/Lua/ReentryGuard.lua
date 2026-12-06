-- ReentryGuard.lua -- freeze hunt (tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md, "Proton: is the game thread alive?")
--
-- MUST run before any other code of war3map.lua (AdvancedMapBuilder puts it first; SL_REENTRY_GUARD=0 leaves it out).
--
-- What it measures: how deeply engine callbacks nest. Many natives fire their event synchronously:
--   IssueXOrder -> ISSUED_ORDER, KillUnit / lethal UnitDamageTarget / SetWidgetLife -> DEATH,
--   UnitDamageTarget -> DAMAGED, SetUnitOwner -> CHANGE_OWNER, SetUnitPosition / CreateUnit / ShowUnit -> ENTER_REGION,
--   SelectHeroSkill -> HERO_SKILL, UnitAddItem -> items, ...
-- The Lua handlers of that event run before the native returns. If a handler calls such a native again, the main
-- thread's native stack grows by one engine + Lua frame per level. Lua's own "C stack overflow" check does not see
-- this (each trigger action starts its own coroutine), so a runaway chain ends in a native stack overflow: a crash on
-- Windows, and under Proton/Wine only the main thread dies -- the window stays up and the game looks frozen.
--
-- Output: CustomMapData\ShatteredLegacies\WLAI_reentry.txt
--   * once at the first callback ("armed") -- proves the guard is loaded
--   * every time the nesting depth reaches a new maximum >= LOG_FROM ("new max")
--   * when a callback deeper than CUT_AT is refused ("CUT #n"; first cut and every 100th)
-- Each file lists every active level: callback kind, event, unit (type/owner@x,y), where the callback was registered
-- (war3map.lua line), trigger detail (abil/ord/src/killer from depth >= SITE_FROM), and under it "->" the native that
-- level was calling when the next level started (with up to 4 caller frames in war3map.lua from depth >= SITE_FROM so
-- handlers dispatched via WCSharp.Events / UnitExtensions still name the real C# caller).
--
-- CUT_AT > 0 skips callbacks deeper than CUT_AT (actions do nothing, conditions / filters return false). That turns a
-- fatal runaway chain into a logged event; the cut is the same on every client. 0 disables cutting.
-- Tested against mocked natives: tools/shattered-legacies/ai/reentry_guard_check.lua.
do
  local LOG_FROM = 6
  local CUT_AT = 24
  local SITE_FROM = 3
  local CALLER_FRAMES = 4
  local FILE = "ShatteredLegacies\\WLAI_reentry.txt"

  local G = _G
  local pcall, error, type, tostring, pairs, ipairs = pcall, error, type, tostring, pairs, ipairs
  local setmetatable, floor, char, fmt = setmetatable, math.floor, string.char, string.format
  local concat, unpack = table.concat, table.unpack

  local depth, maxDepth, cuts, writes = 0, 0, 0, 0
  local kind, site, ev, un, extra = {}, {}, {}, {}, {}  -- per level: callback kind, reg site, event, unit, detail
  local via, viaUnit, viaSite = {}, {}, {}              -- per level: wrapped native being called from that level
  local clock

  local nat = {}
  for _, n in ipairs({ "GetTriggerUnit", "GetTriggerEventId", "GetFilterUnit", "GetEnumUnit", "GetHandleId",
                       "GetUnitTypeId", "GetOwningPlayer", "GetPlayerId", "GetUnitX", "GetUnitY",
                       "GetSpellAbilityId", "GetIssuedOrderId", "GetEventDamageSource", "GetKillingUnit",
                       "CreateTimer", "TimerStart", "TimerGetElapsed",
                       "PreloadGenClear", "PreloadGenStart", "Preload", "PreloadGenEnd" }) do
    nat[n] = G[n]
  end

  -- "war3map.lua:1234" of a caller further up the stack ("" when unknown)
  local function where(level)
    local _, m = pcall(error, "", level)
    if type(m) ~= "string" then return "" end
    return (m:gsub(":%s*$", ""))
  end

  -- Up to maxFrames distinct non-empty caller lines starting at startLevel (exposes C# callers behind WCSharp.Events)
  local function whereStack(startLevel, maxFrames)
    local frames = {}
    local last = nil
    for lv = startLevel, startLevel + 7 do
      local s = where(lv)
      if s ~= "" and s ~= last then
        frames[#frames + 1] = s
        last = s
        if #frames >= maxFrames then break end
      end
    end
    if #frames == 0 then return nil end
    return concat(frames, " <- ")
  end

  local function fourcc(id)
    if type(id) ~= "number" or id == 0 then return "0" end
    id = floor(id)
    return char((id >> 24) & 255, (id >> 16) & 255, (id >> 8) & 255, id & 255)
  end

  local function unitText(u)
    if u == nil then return "-" end
    local ok, s = pcall(function()
      local t = nat.GetUnitTypeId(u)
      if t == 0 then return "gone" end
      return fourcc(t) .. "/P" .. tostring(nat.GetPlayerId(nat.GetOwningPlayer(u))) .. "@"
        .. tostring(floor(nat.GetUnitX(u))) .. "," .. tostring(floor(nat.GetUnitY(u)))
    end)
    return ok and s or "?"
  end

  local function triggerExtra()
    local parts = {}
    if nat.GetSpellAbilityId then
      local ok, id = pcall(nat.GetSpellAbilityId)
      if ok and type(id) == "number" and id ~= 0 then
        parts[#parts + 1] = "abil=" .. fourcc(id)
      end
    end
    if nat.GetIssuedOrderId then
      local ok, oid = pcall(nat.GetIssuedOrderId)
      if ok and type(oid) == "number" and oid ~= 0 then
        parts[#parts + 1] = "ord=" .. tostring(floor(oid))
      end
    end
    if nat.GetEventDamageSource then
      local ok, src = pcall(nat.GetEventDamageSource)
      if ok and src ~= nil then
        parts[#parts + 1] = "src=" .. unitText(src)
      end
    end
    if nat.GetKillingUnit then
      local ok, killer = pcall(nat.GetKillingUnit)
      if ok and killer ~= nil then
        parts[#parts + 1] = "killer=" .. unitText(killer)
      end
    end
    if #parts == 0 then return nil end
    return concat(parts, " ")
  end

  local evName
  local function eventName(e)
    if e == nil then return "-" end
    if not evName then
      evName = {}
      for k, v in pairs(G) do
        if type(k) == "string" and k:sub(1, 6) == "EVENT_" and v ~= nil and type(v) ~= "function" then
          local ok, id = pcall(nat.GetHandleId, v)
          if ok and id and (evName[id] == nil or #k < #evName[id]) then evName[id] = k end
        end
      end
    end
    local ok, id = pcall(nat.GetHandleId, e)
    if not ok then return "?" end
    return evName[id] or ("event#" .. tostring(id))
  end

  local function now()
    if clock then return nat.TimerGetElapsed(clock) end
    return -1
  end

  local function write(d, why)
    writes = writes + 1
    local L = {}
    L[#L + 1] = "WLAI reentry " .. why .. " depth=" .. d .. " max=" .. maxDepth .. " cuts=" .. cuts .. " writes="
      .. writes .. " t=" .. fmt("%.2f", now()) .. " LOG_FROM=" .. LOG_FROM .. " CUT_AT=" .. CUT_AT
    for i = 1, d do
      local line = fmt("%2d %-10s %-38s unit=%s reg=%s", i, tostring(kind[i]), eventName(ev[i]), unitText(un[i]),
        tostring(site[i]))
      if extra[i] then line = line .. " " .. extra[i] end
      L[#L + 1] = line
      if via[i] then
        L[#L + 1] = "     -> " .. via[i] .. " " .. unitText(viaUnit[i]) .. (viaSite[i] and (" at " .. viaSite[i]) or "")
      end
    end
    nat.PreloadGenClear()
    nat.PreloadGenStart()
    for i = 1, #L do
      local s = L[i]
      while #s > 200 do
        nat.Preload(s:sub(1, 200))
        s = "  ~" .. s:sub(201)
      end
      nat.Preload(s)
    end
    nat.PreloadGenEnd(FILE)
  end

  local function arm()
    clock = nat.CreateTimer()
    nat.TimerStart(clock, 1000000.0, false, nil)
    write(0, "armed")
  end

  -- wrap an engine callback: count depth, remember what this level is, refuse to go deeper than CUT_AT
  local function wrapCb(fn, k, s, getUnit, isTrig, onCut)
    return function(...)
      if not clock then arm() end
      local d = depth + 1
      if CUT_AT > 0 and d > CUT_AT then
        cuts = cuts + 1
        if cuts == 1 or cuts % 100 == 0 then
          kind[d], site[d] = k .. "(CUT)", s
          ev[d] = isTrig and nat.GetTriggerEventId() or nil
          un[d] = getUnit and getUnit() or nil
          extra[d] = isTrig and triggerExtra() or nil
          via[d] = nil
          write(d, "CUT #" .. cuts)
        end
        return onCut
      end
      depth = d
      kind[d], site[d] = k, s
      ev[d] = isTrig and nat.GetTriggerEventId() or nil
      un[d] = getUnit and getUnit() or nil
      extra[d] = (isTrig and d >= SITE_FROM) and triggerExtra() or nil
      via[d] = nil
      if d > maxDepth then
        maxDepth = d
        if d >= LOG_FROM then write(d, "new max") end
      end
      local ok, r = pcall(fn, ...)
      if depth > 0 then depth = depth - 1 end -- relative: stays right across TriggerSleepAction
      if not ok then error(r, 0) end
      return r
    end
  end

  -- one wrapper per (function, kind): Filter(f) / Condition(f) keep returning the same boolexpr for the same f
  local cache = setmetatable({}, { __mode = "k" })
  local function cached(fn, k, getUnit, isTrig, onCut)
    local t = type(fn)
    if t ~= "function" and t ~= "table" then return fn end
    local byKind = cache[fn]
    if not byKind then
      byKind = {}
      cache[fn] = byKind
    end
    local w = byKind[k]
    if not w then
      w = wrapCb(fn, k, where(5), getUnit, isTrig, onCut) -- 5 = the map code that called the registrar
      byKind[k] = w
    end
    return w
  end

  local function replace(name, make)
    local orig = G[name]
    if type(orig) == "function" then G[name] = make(orig) end
  end

  -- callback registrars
  replace("TriggerAddAction", function(orig)
    return function(t, f) return orig(t, cached(f, "action", nat.GetTriggerUnit, true, nil)) end
  end)
  replace("Condition", function(orig)
    return function(f) return orig(cached(f, "condition", nat.GetTriggerUnit, true, false)) end
  end)
  replace("Filter", function(orig)
    return function(f) return orig(cached(f, "filter", nat.GetFilterUnit, false, false)) end
  end)
  replace("TimerStart", function(orig)
    return function(t, timeout, periodic, f) return orig(t, timeout, periodic, cached(f, "timer", nil, false, nil)) end
  end)

  -- natives that fire events synchronously (or run callbacks): remember them as "via" of the calling level
  local function viaWrap(name, unitFirst, cbIndex, cbKind, cbUnit)
    replace(name, function(orig)
      return function(...)
        local d = depth
        via[d] = name
        viaUnit[d] = unitFirst and (...) or nil
        viaSite[d] = (d >= SITE_FROM) and whereStack(5, CALLER_FRAMES) or nil
        local a, b
        if cbIndex then
          local args = { ... }
          args[cbIndex] = cached(args[cbIndex], cbKind, cbUnit, false, nil)
          a, b = orig(unpack(args, 1, cbIndex))
        else
          a, b = orig(...)
        end
        via[d] = nil
        return a, b
      end
    end)
  end

  for _, n in ipairs({
    "IssueImmediateOrder", "IssueImmediateOrderById", "IssuePointOrder", "IssuePointOrderById", "IssuePointOrderLoc",
    "IssuePointOrderByIdLoc", "IssueTargetOrder", "IssueTargetOrderById", "IssueInstantPointOrder",
    "IssueInstantPointOrderById", "IssueInstantTargetOrder", "IssueInstantTargetOrderById", "IssueBuildOrder",
    "IssueBuildOrderById", "BlzQueueImmediateOrderById", "BlzQueuePointOrderById", "BlzQueueTargetOrderById",
    "BlzQueueInstantPointOrderById", "BlzQueueInstantTargetOrderById", "BlzQueueBuildOrderById",
    "SetUnitPosition", "SetUnitPositionLoc", "SetUnitX", "SetUnitY", "ShowUnit", "PauseUnit", "SetUnitOwner",
    "SetUnitInvulnerable", "SetUnitPathing", "KillUnit", "RemoveUnit", "SetWidgetLife", "SetUnitState",
    "UnitDamageTarget", "UnitDamagePoint", "ReviveHero", "ReviveHeroLoc", "SetHeroLevel", "AddHeroXP", "SetHeroXP",
    "SelectHeroSkill", "UnitAddItem", "UnitAddItemById", "UnitAddItemToSlotById", "UnitRemoveItem",
    "UnitRemoveItemFromSlot", "UnitDropItemPoint", "UnitDropItemSlot", "UnitDropItemTarget",
    "UnitAddAbility", "UnitRemoveAbility", "UnitApplyTimedLife", "BlzUnitDisableAbility",
    "SetUnitAbilityLevel", "IncUnitAbilityLevel", "DecUnitAbilityLevel",
    "BlzSetUnitSkin", "WaygateActivate", "WaygateSetDestination",
  }) do
    viaWrap(n, true)
  end
  for _, n in ipairs({
    "IssueNeutralImmediateOrder", "IssueNeutralImmediateOrderById", "IssueNeutralPointOrder",
    "IssueNeutralPointOrderById", "IssueNeutralTargetOrder", "IssueNeutralTargetOrderById",
    "BlzQueueNeutralImmediateOrderById", "BlzQueueNeutralPointOrderById", "BlzQueueNeutralTargetOrderById",
    "CreateUnit", "CreateUnitByName", "CreateUnitAtLoc", "CreateUnitAtLocByName", "BlzCreateUnitWithSkin",
    "TriggerExecute", "TriggerEvaluate", "ExecuteFunc", "GroupEnumUnitsInRange", "GroupEnumUnitsInRangeCounted",
    "GroupEnumUnitsInRangeOfLoc", "GroupEnumUnitsInRangeOfLocCounted", "GroupEnumUnitsInRect",
    "GroupEnumUnitsInRectCounted", "GroupEnumUnitsOfPlayer", "GroupEnumUnitsOfType", "GroupEnumUnitsOfTypeCounted",
    "GroupEnumUnitsSelected",
  }) do
    viaWrap(n, false)
  end
  viaWrap("ForGroup", false, 2, "forgroup", nat.GetEnumUnit)
  viaWrap("ForForce", false, 2, "forforce", nil)
  viaWrap("EnumDestructablesInRect", false, 3, "enum", nil)
  viaWrap("EnumItemsInRect", false, 3, "enum", nil)

  -- natives that yield the running trigger action: while it sleeps it is not nested in anything
  for _, n in ipairs({ "TriggerSleepAction", "TriggerWaitForSound", "TriggerSyncReady", "SyncSelections" }) do
    replace(n, function(orig)
      return function(...)
        local dec = depth > 0
        if dec then depth = depth - 1 end
        local ok, r = pcall(orig, ...)
        if dec then
          depth = depth + 1
          kind[depth], site[depth], extra[depth], via[depth] = "resumed", n, nil, nil
        end
        if not ok then error(r, 0) end
        return r
      end
    end)
  end

  G.ReentryGuard = {
    Depth = function() return depth end,
    Max = function() return maxDepth end,
    Cuts = function() return cuts end,
  }
end

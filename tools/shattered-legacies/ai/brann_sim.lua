-- Headless Lua 5.3 simulation harness for Brann Bronzebeard & the Explorers' League (0.89.2, Drop 0).
-- Runs either against `/tmp/sl-lua/out.lua` (with CoreSystem) or a published `artifacts/war3map.lua`.
-- Usage:
--   lua5.3 tools/shattered-legacies/ai/brann_sim.lua <out.lua|war3map.lua> [suite]
--   python3 tools/shattered-legacies/ai/brann_sim_run.py [suite]
--
-- IMPORTANT (Correction I): This harness fakes WC3 natives (units, timers, triggers, frames, sounds,
-- minimap icons, pathing). A passed test proves our C#/Lua logic & invariants, NOT WC3 engine behavior;
-- every visual/engine assumption belongs in the [game] checklist.

local SIM = {
  clock = 0.0,
  timers = {},
  nextId = 1,
  units = {},
  items = {},
  effects = {},
  icons = {},
  texttags = {},
  sounds = {},
  soundLog = {},
  frames = {},
  dialogs = {},
  quests = {},
  triggers = {},
  regions = {},
  rects = {},
  destructables = {},
  lightnings = {},
  fogmods = {},
  players = {},
  alliances = {}, -- [pidA][pidB][flag] = bool
  techs = {},     -- [pid][techId] = level
  selected = {},  -- [pid][unit] = bool
  localPid = 17,  -- Brann P18 (0-based 17)
  timeOfDay = 12.0,
  unwalkable = {}, -- list of {x, y, r}
  pings = {},
  chatLog = {},
  camera = { x = 0, y = 0 },
  event = {},
  suites = {},
  pass = 0,
  fail = 0,
}
_G.BRANN_SIM = SIM

-- FourCC helper (matches WCSharp / WC3)
function FourCC(s)
  if type(s) == "number" then return s end
  local a, b, c, d = string.byte(s, 1, 4)
  return ((a or 0) << 24) | ((b or 0) << 16) | ((c or 0) << 8) | (d or 0)
end

-- Core math & string natives
function I2S(i) return tostring(math.floor(tonumber(i) or 0)) end
function R2S(r) return tostring(tonumber(r) or 0) end
function S2I(s) return math.floor(tonumber(s) or 0) end
function S2R(s) return tonumber(s) or 0.0 end
function R2I(r)
  local n = tonumber(r) or 0
  if n >= 0 then return math.floor(n) else return math.ceil(n) end
end
function I2R(i) return tonumber(i) or 0.0 end
function SquareRoot(x) return math.sqrt(math.max(0, x or 0)) end
function Pow(x, y) return (x or 0) ^ (y or 0) end
function Sin(x) return math.sin(x or 0) end
function Cos(x) return math.cos(x or 0) end
function Tan(x) return math.tan(x or 0) end
function Atan2(y, x) return math.atan(y or 0, x or 0) end
function Deg2Rad(d) return (d or 0) * math.pi / 180.0 end
function Rad2Deg(r) return (r or 0) * 180.0 / math.pi end
function RAbsBJ(x) return math.abs(x or 0) end
function IAbsBJ(x) return math.abs(x or 0) end
function RMinBJ(a, b) return math.min(a, b) end
function RMaxBJ(a, b) return math.max(a, b) end
function IMinBJ(a, b) return math.min(a, b) end
function IMaxBJ(a, b) return math.max(a, b) end
function SubString(s, a, b)
  if not s then return "" end
  return string.sub(s, (a or 0) + 1, b or #s)
end
function StringLength(s) return s and #s or 0 end
function StringCase(s, upper)
  if not s then return "" end
  return upper and string.upper(s) or string.lower(s)
end
function StringHash(s)
  local h = 2166136261
  for i = 1, #(s or "") do
    h = ((h ~ string.byte(s, i)) * 16777619) & 0x7fffffff
  end
  return h
end

local rngState = 1234567
function SetRandomSeed(s) rngState = s or 1 end
function GetRandomInt(lo, hi)
  if hi <= lo then return lo end
  rngState = (rngState * 1103515245 + 12345) & 0x7fffffff
  return lo + (rngState % (hi - lo + 1))
end
function GetRandomReal(lo, hi)
  rngState = (rngState * 1103515245 + 12345) & 0x7fffffff
  return lo + (rngState / 2147483647.0) * (hi - lo)
end

-- Constants table (auto-populated with distinct sentinel integers for unknown WC3 constants)
local constSeq = 1000
local function defConst(name, val)
  if rawget(_G, name) == nil then
    if val == nil then constSeq = constSeq + 1; val = constSeq end
    rawset(_G, name, val)
  end
end

-- Explicit numeric WC3 constants that code relies on
defConst("PLAYER_NEUTRAL_AGGRESSIVE", 24)
defConst("PLAYER_NEUTRAL_PASSIVE", 27)
defConst("PLAYER_NEUTRAL_EXTRA", 26)
defConst("PLAYER_NEUTRAL_VICTIM", 25)
defConst("bj_MAX_PLAYER_SLOTS", 28)
defConst("bj_MAX_PLAYERS", 24)
function GetBJMaxPlayers() return 24 end
function GetBJMaxPlayerSlots() return 28 end
defConst("bj_PI", math.pi)
defConst("bj_DEGTORAD", math.pi / 180.0)
defConst("bj_RADTODEG", 180.0 / math.pi)

local constNames = {
  "PLAYER_SLOT_STATE_EMPTY", "PLAYER_SLOT_STATE_PLAYING", "PLAYER_SLOT_STATE_LEFT",
  "MAP_CONTROL_USER", "MAP_CONTROL_COMPUTER", "MAP_CONTROL_RESCUABLE", "MAP_CONTROL_NEUTRAL", "MAP_CONTROL_CREEP",
  "PLAYER_STATE_RESOURCE_GOLD", "PLAYER_STATE_RESOURCE_LUMBER", "PLAYER_STATE_RESOURCE_FOOD_CAP",
  "PLAYER_STATE_RESOURCE_FOOD_USED", "PLAYER_STATE_FOOD_CAP_CEILING", "PLAYER_STATE_GIVES_BOUNTY",
  "PLAYER_GAME_RESULT_VICTORY", "PLAYER_GAME_RESULT_DEFEAT",
  "ALLIANCE_PASSIVE", "ALLIANCE_HELP_REQUEST", "ALLIANCE_HELP_RESPONSE", "ALLIANCE_SHARED_XP",
  "ALLIANCE_SHARED_SPELLS", "ALLIANCE_SHARED_VISION", "ALLIANCE_SHARED_CONTROL", "ALLIANCE_SHARED_ADVANCED_CONTROL",
  "ALLIANCE_RESCUABLE", "ALLIANCE_SHARED_VISION_FORCED",
  "UNIT_STATE_LIFE", "UNIT_STATE_MAX_LIFE", "UNIT_STATE_MANA", "UNIT_STATE_MAX_MANA",
  "UNIT_TYPE_HERO", "UNIT_TYPE_STRUCTURE", "UNIT_TYPE_DEAD", "UNIT_TYPE_FLYING", "UNIT_TYPE_GROUND",
  "UNIT_TYPE_ANCIENT", "UNIT_TYPE_MECHANICAL", "UNIT_TYPE_MAGIC_IMMUNE", "UNIT_TYPE_SUMMONED",
  "UNIT_TYPE_PEON", "UNIT_TYPE_SAPPER", "UNIT_TYPE_TOWNHALL",
  "PATHING_TYPE_WALKABILITY", "PATHING_TYPE_FLYABILITY", "PATHING_TYPE_BUILDABILITY", "PATHING_TYPE_FLOATABILITY",
  "ATTACK_TYPE_NORMAL", "ATTACK_TYPE_MELEE", "ATTACK_TYPE_PIERCE", "ATTACK_TYPE_SIEGE", "ATTACK_TYPE_MAGIC",
  "ATTACK_TYPE_CHAOS", "ATTACK_TYPE_HERO",
  "DAMAGE_TYPE_UNKNOWN", "DAMAGE_TYPE_NORMAL", "DAMAGE_TYPE_ENHANCED", "DAMAGE_TYPE_FIRE", "DAMAGE_TYPE_COLD",
  "DAMAGE_TYPE_LIGHTNING", "DAMAGE_TYPE_POISON", "DAMAGE_TYPE_DISEASE", "DAMAGE_TYPE_DIVINE", "DAMAGE_TYPE_MAGIC",
  "DAMAGE_TYPE_SONIC", "DAMAGE_TYPE_ACID", "DAMAGE_TYPE_FORCE", "DAMAGE_TYPE_DEATH", "DAMAGE_TYPE_MIND",
  "DAMAGE_TYPE_PLANT", "DAMAGE_TYPE_DEFENSIVE", "DAMAGE_TYPE_DEMOLITION", "DAMAGE_TYPE_SLOW_POISON",
  "DAMAGE_TYPE_SPIRIT_LINK", "DAMAGE_TYPE_SHADOW_STRIKE", "DAMAGE_TYPE_UNIVERSAL",
  "WEAPON_TYPE_WHOKNOWS", "WEAPON_TYPE_METAL_LIGHT_CHOP", "WEAPON_TYPE_METAL_MEDIUM_CHOP",
  "EVENT_PLAYER_UNIT_DEATH", "EVENT_PLAYER_UNIT_SPELL_EFFECT", "EVENT_PLAYER_UNIT_SPELL_CAST",
  "EVENT_PLAYER_UNIT_SPELL_ENDCAST", "EVENT_PLAYER_UNIT_SPELL_FINISH", "EVENT_PLAYER_UNIT_SPELL_CHANNEL",
  "EVENT_PLAYER_UNIT_DAMAGING", "EVENT_PLAYER_UNIT_DAMAGED", "EVENT_PLAYER_UNIT_ATTACKED",
  "EVENT_PLAYER_UNIT_ISSUED_ORDER", "EVENT_PLAYER_UNIT_ISSUED_POINT_ORDER", "EVENT_PLAYER_UNIT_ISSUED_TARGET_ORDER",
  "EVENT_PLAYER_UNIT_SELECTED", "EVENT_PLAYER_UNIT_DESELECTED", "EVENT_PLAYER_UNIT_PICKUP_ITEM",
  "EVENT_PLAYER_UNIT_DROP_ITEM", "EVENT_PLAYER_UNIT_USE_ITEM", "EVENT_PLAYER_UNIT_CHANGE_OWNER",
  "EVENT_PLAYER_UNIT_UPGRADE_FINISH", "EVENT_PLAYER_UNIT_RESEARCH_FINISH", "EVENT_PLAYER_UNIT_TRAIN_FINISH",
  "EVENT_PLAYER_UNIT_CONSTRUCT_FINISH", "EVENT_PLAYER_UNIT_SELL", "EVENT_PLAYER_UNIT_SELL_ITEM",
  "EVENT_PLAYER_HERO_LEVEL", "EVENT_PLAYER_HERO_SKILL", "EVENT_PLAYER_HERO_REVIVE_FINISH",
  "EVENT_PLAYER_LEAVE", "EVENT_PLAYER_END_CINEMATIC", "EVENT_PLAYER_CHAT", "EVENT_DIALOG_BUTTON_CLICK",
  "EVENT_UNIT_DAMAGING", "EVENT_UNIT_DAMAGED", "EVENT_UNIT_DEATH",
  "FOG_OF_WAR_MASKED", "FOG_OF_WAR_FOGGED", "FOG_OF_WAR_VISIBLE",
  "FRAMEEVENT_CONTROL_CLICK", "FRAMEEVENT_MOUSE_ENTER", "FRAMEEVENT_MOUSE_LEAVE",
  "FRAMEPOINT_TOPLEFT", "FRAMEPOINT_TOP", "FRAMEPOINT_TOPRIGHT", "FRAMEPOINT_LEFT", "FRAMEPOINT_CENTER",
  "FRAMEPOINT_RIGHT", "FRAMEPOINT_BOTTOMLEFT", "FRAMEPOINT_BOTTOM", "FRAMEPOINT_BOTTOMRIGHT",
  "ORIGIN_FRAME_GAME_UI", "ORIGIN_FRAME_WORLD_FRAME", "ORIGIN_FRAME_HERO_BAR",
  "TEXT_JUSTIFY_TOP", "TEXT_JUSTIFY_MIDDLE", "TEXT_JUSTIFY_BOTTOM", "TEXT_JUSTIFY_LEFT", "TEXT_JUSTIFY_CENTER", "TEXT_JUSTIFY_RIGHT",
  "ABILITY_RLF_CAST_RANGE", "ABILITY_RLF_COOLDOWN", "ABILITY_ILF_MANA_COST",
  "UNIT_WEAPON_BF_ATTACKS_ENABLED", "UNIT_WEAPON_RF_ATTACK_RANGE", "UNIT_WEAPON_RF_ATTACK_BASE_COOLDOWN",
  "UNIT_RF_DEFENSE", "UNIT_IF_MAX_HP", "UNIT_IF_MAX_MANA",
  "RACE_PREF_HUMAN", "RACE_PREF_ORC", "RACE_PREF_UNDEAD", "RACE_PREF_NIGHTELF",
  "PLAYER_COLOR_RED", "PLAYER_COLOR_BLUE", "PLAYER_COLOR_CYAN", "PLAYER_COLOR_PURPLE", "PLAYER_COLOR_YELLOW",
  "PLAYER_COLOR_ORANGE", "PLAYER_COLOR_GREEN", "PLAYER_COLOR_PINK", "PLAYER_COLOR_LIGHT_GRAY",
  "PLAYER_COLOR_LIGHT_BLUE", "PLAYER_COLOR_AQUA", "PLAYER_COLOR_BROWN", "PLAYER_COLOR_MAROON",
  "PLAYER_COLOR_NAVY", "PLAYER_COLOR_TURQUOISE", "PLAYER_COLOR_VIOLET", "PLAYER_COLOR_WHEAT",
  "PLAYER_COLOR_PEACH", "PLAYER_COLOR_MINT", "PLAYER_COLOR_LAVENDER", "PLAYER_COLOR_COAL",
  "PLAYER_COLOR_SNOW", "PLAYER_COLOR_EMERALD", "PLAYER_COLOR_PEANUT",
  "OSKEY_ESCAPE", "OSKEY_W", "OSKEY_F",
  "GAME_STATE_TIME_OF_DAY", "CAMERA_FIELD_TARGET_DISTANCE",
  "CONVERT_PLAYER_COLOR", "SOUND_VOLUMEGROUP_AMBIENTSOUNDS",
}
for _, n in ipairs(constNames) do defConst(n) end

-- Convert helpers
function ConvertPlayerColor(i) return i end
function ConvertAttackType(i) return i end
function ConvertDamageType(i) return i end
function ConvertWeaponType(i) return i end
function ConvertAllianceType(i) return i end
function ConvertUnitState(i) return i end
function ConvertUnitType(i) return i end
function ConvertPlayerState(i) return i end
function ConvertPlayerEvent(i) return i end
function ConvertPlayerUnitEvent(i) return i end
function ConvertUnitEvent(i) return i end
function ConvertFogState(i) return i end
function ConvertPathingType(i) return i end
function ConvertFramePointType(i) return i end
function ConvertFrameEventType(i) return i end
function ConvertOriginFrameType(i) return i end
function ConvertTextAlignType(i) return i end
function ConvertAbilityRealLevelField(i) return i end
function ConvertAbilityIntegerLevelField(i) return i end
function ConvertUnitWeaponBooleanField(i) return i end
function ConvertUnitWeaponRealField(i) return i end
function ConvertOsKeyType(i) return i end
function ConvertRacePref(i) return i end
function ConvertPlayerGameResult(i) return i end
function ConvertIGameState(i) return i end
function ConvertFGameState(i) return i end
function ConvertSlotState(i) return i end
function ConvertMapControl(i) return i end

-- Players (0..27)
for pid = 0, 27 do
  local p = {
    id = pid,
    name = "Player " .. (pid + 1),
    slotState = PLAYER_SLOT_STATE_EMPTY,
    controller = MAP_CONTROL_COMPUTER,
    color = pid,
    states = {
      [PLAYER_STATE_RESOURCE_GOLD] = 500,
      [PLAYER_STATE_RESOURCE_LUMBER] = 0,
      [PLAYER_STATE_RESOURCE_FOOD_CAP] = 60,
      [PLAYER_STATE_RESOURCE_FOOD_USED] = 0,
      [PLAYER_STATE_FOOD_CAP_CEILING] = 100,
    },
  }
  SIM.players[pid] = p
  SIM.alliances[pid] = {}
  SIM.techs[pid] = {}
  SIM.selected[pid] = {}
end
function Player(i) return SIM.players[i] end
function GetPlayerId(p) return p and p.id or -1 end
function GetPlayerName(p) return p and p.name or "" end
function SetPlayerName(p, n) if p then p.name = n end end
function GetPlayerSlotState(p) return p and p.slotState or PLAYER_SLOT_STATE_EMPTY end
function GetPlayerController(p) return p and p.controller or MAP_CONTROL_COMPUTER end
function GetPlayerColor(p) return p and p.color or 0 end
function SetPlayerColor(p, c) if p then p.color = c end end
function GetPlayerState(p, st) return (p and p.states[st]) or 0 end
function SetPlayerState(p, st, v) if p then p.states[st] = v end end
function GetLocalPlayer() return SIM.players[SIM.localPid] end
function SetPlayerAlliance(a, b, flag, on)
  if not a or not b then return end
  local t = SIM.alliances[a.id]
  t[b.id] = t[b.id] or {}
  t[b.id][flag] = not not on
end
function GetPlayerAlliance(a, b, flag)
  if not a or not b then return false end
  if a.id == b.id then return true end
  local t = SIM.alliances[a.id]
  return (t and t[b.id] and t[b.id][flag]) or false
end
function IsPlayerAlly(a, b) return a == b or GetPlayerAlliance(a, b, ALLIANCE_PASSIVE) end
function IsPlayerEnemy(a, b) return a ~= b and not IsPlayerAlly(a, b) end
function SetPlayerTechMaxAllowed(p, id, lim) end
function SetPlayerTechResearched(p, id, lvl) if p then SIM.techs[p.id][id] = lvl end end
function GetPlayerTechCount(p, id, sp) return (p and SIM.techs[p.id][id]) or 0 end
function AddPlayerTechResearched(p, id, n) if p then SIM.techs[p.id][id] = (SIM.techs[p.id][id] or 0) + n end end
function SetPlayerAbilityAvailable(p, id, avail) end
function GetPlayerStartLocationX(p) return 0 end
function GetPlayerStartLocationY(p) return 0 end
function GetPlayerTaxRate(a, b, r) return 0 end
function SetPlayerTaxRate(a, b, r, v) end
function SetPlayerOnScoreScreen(p, b) end
function SetPlayerHandicap(p, h) end
function SetPlayerHandicapXP(p, h) end
function GetPlayerUnitTypeCount(p, id)
  local c = 0
  for _, u in pairs(SIM.units) do if u.alive and u.owner == p and u.typeId == id then c = c + 1 end end
  return c
end
function RemovePlayer(p, res) if p then p.slotState = PLAYER_SLOT_STATE_LEFT end end
function GetPlayerRace(p) return RACE_PREF_HUMAN end

-- Triggers & Events
function CreateTrigger()
  local tr = { id = SIM.nextId, enabled = true, actions = {}, conds = {}, events = {} }
  SIM.nextId = SIM.nextId + 1
  SIM.triggers[tr.id] = tr
  return tr
end
function DestroyTrigger(tr) if tr then tr.destroyed = true; SIM.triggers[tr.id] = nil end end
function EnableTrigger(tr) if tr then tr.enabled = true end end
function DisableTrigger(tr) if tr then tr.enabled = false end end
function IsTriggerEnabled(tr) return tr and tr.enabled or false end
function TriggerAddAction(tr, fn) if tr then table.insert(tr.actions, fn) end return fn end
function TriggerAddCondition(tr, fn) if tr then table.insert(tr.conds, fn) end return fn end
function Condition(fn) return fn end
function Filter(fn) return fn end
function DestroyCondition(c) end
function DestroyBoolExpr(c) end
function TriggerClearActions(tr) if tr then tr.actions = {} end end
function TriggerClearConditions(tr) if tr then tr.conds = {} end end
function TriggerRegisterPlayerUnitEvent(tr, p, ev, filter)
  if tr then table.insert(tr.events, { kind = "pue", player = p, ev = ev, filter = filter }) end
end
function TriggerRegisterAnyUnitEventBJ(tr, ev)
  for pid = 0, 27 do TriggerRegisterPlayerUnitEvent(tr, Player(pid), ev, nil) end
end
function TriggerRegisterUnitEvent(tr, u, ev)
  if tr then table.insert(tr.events, { kind = "ue", unit = u, ev = ev }) end
end
function TriggerRegisterPlayerEvent(tr, p, ev)
  if tr then table.insert(tr.events, { kind = "pe", player = p, ev = ev }) end
end
function TriggerRegisterPlayerChatEvent(tr, p, msg, exact)
  if tr then table.insert(tr.events, { kind = "chat", player = p, msg = msg, exact = exact }) end
end
function TriggerRegisterDialogEvent(tr, d)
  if tr then table.insert(tr.events, { kind = "dialog", dialog = d }) end
end
function TriggerRegisterTimerEvent(tr, timeout, periodic)
  local t = CreateTimer()
  TimerStart(t, timeout, periodic, function() SIM.fireTrigger(tr, {}) end)
end
function TriggerRegisterEnterRegion(tr, reg, filter)
  if tr then table.insert(tr.events, { kind = "enter", region = reg }) end
end
function TriggerRegisterLeaveRegion(tr, reg, filter)
  if tr then table.insert(tr.events, { kind = "leave", region = reg }) end
end
function BlzTriggerRegisterFrameEvent(tr, f, ev)
  if tr then table.insert(tr.events, { kind = "frame", frame = f, ev = ev }) end
end
function BlzTriggerRegisterPlayerKeyEvent(tr, p, key, meta, down)
  if tr then table.insert(tr.events, { kind = "key", player = p, key = key, meta = meta, down = down }) end
end
function TriggerEvaluate(tr)
  if not tr or not tr.enabled or tr.destroyed then return false end
  for _, c in ipairs(tr.conds) do
    if not c() then return false end
  end
  return true
end
function TriggerExecute(tr)
  if not tr or not tr.enabled or tr.destroyed then return end
  for _, a in ipairs(tr.actions) do a() end
end

function SIM.fireTrigger(tr, ctx)
  if not tr or not tr.enabled or tr.destroyed then return end
  local prev = SIM.event
  SIM.event = ctx
  if TriggerEvaluate(tr) then
    TriggerExecute(tr)
  end
  SIM.event = prev
end

function SIM.firePlayerUnitEvent(ev, unit, extra)
  local ctx = extra or {}
  ctx.eventId = ev
  ctx.unit = unit
  if ctx.player == nil then ctx.player = unit and unit.owner or nil end
  local snapshot = {}
  for _, tr in pairs(SIM.triggers) do snapshot[#snapshot + 1] = tr end
  for _, tr in ipairs(snapshot) do
    if tr.enabled and not tr.destroyed then
      for _, e in ipairs(tr.events) do
        if (e.kind == "pue" and e.ev == ev and (e.player == nil or e.player == unit.owner))
           or (e.kind == "ue" and e.ev == ev and e.unit == unit) then
          SIM.fireTrigger(tr, ctx)
          break
        end
      end
    end
  end
end

function SIM.fireChat(p, text)
  local snapshot = {}
  for _, tr in pairs(SIM.triggers) do snapshot[#snapshot + 1] = tr end
  for _, tr in ipairs(snapshot) do
    if tr.enabled and not tr.destroyed then
      for _, e in ipairs(tr.events) do
        if e.kind == "chat" and e.player == p then
          local match = e.exact and (text == e.msg) or (string.sub(text, 1, #e.msg) == e.msg)
          if match then
            SIM.fireTrigger(tr, { player = p, chat = text })
            break
          end
        end
      end
    end
  end
end

function SIM.firePlayerEvent(ev, p)
  local snapshot = {}
  for _, tr in pairs(SIM.triggers) do snapshot[#snapshot + 1] = tr end
  for _, tr in ipairs(snapshot) do
    if tr.enabled and not tr.destroyed then
      for _, e in ipairs(tr.events) do
        if e.kind == "pe" and e.ev == ev and e.player == p then
          SIM.fireTrigger(tr, { player = p })
          break
        end
      end
    end
  end
end

function SIM.clickFrame(f, p)
  local snapshot = {}
  for _, tr in pairs(SIM.triggers) do snapshot[#snapshot + 1] = tr end
  for _, tr in ipairs(snapshot) do
    if tr.enabled and not tr.destroyed then
      for _, e in ipairs(tr.events) do
        if e.kind == "frame" and e.frame == f and e.ev == FRAMEEVENT_CONTROL_CLICK then
          SIM.fireTrigger(tr, { player = p, frame = f })
          break
        end
      end
    end
  end
end

-- Event getters
function GetTriggerUnit() return SIM.event.unit end
function GetTriggerPlayer() return SIM.event.player end
function GetTriggerEventId() return SIM.event.eventId end
function GetDyingUnit() return SIM.event.unit end
function GetKillingUnit() return SIM.event.killer end
function GetAttacker() return SIM.event.attacker end
function GetEventDamageSource() return SIM.event.source end
function GetEventDamage() return SIM.event.damage or 0 end
function BlzGetEventDamageTarget() return SIM.event.unit end
function BlzSetEventDamage(d) SIM.event.damage = d end
function GetSpellAbilityId() return SIM.event.abilId or 0 end
function GetSpellTargetUnit() return SIM.event.targetUnit end
function GetSpellTargetX() return SIM.event.targetX or 0 end
function GetSpellTargetY() return SIM.event.targetY or 0 end
function GetIssuedOrderId() return SIM.event.orderId or 0 end
function GetOrderTargetUnit() return SIM.event.targetUnit end
function GetOrderPointX() return SIM.event.targetX or 0 end
function GetOrderPointY() return SIM.event.targetY or 0 end
function GetManipulatedItem() return SIM.event.item end
function GetSoldItem() return SIM.event.item end
function GetBuyingUnit() return SIM.event.buyer end
function GetSellingUnit() return SIM.event.seller end
function GetEventPlayerChatString() return SIM.event.chat or "" end
function GetClickedButton() return SIM.event.button end
function GetClickedDialog() return SIM.event.dialog end
function BlzGetTriggerFrame() return SIM.event.frame end
function BlzGetTriggerFrameEvent() return FRAMEEVENT_CONTROL_CLICK end
function BlzGetTriggerPlayerKey() return SIM.event.key end
function BlzGetTriggerPlayerMetaKey() return SIM.event.meta or 0 end
function GetLearnedSkill() return SIM.event.skill or 0 end
function GetLevelingUnit() return SIM.event.unit end
function GetChangingUnit() return SIM.event.unit end
function GetChangingUnitPrevOwner() return SIM.event.prevOwner end
function GetResearched() return SIM.event.techId or 0 end
function GetTrainedUnit() return SIM.event.unit end
function GetTrainedUnitType() return SIM.event.unit and SIM.event.unit.typeId or 0 end
function GetConstructedStructure() return SIM.event.unit end
function GetEnteringUnit() return SIM.event.unit end
function GetLeavingUnit() return SIM.event.unit end

-- Timers
function CreateTimer()
  local t = { id = SIM.nextId, running = false, elapsed = 0, timeout = 0, periodic = false, cb = nil }
  SIM.nextId = SIM.nextId + 1
  SIM.timers[t.id] = t
  return t
end
function TimerStart(t, timeout, periodic, cb)
  if not t then return end
  t.timeout = math.max(0, timeout or 0)
  t.periodic = not not periodic
  t.cb = cb
  t.nextAt = SIM.clock + t.timeout
  t.running = true
end
function PauseTimer(t) if t then t.running = false end end
function ResumeTimer(t) if t then t.running = true end end
function DestroyTimer(t) if t then t.running = false; t.destroyed = true; SIM.timers[t.id] = nil end end
function TimerGetRemaining(t) return (t and t.running) and math.max(0, t.nextAt - SIM.clock) or 0 end
function TimerGetElapsed(t) return (t and t.running) and math.max(0, t.timeout - TimerGetRemaining(t)) or 0 end
function GetExpiredTimer() return SIM.event.timer end

function SIM.step(dt)
  local target = SIM.clock + dt
  local guard = 0
  while guard < 10000 do
    guard = guard + 1
    local soonest = nil
    for _, t in pairs(SIM.timers) do
      if t.running and not t.destroyed and t.nextAt <= target + 1e-6 then
        if soonest == nil or t.nextAt < soonest.nextAt or (t.nextAt == soonest.nextAt and t.id < soonest.id) then
          soonest = t
        end
      end
    end
    if not soonest then break end
    SIM.clock = soonest.nextAt
    local cb = soonest.cb
    if soonest.periodic then
      soonest.nextAt = SIM.clock + math.max(0.01, soonest.timeout)
    else
      soonest.running = false
    end
    if cb then
      local prev = SIM.event
      SIM.event = { timer = soonest }
      cb()
      SIM.event = prev
    end
  end
  SIM.clock = target
end

-- Units
local HERO_FIRST_BYTE = { [string.byte("H")] = true, [string.byte("O")] = true, [string.byte("E")] = true, [string.byte("N")] = true, [string.byte("U")] = true }
local function isHeroType(tid)
  if type(tid) ~= "number" then return false end
  return HERO_FIRST_BYTE[(tid >> 24) & 0xff] or false
end

function CreateUnit(owner, typeId, x, y, face)
  local hero = isHeroType(typeId)
  local u = {
    id = SIM.nextId,
    owner = owner,
    typeId = typeId,
    skinId = typeId,
    name = "Unit",
    properName = hero and "Hero" or "",
    x = x or 0,
    y = y or 0,
    z = 0,
    face = face or 270,
    alive = true,
    removed = false,
    hidden = false,
    paused = false,
    invulnerable = false,
    loaded = false,
    sleeping = false,
    isHero = hero,
    level = hero and 1 or 1,
    xp = 0,
    str = hero and 20 or 0,
    agi = hero and 18 or 0,
    int = hero and 24 or 0,
    hp = hero and 750 or 500,
    maxHp = hero and 750 or 500,
    mana = hero and 360 or 0,
    maxMana = hero and 360 or 0,
    damage = hero and 36 or 20,
    range = hero and 550 or 128,
    atkCd = 1.6,
    armor = 2,
    speed = 255,
    order = 0,
    abilities = {},
    hiddenAbils = {},
    disabledAbils = {},
    abilCooldowns = {},
    abilFields = {},
    buffs = {},
    items = {},     -- 1..6 classic bag
    equip = {},     -- 0..8 patch 3.0 equipment slots
    userData = 0,
    types = {},
  }
  if hero then u.types[UNIT_TYPE_HERO] = true end
  SIM.nextId = SIM.nextId + 1
  SIM.units[u.id] = u
  return u
end

function RemoveUnit(u)
  if not u then return end
  u.alive = false
  u.removed = true
  SIM.units[u.id] = nil
end
function KillUnit(u)
  if not u or not u.alive then return end
  u.alive = false
  u.hp = 0
  SIM.firePlayerUnitEvent(EVENT_PLAYER_UNIT_DEATH, u, { killer = nil })
end
function UnitAlive(u) return u ~= nil and u.alive and not u.removed end
function GetUnitTypeId(u) return (u and not u.removed) and u.typeId or 0 end
function GetOwningPlayer(u) return u and u.owner or nil end
function SetUnitOwner(u, p, changeColor)
  if not u then return end
  local prev = u.owner
  u.owner = p
  SIM.firePlayerUnitEvent(EVENT_PLAYER_UNIT_CHANGE_OWNER, u, { prevOwner = prev })
end
function GetUnitX(u) return u and u.x or 0 end
function GetUnitY(u) return u and u.y or 0 end
function SetUnitX(u, x) if u then u.x = x end end
function SetUnitY(u, y) if u then u.y = y end end
function SetUnitPosition(u, x, y) if u then u.x = x; u.y = y end end
function GetUnitFacing(u) return u and u.face or 0 end
function SetUnitFacing(u, f) if u then u.face = f end end
function BlzGetUnitZ(u) return u and u.z or 0 end
function GetUnitState(u, st)
  if not u then return 0 end
  if st == UNIT_STATE_LIFE then return u.hp end
  if st == UNIT_STATE_MAX_LIFE then return u.maxHp end
  if st == UNIT_STATE_MANA then return u.mana end
  if st == UNIT_STATE_MAX_MANA then return u.maxMana end
  return 0
end
function SetUnitState(u, st, v)
  if not u then return end
  if st == UNIT_STATE_LIFE then u.hp = math.max(0, math.min(u.maxHp, v))
  elseif st == UNIT_STATE_MAX_LIFE then u.maxHp = math.max(1, v)
  elseif st == UNIT_STATE_MANA then u.mana = math.max(0, math.min(u.maxMana, v))
  elseif st == UNIT_STATE_MAX_MANA then u.maxMana = math.max(0, v) end
end
function GetWidgetLife(u) return u and (u.hp or u.life or 0) or 0 end
function SetWidgetLife(u, v) if u then u.hp = v end end
function BlzGetUnitMaxHP(u) return u and u.maxHp or 0 end
function BlzSetUnitMaxHP(u, v) if u then u.maxHp = math.max(1, v); if u.hp > u.maxHp then u.hp = u.maxHp end end end
function BlzGetUnitMaxMana(u) return u and u.maxMana or 0 end
function BlzSetUnitMaxMana(u, v) if u then u.maxMana = math.max(0, v); if u.mana > u.maxMana then u.mana = u.maxMana end end end
function BlzGetUnitBaseDamage(u, idx) return u and u.damage or 0 end
function BlzSetUnitBaseDamage(u, v, idx) if u then u.damage = v end end
function BlzGetUnitArmor(u) return u and u.armor or 0 end
function BlzSetUnitArmor(u, v) if u then u.armor = v end end
function BlzGetUnitWeaponRealField(u, f, idx)
  if not u then return 0 end
  if f == UNIT_WEAPON_RF_ATTACK_RANGE then return u.range end
  if f == UNIT_WEAPON_RF_ATTACK_BASE_COOLDOWN then return u.atkCd end
  return 0
end
function BlzSetUnitWeaponRealField(u, f, idx, v)
  if not u then return end
  if f == UNIT_WEAPON_RF_ATTACK_RANGE then u.range = v
  elseif f == UNIT_WEAPON_RF_ATTACK_BASE_COOLDOWN then u.atkCd = v end
end
function BlzSetUnitWeaponBooleanField(u, f, idx, v) if u then u.attacksEnabled = v end end
function GetUnitMoveSpeed(u) return u and u.speed or 0 end
function GetUnitDefaultMoveSpeed(u) return 255 end
function SetUnitMoveSpeed(u, v) if u then u.speed = v end end
function ShowUnit(u, show) if u then u.hidden = not show end end
function IsUnitHidden(u) return u and u.hidden or false end
function PauseUnit(u, p) if u then u.paused = not not p end end
function BlzPauseUnitEx(u, p) if u then u.paused = not not p end end
function SetUnitInvulnerable(u, inv) if u then u.invulnerable = not not inv end end
function IsUnitInvulnerable(u) return u and u.invulnerable or false end
function BlzIsUnitInvulnerable(u) return IsUnitInvulnerable(u) end
function IsUnitIllusion(u) return false end
function IsUnitLoaded(u) return u and u.loaded or false end
function IsUnitType(u, t)
  if not u then return false end
  if t == UNIT_TYPE_DEAD then return not u.alive end
  return u.types[t] or false
end
function IsUnitAlly(u, p) return u and IsPlayerAlly(u.owner, p) or false end
function IsUnitEnemy(u, p) return u and IsPlayerEnemy(u.owner, p) or false end
function IsUnitInRangeXY(u, x, y, r)
  if not u or not u.alive then return false end
  local dx, dy = u.x - x, u.y - y
  return dx * dx + dy * dy <= r * r
end
function IsUnitOwnedByPlayer(u, p) return u and u.owner == p or false end
function IsUnitSelected(u, p) return (u and p and SIM.selected[p.id][u]) or false end
function SelectUnit(u, flag)
  local p = GetLocalPlayer()
  if p and u then SIM.selected[p.id][u] = not not flag end
end
function ClearSelection()
  local p = GetLocalPlayer()
  if p then SIM.selected[p.id] = {} end
end
function SelectUnitForPlayerSingle(u, p) if p then SIM.selected[p.id] = {}; if u then SIM.selected[p.id][u] = true end end end
function SetUnitPathing(u, b) end
function SetUnitVertexColor(u, r, g, b, a) if u then u.color = { r, g, b, a } end end
function SetUnitScale(u, x, y, z) if u then u.scale = x end end
function SetUnitTimeScale(u, s) end
function SetUnitAnimation(u, a) if u then u.anim = a end end
function QueueUnitAnimation(u, a) end
function ResetUnitAnimation(u) if u then u.anim = "stand" end end
function AddUnitAnimationProperties(u, tag, on) end
function GetUnitDefaultPropWindow(u) return u and (u.defaultPropWindow or 60) or 60 end
function SetUnitPropWindow(u, v) if u then u.propWindow = v end end
function BlzSetUnitSkin(u, skin) if u then u.skinId = skin end end
function BlzGetUnitSkin(u) return u and u.skinId or 0 end
function BlzSetUnitName(u, n) if u then u.name = n end end
function GetUnitName(u) return u and u.name or "" end
function BlzSetHeroProperName(u, n) if u then u.properName = n end end
function GetHeroProperName(u) return u and u.properName or "" end
function GetHeroLevel(u) return u and u.level or 1 end
function GetHeroSkillPoints(u) return u and (u.skillPoints or 0) or 0 end
function UnitModifySkillPoints(u, d)
  if not u then return false end
  u.skillPoints = math.max(0, (u.skillPoints or 0) + d)
  return true
end
function BlzGetEventIsAttack() return true end
function SetHeroLevel(u, lvl, fx)
  if not u then return end
  local prev = u.level
  u.level = lvl
  if lvl > prev then
    u.skillPoints = (u.skillPoints or 0) + (lvl - prev)
    SIM.firePlayerUnitEvent(EVENT_PLAYER_HERO_LEVEL, u, {})
  end
end
function AddHeroXP(u, xp, fx)
  if not u then return end
  u.xp = (u.xp or 0) + (xp or 0)
end
function UnitStripHeroLevel(u, n) if u then u.level = math.max(1, u.level - n) end end
function GetHeroStr(u, inc) return u and u.str or 0 end
function GetHeroAgi(u, inc) return u and u.agi or 0 end
function GetHeroInt(u, inc) return u and u.int or 0 end
function SetHeroStr(u, v, perm) if u then u.str = v end end
function SetHeroAgi(u, v, perm) if u then u.agi = v end end
function SetHeroInt(u, v, perm) if u then u.int = v end end
function SelectHeroSkill(u, abilId)
  if not u then return end
  u.abilities[abilId] = (u.abilities[abilId] or 0) + 1
  SIM.firePlayerUnitEvent(EVENT_PLAYER_HERO_SKILL, u, { skill = abilId })
end
function ReviveHero(u, x, y, fx)
  if not u then return false end
  u.alive = true
  u.x = x; u.y = y
  u.hp = u.maxHp; u.mana = u.maxMana
  return true
end
function RemoveGuardPosition(u) if u then u.noGuard = true end end
function UnitAddSleep(u, b) if u then u.sleeping = not not b end end
function UnitWakeUp(u) if u then u.sleeping = false end end
function UnitApplyTimedLife(u, buffId, dur)
  if not u then return end
  local t = CreateTimer()
  TimerStart(t, math.max(0.01, dur), false, function()
    DestroyTimer(t)
    if u.alive then KillUnit(u) end
  end)
end
function UnitAddAbility(u, id) if u then u.abilities[id] = math.max(1, u.abilities[id] or 0) end return true end
function UnitRemoveAbility(u, id) if u then u.abilities[id] = nil end return true end
function GetUnitAbilityLevel(u, id) return (u and u.abilities[id]) or 0 end
function SetUnitAbilityLevel(u, id, lvl) if u then u.abilities[id] = lvl end return lvl end
function BlzUnitDisableAbility(u, id, flag, hide)
  if not u then return end
  u.disabledAbils[id] = not not flag
  u.hiddenAbils[id] = not not hide
end
function BlzUnitHideAbility(u, id, hide) if u then u.hiddenAbils[id] = not not hide end end
function BlzGetUnitAbility(u, id)
  if not u then return nil end
  u.abilFields[id] = u.abilFields[id] or { range = 550, cd = 6, mana = 50 }
  return u.abilFields[id]
end
function BlzGetAbilityRealLevelField(a, f, lvl)
  if not a then return 0 end
  if f == ABILITY_RLF_CAST_RANGE then return a.range or 0 end
  if f == ABILITY_RLF_COOLDOWN then return a.cd or 0 end
  return 0
end
function BlzSetAbilityRealLevelField(a, f, lvl, v)
  if not a then return end
  if f == ABILITY_RLF_CAST_RANGE then a.range = v
  elseif f == ABILITY_RLF_COOLDOWN then a.cd = v end
end
function BlzSetAbilityIntegerLevelField(a, f, lvl, v) if a then a.mana = v end end
function BlzGetUnitAbilityCooldownRemaining(u, id)
  if not u then return 0 end
  local untilAt = u.abilCooldowns[id] or 0
  return math.max(0, untilAt - SIM.clock)
end
function BlzStartUnitAbilityCooldown(u, id, cd)
  if u then u.abilCooldowns[id] = SIM.clock + (cd or 0) end
end
function BlzEndUnitAbilityCooldown(u, id)
  if u then u.abilCooldowns[id] = 0 end
end
function BlzSetAbilityTooltip(id, s, lvl) end
function BlzSetAbilityExtendedTooltip(id, s, lvl) end
function BlzSetAbilityIcon(id, s) end
function SetUnitUserData(u, v) if u then u.userData = v end end
function GetUnitUserData(u) return u and u.userData or 0 end
function GetUnitCurrentOrder(u) return u and u.order or 0 end
function OrderId(s) return StringHash(s) end
function IssueImmediateOrder(u, s) if u then u.order = (s == "stop") and 0 or OrderId(s) end return true end
function IssuePointOrder(u, s, x, y) if u then u.order = OrderId(s); u.destX = x; u.destY = y end return true end
function IssueTargetOrder(u, s, t) if u then u.order = OrderId(s); u.target = t end return true end
function IssueImmediateOrderById(u, id) if u then u.order = id end return true end
function IssuePointOrderById(u, id, x, y) if u then u.order = id; u.destX = x; u.destY = y end return true end
function IssueTargetOrderById(u, id, t) if u then u.order = id; u.target = t end return true end
function UnitDamageTarget(src, dst, dmg, atk, ranged, atkType, dmgType, weapType)
  if not dst or not dst.alive then return false end
  if dst.invulnerable then return false end
  local ev = { unit = dst, source = src, damage = dmg }
  SIM.firePlayerUnitEvent(EVENT_PLAYER_UNIT_DAMAGING, dst, ev)
  local final = ev.damage or 0
  if final <= 0 then return true end
  dst.hp = dst.hp - final
  SIM.firePlayerUnitEvent(EVENT_PLAYER_UNIT_DAMAGED, dst, { source = src, damage = final })
  if dst.hp <= 0.405 then
    dst.hp = 0
    dst.alive = false
    SIM.firePlayerUnitEvent(EVENT_PLAYER_UNIT_DEATH, dst, { killer = src })
  end
  return true
end
function SetItemTypeSlots(u, n) if u then u.itemSlots = n end end
function AddItemToStock(u, id, cur, max) if u then u.stock = u.stock or {}; u.stock[id] = cur end end
function RemoveItemFromStock(u, id) if u and u.stock then u.stock[id] = nil end end
function UnitShareVision(u, p, b) end
function SetUnitColor(u, c) end
function SetUnitAcquireRange(u, r) end
function SetUnitExploded(u, b) end
function SetUnitRescuable(u, p, b) end
function SetUnitUseFood(u, b) end
function SetUnitCreepGuard(u, b) end
function GetUnitPointValue(u) return 0 end
function GetUnitPointValueByType(id) return 0 end
function GetUnitFoodUsed(u) return 0 end
function GetUnitGoldCost(id) return 0 end
function GetUnitWoodCost(id) return 0 end
function IsUnitInvisible(u, p) return u and u.invisible or false end
function UnitAddType(u, t) if u then u.types[t] = true end end
function UnitRemoveType(u, t) if u then u.types[t] = nil end end
function BlzSetUnitRealField(u, f, v) if u and f == UNIT_RF_DEFENSE then u.armor = v end end
function BlzGetUnitRealField(u, f) if u and f == UNIT_RF_DEFENSE then return u.armor end return 0 end
function BlzSetUnitIntegerField(u, f, v) end
function BlzGetUnitIntegerField(u, f) return 0 end

-- Items & Patch 3.0 HeroBag natives
function CreateItem(typeId, x, y)
  local it = { id = SIM.nextId, typeId = typeId, x = x or 0, y = y or 0, droppable = true, pawnable = true, invulnerable = false, charges = 1 }
  SIM.nextId = SIM.nextId + 1
  SIM.items[it.id] = it
  return it
end
function RemoveItem(it)
  if not it then return end
  if it.carrier then
    for s = 1, 6 do if it.carrier.items[s] == it then it.carrier.items[s] = nil end end
    for s = 0, 8 do if it.carrier.equip[s] == it then it.carrier.equip[s] = nil end end
  end
  it.removed = true
  SIM.items[it.id] = nil
end
function GetItemTypeId(it) return (it and not it.removed) and it.typeId or 0 end
function SetItemDroppable(it, b) if it then it.droppable = not not b end end
function SetItemDropOnDeath(it, b) if it then it.dropOnDeath = not not b end end
function SetItemPosition(it, x, y) if it then it.x = x; it.y = y end end
function GetItemX(it) return it and it.x or 0 end
function GetItemY(it) return it and it.y or 0 end
function GetItemName(it) return it and (it.name or "") or "" end
function TriggerSleepAction(s) end
function GetTriggeringTrigger() return SIM.event.trigger end
function GetSoundDuration(s) return 1000 end
function GetObjectName(id) return tostring(id or "") end
function IsItemOwned(it) return it and it.carrier ~= nil or false end
function BlzGetItemBooleanField(it, f) return it and it.droppable or false end
function SetItemVisible(it, b) if it then it.visible = not not b end end
function SetItemPawnable(it, b) if it then it.pawnable = not not b end end
function SetItemInvulnerable(it, b) if it then it.invulnerable = not not b end end
function GetItemCharges(it) return it and it.charges or 0 end
function SetItemCharges(it, c) if it then it.charges = c end end
function UnitAddItem(u, it)
  if not u or not it then return false end
  for s = 1, 6 do
    if u.items[s] == nil then
      u.items[s] = it
      it.carrier = u
      return true
    end
  end
  return false
end
function UnitAddItemById(u, id)
  local it = CreateItem(id, u and u.x or 0, u and u.y or 0)
  if UnitAddItem(u, it) then return it end
  return it
end
function UnitItemInSlot(u, slot0) return u and u.items[(slot0 or 0) + 1] or nil end
function UnitRemoveItem(u, it)
  if not u or not it then return end
  for s = 1, 6 do if u.items[s] == it then u.items[s] = nil; it.carrier = nil end end
end
function UnitInventorySize(u) return 6 end
function BlzGetItemEquipmentType(it) return it and (it.equipSlot or 0) or 0 end
function BlzUnitEquipItem(u, it)
  if not u or not it then return false end
  local slot = it.equipSlot or 0
  UnitRemoveItem(u, it)
  u.equip[slot] = it
  it.carrier = u
  return true
end
function ConvertLoadoutSlot(slot) return slot end
function BlzUnitItemInEquipmentSlot(u, slot) return u and u.equip[slot] or nil end
function BlzUnitUnequipItemFromSlot(u, slot)
  if not u then return nil end
  local it = u.equip[slot]
  u.equip[slot] = nil
  if it then UnitAddItem(u, it) end
  return it
end
function BlzResetUnitTalents(u) end

-- Groups
function CreateGroup() return { list = {} } end
function DestroyGroup(g) if g then g.list = {} end end
function GroupClear(g) if g then g.list = {} end end
function GroupAddUnit(g, u) if g and u then g.list[#g.list + 1] = u end end
function GroupRemoveUnit(g, u)
  if not g then return end
  for i = #g.list, 1, -1 do if g.list[i] == u then table.remove(g.list, i) end end
end
function FirstOfGroup(g) return g and g.list[1] or nil end
function GroupEnumUnitsInRange(g, x, y, r, filter)
  GroupClear(g)
  local r2 = r * r
  for _, u in pairs(SIM.units) do
    if not u.removed then
      local dx, dy = u.x - x, u.y - y
      if dx * dx + dy * dy <= r2 then
        SIM.event.filterUnit = u
        if not filter or filter() then g.list[#g.list + 1] = u end
      end
    end
  end
end
function GroupEnumUnitsOfPlayer(g, p, filter)
  GroupClear(g)
  for _, u in pairs(SIM.units) do
    if not u.removed and u.owner == p then
      SIM.event.filterUnit = u
      if not filter or filter() then g.list[#g.list + 1] = u end
    end
  end
end
function GroupEnumUnitsInRect(g, r, filter)
  GroupClear(g)
  for _, u in pairs(SIM.units) do
    if not u.removed and u.x >= r.minX and u.x <= r.maxX and u.y >= r.minY and u.y <= r.maxY then
      SIM.event.filterUnit = u
      if not filter or filter() then g.list[#g.list + 1] = u end
    end
  end
end
function ForGroup(g, fn)
  if not g then return end
  for _, u in ipairs(g.list) do
    SIM.event.enumUnit = u
    fn()
  end
end
function GetFilterUnit() return SIM.event.filterUnit end
function GetEnumUnit() return SIM.event.enumUnit end
function BlzGroupGetSize(g) return g and #g.list or 0 end
function BlzGroupUnitAt(g, i) return g and g.list[i + 1] or nil end

-- Rects, Regions, Destructables, Pathing
function Rect(minX, minY, maxX, maxY) return { minX = minX, minY = minY, maxX = maxX, maxY = maxY } end
function RemoveRect(r) end
function GetRectMinX(r) return r.minX end
function GetRectMinY(r) return r.minY end
function GetRectMaxX(r) return r.maxX end
function GetRectMaxY(r) return r.maxY end
function GetRectCenterX(r) return (r.minX + r.maxX) * 0.5 end
function GetRectCenterY(r) return (r.minY + r.maxY) * 0.5 end
function CreateRegion() return { rects = {} } end
function RemoveRegion(reg) end
function RegionAddRect(reg, r) table.insert(reg.rects, r) end
function IsPointInRegion(reg, x, y)
  for _, r in ipairs(reg.rects) do
    if x >= r.minX and x <= r.maxX and y >= r.minY and y <= r.maxY then return true end
  end
  return false
end
function EnumDestructablesInRect(r, filter, cb)
  for _, d in pairs(SIM.destructables) do
    if d.x >= r.minX and d.x <= r.maxX and d.y >= r.minY and d.y <= r.maxY then
      SIM.event.enumDest = d
      cb()
    end
  end
end
function GetEnumDestructable() return SIM.event.enumDest end
function GetDestructableLife(d) return d and d.life or 0 end
function IsTerrainPathable(x, y, ptype)
  -- WC3 IsTerrainPathable returns TRUE when NOT pathable
  for _, u in ipairs(SIM.unwalkable) do
    local dx, dy = x - u.x, y - u.y
    if dx * dx + dy * dy <= u.r * u.r then return true end
  end
  return false
end
function GetFloatGameState(st) return SIM.timeOfDay end
function SetFloatGameState(st, v) SIM.timeOfDay = v end

-- Effects, Minimap Icons, TextTags, Lightning, Fog, Camera
function AddSpecialEffect(path, x, y)
  local fx = { id = SIM.nextId, path = path, x = x, y = y }
  SIM.nextId = SIM.nextId + 1
  SIM.effects[fx.id] = fx
  return fx
end
function AddSpecialEffectTarget(path, u, attach)
  local fx = { id = SIM.nextId, path = path, unit = u, attach = attach }
  SIM.nextId = SIM.nextId + 1
  SIM.effects[fx.id] = fx
  return fx
end
function DestroyEffect(fx) if fx then SIM.effects[fx.id] = nil end end
function BlzSetSpecialEffectScale(fx, s) if fx then fx.scale = s end end
function BlzSetSpecialEffectColor(fx, r, g, b) if fx then fx.color = { r, g, b } end end
function BlzSetSpecialEffectAlpha(fx, a) if fx then fx.alpha = a end end
function BlzSetSpecialEffectPosition(fx, x, y, z) if fx then fx.x = x; fx.y = y; fx.z = z end end
function BlzSetSpecialEffectYaw(fx, y) if fx then fx.yaw = y end end

function CreateMinimapIcon(x, y, r, g, b, path, fog)
  local ic = { id = SIM.nextId, x = x, y = y, r = r, g = g, b = b, path = path, visible = true }
  SIM.nextId = SIM.nextId + 1
  SIM.icons[ic.id] = ic
  return ic
end
function CreateMinimapIconOnUnit(u, r, g, b, path, fog)
  local ic = CreateMinimapIcon(u and u.x or 0, u and u.y or 0, r, g, b, path, fog)
  ic.unit = u
  return ic
end
function SetMinimapIconVisible(ic, v) if ic then ic.visible = not not v end end
function SetMinimapIconOrphanDestroy(ic, v) if ic then ic.orphan = not not v end end
function DestroyMinimapIcon(ic) if ic then SIM.icons[ic.id] = nil end end
function PingMinimap(x, y, dur) table.insert(SIM.pings, { x = x, y = y, dur = dur, t = SIM.clock }) end
function PingMinimapEx(x, y, dur, r, g, b, extra) PingMinimap(x, y, dur) end
function SkinManagerGetLocalPath(p) return p end

function CreateTextTag()
  local tt = { id = SIM.nextId, text = "", visible = true }
  SIM.nextId = SIM.nextId + 1
  SIM.texttags[tt.id] = tt
  return tt
end
function DestroyTextTag(tt) if tt then SIM.texttags[tt.id] = nil end end
function SetTextTagText(tt, s, sz) if tt then tt.text = s; tt.size = sz end end
function SetTextTagPos(tt, x, y, z) if tt then tt.x = x; tt.y = y; tt.z = z end end
function SetTextTagPosUnit(tt, u, z) if tt and u then tt.x = u.x; tt.y = u.y; tt.z = z end end
function SetTextTagColor(tt, r, g, b, a) if tt then tt.color = { r, g, b, a } end end
function SetTextTagVelocity(tt, vx, vy) end
function SetTextTagPermanent(tt, b) if tt then tt.permanent = b end end
function SetTextTagLifespan(tt, s)
  if not tt then return end
  local t = CreateTimer()
  TimerStart(t, math.max(0.05, s), false, function() DestroyTimer(t); DestroyTextTag(tt) end)
end
function SetTextTagFadepoint(tt, s) end
function SetTextTagVisibility(tt, v) if tt then tt.visible = not not v end end

function AddLightningEx(code, checkVis, x1, y1, z1, x2, y2, z2)
  local l = { id = SIM.nextId, code = code }
  SIM.nextId = SIM.nextId + 1
  SIM.lightnings[l.id] = l
  return l
end
function AddLightning(code, checkVis, x1, y1, x2, y2)
  return AddLightningEx(code, checkVis, x1, y1, 0, x2, y2, 0)
end
function MoveLightning(l, checkVis, x1, y1, x2, y2) end
function MoveLightningEx(l, checkVis, x1, y1, z1, x2, y2, z2) end
function SetLightningColor(l, r, g, b, a) end
function DestroyLightning(l) if l then SIM.lightnings[l.id] = nil end end

function CreateFogModifierRadius(p, st, x, y, r, shared, afterUnits)
  local fm = { id = SIM.nextId }
  SIM.nextId = SIM.nextId + 1
  SIM.fogmods[fm.id] = fm
  return fm
end
function FogModifierStart(fm) end
function FogModifierStop(fm) end
function DestroyFogModifier(fm) if fm then SIM.fogmods[fm.id] = nil end end

function PanCameraToTimed(x, y, dur) SIM.camera.x = x; SIM.camera.y = y end
function GetCameraTargetPositionX() return SIM.camera.x end
function GetCameraTargetPositionY() return SIM.camera.y end
function SetCameraField(f, v, dur) end
function DisplayTimedTextToPlayer(p, x, y, dur, msg)
  table.insert(SIM.chatLog, { pid = p and p.id or -1, msg = msg, t = SIM.clock })
end
function DisplayTextToPlayer(p, x, y, msg) DisplayTimedTextToPlayer(p, x, y, 10, msg) end
function DisplayTimedTextFromPlayer(p, x, y, dur, msg) DisplayTimedTextToPlayer(p, x, y, dur, msg) end
function ClearTextMessages() end

-- Sounds
function CreateSound(path, loop, is3d, stop, fadeIn, fadeOut, eax)
  local s = { id = SIM.nextId, path = path, vol = 100, pitch = 1.0 }
  SIM.nextId = SIM.nextId + 1
  SIM.sounds[s.id] = s
  return s
end
function CreateSoundFromLabel(label, loop, is3d, stop, fadeIn, fadeOut)
  local s = { id = SIM.nextId, label = label, vol = 100, pitch = 1.0 }
  SIM.nextId = SIM.nextId + 1
  SIM.sounds[s.id] = s
  return s
end
function StartSound(s)
  if s then
    table.insert(SIM.soundLog, { name = s.label or s.path, vol = s.vol, pitch = s.pitch, pid = SIM.localPid, t = SIM.clock })
  end
end
function StopSound(s, kill, fade) end
function SetSoundVolume(s, v) if s then s.vol = v end end
function SetSoundPitch(s, p) if s then s.pitch = p end end
function KillSoundWhenDone(s) end
function SetSoundDuration(s, d) end
function SetSoundChannel(s, c) end
function SetSoundDistances(s, a, b) end
function SetSoundDistanceCutoff(s, c) end
function SetSoundConeAngles(s, a, b, c) end
function SetSoundConeOrientation(s, x, y, z) end
function SetSoundPosition(s, x, y, z) end
function PlayMusic(m) end
function StopMusic(b) end
function PlayThematicMusic(m) end
function EndThematicMusic() end

-- Dialogs, Quests, Multiboard, Frames
function DialogCreate() return { msg = "", buttons = {} } end
function DialogDestroy(d) end
function DialogClear(d) if d then d.buttons = {} end end
function DialogSetMessage(d, m) if d then d.msg = m end end
function DialogAddButton(d, text, hotkey)
  local b = { text = text, hotkey = hotkey }
  if d then table.insert(d.buttons, b) end
  return b
end
function DialogDisplay(p, d, show) if d then d.shown = show; d.viewer = p end end

function CreateQuest() return { title = "", desc = "", enabled = true, completed = false, failed = false, items = {} } end
function DestroyQuest(q) end
function QuestSetTitle(q, s) if q then q.title = s end end
function QuestSetDescription(q, s) if q then q.desc = s end end
function QuestSetIconPath(q, s) end
function QuestSetRequired(q, b) end
function QuestSetCompleted(q, b) if q then q.completed = b end end
function QuestSetFailed(q, b) if q then q.failed = b end end
function QuestSetDiscovered(q, b) end
function QuestSetEnabled(q, b) if q then q.enabled = b end end
function QuestCreateItem(q) local it = { desc = "", done = false }; if q then table.insert(q.items, it) end return it end
function QuestItemSetDescription(it, s) if it then it.desc = s end end
function QuestItemSetCompleted(it, b) if it then it.done = b end end
function FlashQuestDialogButton() end

function CreateMultiboard() return {} end
function MultiboardSetRowCount(mb, n) end
function MultiboardSetColumnCount(mb, n) end
function MultiboardSetTitleText(mb, s) end
function MultiboardDisplay(mb, b) end
function MultiboardMinimize(mb, b) end
function MultiboardGetItem(mb, r, c) return {} end
function MultiboardReleaseItem(it) end
function MultiboardSetItemValue(it, s) end
function MultiboardSetItemStyle(it, a, b) end
function MultiboardSetItemWidth(it, w) end
function MultiboardSetItemIcon(it, ic) end

function CreateTimerDialog(t) return {} end
function TimerDialogSetTitle(td, s) end
function TimerDialogDisplay(td, b) end
function DestroyTimerDialog(td) end

local function makeFrame(name, parent)
  local f = { id = SIM.nextId, name = name or "", parent = parent, text = "", visible = true, enabled = true, w = 0, h = 0, x = 0, y = 0 }
  SIM.nextId = SIM.nextId + 1
  SIM.frames[f.id] = f
  return f
end
local originUi = makeFrame("ORIGIN_UI", nil)
function BlzLoadTOCFile(p) return true end
function BlzGetOriginFrame(o, idx) return originUi end
function BlzGetFrameByName(n, idx) return makeFrame(n, originUi) end
function BlzCreateFrame(name, parent, prio, ctx) return makeFrame(name, parent) end
function BlzCreateSimpleFrame(name, parent, ctx) return makeFrame(name, parent) end
function BlzCreateFrameByType(t, name, parent, inherits, ctx) return makeFrame(name, parent) end
function BlzDestroyFrame(f) if f then SIM.frames[f.id] = nil end end
function BlzFrameSetVisible(f, v) if f then f.visible = not not v end end
function BlzFrameIsVisible(f) return f and f.visible or false end
function BlzFrameSetText(f, s) if f then f.text = s or "" end end
function BlzFrameGetText(f) return f and f.text or "" end
function BlzFrameSetEnable(f, b) if f then f.enabled = not not b end end
function BlzFrameGetEnable(f) return f and f.enabled or false end
function BlzFrameSetSize(f, w, h) if f then f.w = w; f.h = h end end
function BlzFrameGetWidth(f) return f and f.w or 0 end
function BlzFrameGetHeight(f) return f and f.h or 0 end
function BlzFrameSetAbsPoint(f, pt, x, y) if f then f.x = x; f.y = y end end
function BlzFrameSetPoint(f, pt, rel, relPt, x, y) if f then f.rel = rel; f.rx = x; f.ry = y end end
function BlzFrameClearAllPoints(f) end
function BlzFrameSetTexture(f, tex, flag, blend) if f then f.tex = tex end end
function BlzFrameSetTextAlignment(f, v, h) end
function BlzFrameSetScale(f, s) end
function BlzFrameSetAlpha(f, a) end
function BlzFrameSetLevel(f, l) end
function BlzFrameSetTooltip(f, tip) end
function BlzFrameClick(f) SIM.clickFrame(f, GetLocalPlayer()) end
function BlzGetLocalClientWidth() return 1920 end
function BlzGetLocalClientHeight() return 1080 end
function BlzHideOriginFrames(b) end
function BlzEnableUIAutoPosition(b) end
function BlzSetUnitAbilityCooldown(u, id, lvl, cd) end

-- File / Preload / GameCache / Misc stubs
function PreloadGenClear() end
function PreloadGenStart() end
function Preload(s) end
function PreloadGenEnd(s) end
function InitGameCache(n) return {} end
function StoreInteger(gc, m, k, v) end
function SyncStoredInteger(gc, m, k) end
function BlzSendSyncData(p, d) return true end
function BlzGetTriggerSyncPrefix() return "" end
function BlzGetTriggerSyncData() return "" end
function TriggerRegisterPlayerSyncEvent(tr, p, prefix, fromServer) end
function FogEnable(b) end
function FogMaskEnable(b) end
function SetMapFlag(f, b) end
function SetTimeOfDayScale(s) end
function SuspendTimeOfDay(b) end
function GetWorldBounds() return Rect(-28672, -32256, 28672, 32256) end
function IsLocationInRegion(r, l) return false end
function Location(x, y) return { x = x, y = y } end
function RemoveLocation(l) end
function GetLocationZ(l) return 0 end
function MoveLocation(l, x, y) if l then l.x = x; l.y = y end end

-- Fallback metatable on _G to avoid nil crashes for obscure unused WC3 natives during full module load
local warnedMissing = {}
setmetatable(_G, {
  __index = function(_, k)
    if type(k) == "string" and (k:match("^EVENT_") or k:match("^UNIT_") or k:match("^PLAYER_")
       or k:match("^ABILITY_") or k:match("^ITEM_") or k:match("^FRAME") or k:match("^OSKEY_")
       or k:match("^MAP_") or k:match("^CAMERA_") or k:match("^SOUND_") or k:match("^GAME_")
       or k:match("^TEXMAP_") or k:match("^BLEND_") or k:match("^EFFECT_") or k:match("^RARITY_")
       or k:match("^SUBANIM_") or k:match("^WEAPON_") or k:match("^ATTACK_") or k:match("^DAMAGE_")
       or k:match("^DEFENSE_") or k:match("^REGEN_") or k:match("^MOVE_") or k:match("^TARGET_")) then
      defConst(k)
      return rawget(_G, k)
    end
    return nil
  end
})

-- Assertion helpers
function SIM.assert(cond, msg)
  if not cond then
    error("ASSERT FAILED: " .. tostring(msg), 2)
  end
end

function SIM.countTable(t)
  local n = 0
  for _ in pairs(t) do n = n + 1 end
  return n
end

-- Load CoreSystem (when loading out.lua directly) + script
local scriptPath = arg and arg[1]
local requestedSuite = (arg and arg[2]) or "all"
assert(scriptPath, "usage: brann_sim.lua <out.lua|war3map.lua> [suite]")

-- Intercept Program.Main() so loading out.lua defines all classes without running full map setup
local origMainCalled = false
local function loadScript(path)
  local fh = assert(io.open(path, "r"))
  local src = fh:read("*a")
  fh:close()

  -- If this is out.lua (no CoreSystem bundled), load CoreSystem + WCSharp.lua first
  if not src:find("local CoreSystem", 1, true) and not src:find("System.define", 1, true) then
    CSharpLuaSingleFile = true
    local coreBase = "/tmp/sl-lua/CSharp.lua/CSharp.lua/CoreSystem.Lua"
    package.path = coreBase .. "/?.lua;" .. coreBase .. "/?/init.lua;" .. package.path
    local mods = {
      "Core", "Interfaces", "Exception", "Math", "Number", "Char", "String", "Boolean",
      "Delegate", "Enum", "TimeSpan", "DateTime", "Collections.EqualityComparer", "Array",
      "Span", "MemoryExtensions", "ReadOnlySpan", "Type", "Collections.List",
      "Collections.Dictionary", "Collections.Queue", "Collections.Stack", "Collections.HashSet",
      "Collections.LinkedList", "Collections.SortedSet", "Collections.SortedList",
      "Collections.SortedDictionary", "Collections.PriorityQueue", "Collections.Linq",
      "Convert", "Random", "Text.StringBuilder", "Console", "IO.File", "Reflection.Assembly",
      "Threading.Timer", "Threading.Thread", "Threading.Task", "Utilities",
      "Globalization.Globalization", "Numerics.HashCodeHelper", "Numerics.Complex",
      "Numerics.Matrix3x2", "Numerics.Matrix4x4", "Numerics.Plane", "Numerics.Quaternion",
      "Numerics.Vector", "Numerics.Vector2", "Numerics.Vector3", "Numerics.Vector4",
    }
    for _, m in ipairs(mods) do require("CoreSystem." .. m) end
    -- WC3 has no debug.setmetatable, so Delegate.lua defines System.DelegateCombine/Remove; mirror that here
    System.DelegateCombine = System.DelegateCombine or System.Delegate.Combine
    System.DelegateRemove = System.DelegateRemove or System.Delegate.Remove
    local wcLua = "src/Warcraft.Cartographer/Lua/WCSharp.lua"
    local wf = io.open(wcLua, "r")
    if wf then
      local wsrc = wf:read("*a"); wf:close()
      assert(load(wsrc, "@" .. wcLua))()
    end
  end

  -- Expose InitCSharp and prevent auto-running full map Program.Main()
  src = src:gsub("local InitCSharp = function", "InitCSharp = function", 1)
  src = src:gsub("WarcraftLegacies%.Source%.Program%.Main%(%)", "-- suppressed by brann_sim")
  local chunk, err = load(src, "@" .. path)
  assert(chunk, "failed to load " .. path .. ": " .. tostring(err))
  chunk()
  if type(InitCSharp) == "function" then
    InitCSharp()
  elseif type(main) == "function" then
    for idx = 1, 64 do
      local n, v = debug.getupvalue(main, idx)
      if not n then break end
      if n == "InitCSharp" then v(); break end
    end
  end
end

loadScript(scriptPath)

-- Namespace shortcuts
local MT = WarcraftLegacies and MacroTools
local WL = WarcraftLegacies.Source
local SL = WL.ShatteredLegacies
local ADV = SL.Adventurer

-- Boot minimal deterministic game world for Brann
function SIM.bootBrann(opts)
  opts = opts or {}
  SIM.clock = 0.0
  SIM.timers = {}
  SIM.units = {}
  SIM.items = {}
  SIM.effects = {}
  SIM.icons = {}
  SIM.texttags = {}
  SIM.soundLog = {}
  SIM.chatLog = {}
  SIM.pings = {}
  SIM.unwalkable = {}
  SIM.localPid = 17

  -- Configure players: P0 Stormwind, P1 Ironforge, P2 Lordaeron, P3 Dalaran, P4 Night Elves, P5 Horde, P6 Scourge, P17 Brann
  for pid = 0, 27 do
    local p = Player(pid)
    p.slotState = PLAYER_SLOT_STATE_EMPTY
    p.controller = MAP_CONTROL_COMPUTER
    p.states[PLAYER_STATE_RESOURCE_GOLD] = 1000
    p.states[PLAYER_STATE_RESOURCE_LUMBER] = 0
    SIM.alliances[pid] = {}
    SIM.selected[pid] = {}
  end

  local activePids = { 0, 1, 2, 3, 4, 5, 6, 17 }
  for _, pid in ipairs(activePids) do
    Player(pid).slotState = PLAYER_SLOT_STATE_PLAYING
  end
  Player(0).controller = MAP_CONTROL_USER
  Player(17).controller = opts.botBrann and MAP_CONTROL_COMPUTER or MAP_CONTROL_USER

  -- Reset & start AiScheduler so all AiApi.Every(...) tasks tick on SIM.step(dt)
  if WL and WL.Ai and WL.Ai.AiScheduler then
    WL.Ai.AiScheduler.Tasks:Clear()
    WL.Ai.AiScheduler.SlotNo = 0
    -- Reset _started via a fresh timer if needed; always drive OnSlot via a 0.25s sim timer
    local sched = CreateTimer()
    TimerStart(sched, 0.25, true, function()
      WL.Ai.AiScheduler.SlotNo = WL.Ai.AiScheduler.SlotNo + 1
      local slot = WL.Ai.AiScheduler.SlotNo
      local tasks = WL.Ai.AiScheduler.Tasks
      local i = 0
      while i < tasks:getCount() do
        local tk = tasks:get(i)
        if tk.Stopped then
          tasks:RemoveAt(i)
        else
          if (slot - tk.Phase) % tk.Period == 0 then
            tk.Run()
          end
          i = i + 1
        end
      end
    end)
  end

  -- Initialize SoundLibrary, ControlPointManager & Adventurer
  if MT and MT.Sounds and MT.Sounds.SoundLibrary then
    MT.Sounds.SoundLibrary.Setup()
  end
  if not SIM.cpInit and MT and MT.ControlPoints and MT.ControlPoints.ControlPointManager then
    SIM.cpInit = true
    local cpm = MT.ControlPoints.ControlPointManager()
    MT.ControlPoints.ControlPointManager.setInstance(cpm)
  end
  ADV.AdventurerConfig.EnsureIds()
  ADV.AdventurerState.Reset()

  -- Ensure Brann hero exists cleanly in state
  local brannPlayer = Player(17)
  local hero = CreateUnit(brannPlayer, ADV.AdventurerConfig.BrannHeroId, ADV.AdventurerConfig.IronforgeX, ADV.AdventurerConfig.IronforgeY, 270)
  hero.int = 24; hero.str = 20; hero.agi = 18
  hero.hp = 750; hero.maxHp = 750; hero.mana = 360; hero.maxMana = 360
  hero.damage = 36; hero.range = 550; hero.armor = 2; hero.speed = 255; hero.atkCd = 1.9
  ADV.AdventurerState.Owner = brannPlayer
  ADV.AdventurerState.Hero = hero
  ADV.AdventurerState.Active = true
  ADV.AdventurerState.IsHuman = not opts.botBrann
  return hero, brannPlayer
end

-- Suites
SIM.suites["smoke"] = function()
  local hero, owner = SIM.bootBrann()
  SIM.assert(hero ~= nil and UnitAlive(hero), "Brann hero alive")
  SIM.assert(SL.Rules.Features.Brann == true, "Features.Brann default true")
  SIM.assert(SL.Rules.Features.BrannOath == true, "Features.BrannOath default true")
  SIM.assert(SL.Rules.Features.BrannSounds == true, "Features.BrannSounds default true")
  SIM.assert(SL.Rules.Features.BrannMapIcons == true, "Features.BrannMapIcons default true")
  SIM.assert(SL.Rules.Features.BrannPanel == true, "Features.BrannPanel default true")
  SIM.assert(SL.Rules.Features.BrannLongContracts == false, "Features.BrannLongContracts default false")
  SIM.assert(SL.Rules.Features.BrannNewBosses == true, "Features.BrannNewBosses default true")
  SIM.assert(SL.Rules.Features.BrannEndGame == false, "Features.BrannEndGame stays false")
  ADV.Story.Cue.ResetForTest()
  ADV.Story.Cue.Play("contract.done", owner, 0)
  SIM.assert(ADV.Story.Cue.PlayedCount == 1 and ADV.Story.Cue.LastKey == "contract.done", "Cue stub records play")
  ADV.Contracts.ContractCatalogue.EnsureLoaded()
  SIM.assert(ADV.Contracts.ContractCatalogue.All:getCount() == 33, "33 contracts registered")
  -- Verify timers advance deterministically
  local baseTimers = SIM.countTable(SIM.timers)
  local fired = false
  local t = CreateTimer()
  TimerStart(t, 2.5, false, function() fired = true; DestroyTimer(t) end)
  SIM.step(3.0)
  SIM.assert(fired, "timer fired on step")
  SIM.assert(SIM.countTable(SIM.timers) == baseTimers, "no leaked timers after cleanup")
end

SIM.suites["repairs"] = function()
  local hero, owner = SIM.bootBrann()

  -- A2: Two MarkSets do not kill each other's channel
  local m1 = ADV.Contracts.MarkSet(5.0)
  local m2 = ADV.Contracts.MarkSet(5.0)
  m1:Add(1000, 1000, false)
  m2:Add(5000, 5000, false)
  SetUnitPosition(hero, 1000, 1000)
  m1:Tick(1.0)
  m2:Tick(1.0) -- m2 must NOT stop m1's channel
  SIM.assert(m1:SecondsLeft() > 0 and m1:SecondsLeft() < 5.0, "A2: m1 channel stays active when m2 ticks")
  m1:Remove(); m2:Remove()

  -- A3: contract.fail and n2.gadgetzan exist in LinesCore
  ADV.Story.LinesCore.EnsureLoaded()
  SIM.assert(ADV.Story.LinesCore.All:ContainsKey("contract.fail"), "A3: contract.fail exists")
  SIM.assert(ADV.Story.LinesCore.All:ContainsKey("n2.gadgetzan"), "A3: n2.gadgetzan exists")
  SIM.assert(ADV.Story.LinesCore.All:ContainsKey("dock.r11"), "D12: dock.r11 exists")

  -- A13: Falric & Marwyn recast dismisses previous living pair
  local arthas = CreateUnit(Player(0), FourCC("Hart"), 0, 0, 270)
  UnitAddAbility(arthas, FourCC("A056"))
  SL.Events.FalricMarwynEvent.Setup()
  SIM.firePlayerUnitEvent(EVENT_PLAYER_UNIT_SPELL_EFFECT, arthas, { abilId = FourCC("A056") })
  local count1 = 0
  for _, u in pairs(SIM.units) do if u.alive and u.owner == Player(0) and u ~= arthas then count1 = count1 + 1 end end
  SIM.assert(count1 == 2, "A13: first cast spawns 2 captains")
  SIM.firePlayerUnitEvent(EVENT_PLAYER_UNIT_SPELL_EFFECT, arthas, { abilId = FourCC("A056") })
  SIM.step(0.1) -- 0.01 s timed life kills old pair
  local count2 = 0
  for _, u in pairs(SIM.units) do if u.alive and u.owner == Player(0) and u ~= arthas then count2 = count2 + 1 end end
  SIM.assert(count2 == 2, "A13: recast keeps only 2 living captains, got " .. count2)

  -- E8 + Correction C + A14 + D4: Break Bar 90% DR for allies (no invuln), Weak Point excludes Relic Savant, D4 heals only <=1500 by 25%
  ADV.Brann.DamageRules.Setup()
  ADV.Bosses.BossFrame.ResetForTest()
  ADV.Bosses.BossFrame.Setup()
  local enc = ADV.Bosses.BossFrame.Spawn("B1", "Ironaya", ADV.AdventurerConfig.BossIronayaId, 0, false, false,
    2000, 2000, 500, 0, "", "", "", nil, nil)
  ADV.Bosses.BossFrame.StartBreakBar(enc, 2, 8.0, true, nil)
  SIM.assert(not IsUnitInvulnerable(enc.Unit), "E8: boss not invulnerable during break bar")
  SIM.assert(ADV.Bosses.BossFrame.IsBarOpen(enc.Unit), "E8: IsBarOpen true")
  local ally = CreateUnit(Player(0), FourCC("hfoo"), 2100, 2000, 180)
  local hpBefore = GetUnitState(enc.Unit, UNIT_STATE_LIFE)
  UnitDamageTarget(ally, enc.Unit, 1000, true, false, ATTACK_TYPE_NORMAL, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS)
  local dmgTaken = hpBefore - GetUnitState(enc.Unit, UNIT_STATE_LIFE)
  SIM.assert(math.abs(dmgTaken - 100) < 1.0, "Correction C: ally deals 10% dmg during open bar, got " .. dmgTaken)

  -- A14: Break bar -> Weak Point burst = exact 4% max HP (no Relic Savant multiplier)
  SelectHeroSkill(hero, ADV.AdventurerConfig.RelicSavantId)
  SetUnitPosition(hero, 2100, 2000)
  ADV.Bosses.BossFrame.OnBreakPip(enc.Unit, true)
  ADV.Bosses.BossFrame.OnBreakPip(enc.Unit, true)
  ADV.Bosses.BossFrame.OnBreakPip(enc.Unit, true)
  SIM.assert(enc.WeakPointOpen, "Weak Point opened after 3 pips")
  local maxHp = GetUnitState(enc.Unit, UNIT_STATE_MAX_LIFE)
  local wpBefore = GetUnitState(enc.Unit, UNIT_STATE_LIFE)
  ADV.Bosses.BossFrame.OnBreakPip(enc.Unit, true)
  local wpDmg = wpBefore - GetUnitState(enc.Unit, UNIT_STATE_LIFE)
  SIM.assert(math.abs(wpDmg - maxHp * 0.04) < 2.0, "A14: Weak Point burst exact 4% without Relic Savant, got " .. wpDmg)

  -- D4: boss > 1500 away does not heal; boss within 1500 heals 25%
  SetUnitState(enc.Unit, UNIT_STATE_LIFE, maxHp * 0.5)
  SetUnitPosition(hero, 6000, 6000)
  ADV.Bosses.BossFrame.OnBrannDied()
  SIM.assert(math.abs(GetUnitState(enc.Unit, UNIT_STATE_LIFE) - maxHp * 0.5) < 1.0, "D4: far boss does not heal")
  SetUnitPosition(hero, 2200, 2000)
  ADV.Bosses.BossFrame.OnBrannDied()
  SIM.assert(math.abs(GetUnitState(enc.Unit, UNIT_STATE_LIFE) - maxHp * 0.75) < 1.0, "D4: near boss heals 25%")
  ADV.Bosses.BossFrame.ResetForTest()

  -- B8: EventContracts choice text uses "Costs 3 Favor:" instead of "(+3 Favor)"
  local dummyInst = ADV.Contracts.ContractInstance()
  dummyInst.Def = ADV.Contracts.ContractCatalogue.Get("EV-1")
  local ct1 = ADV.Contracts.EventContracts.ChoiceText(dummyInst, 1)
  SIM.assert(ct1:find("Costs 3 Favor:", 1, true) == 1, "B8: choice text starts with Costs 3 Favor:, got " .. tostring(ct1))
  SIM.assert(ADV.Contracts.EventContracts.ChoiceCost(dummyInst, 1) == 3, "B8: structured cost is 3")

  -- D11: SendAway keeps dead corpses, flees living and removes after 5 s
  local aliveGuard = CreateUnit(Player(24), FourCC("nZjq"), 3000, 3000, 0)
  local deadGuard = CreateUnit(Player(24), FourCC("nZjq"), 3050, 3000, 0)
  KillUnit(deadGuard)
  local list = System.List(WCSharp.Api.unit)()
  list:Add(aliveGuard); list:Add(deadGuard)
  ADV.AdventurerUtil.SendAway(list)
  SIM.assert(list:getCount() == 0, "D11: list cleared")
  SIM.assert(not aliveGuard.removed and aliveGuard.invulnerable, "D11: living flees invulnerable first")
  SIM.step(5.5)
  SIM.assert(aliveGuard.removed, "D11: living removed after 5 s")
  SIM.assert(not deadGuard.removed, "D11: dead corpse stays")
end

-- Helper: register a synthetic Team + Faction in FactionManager for Oath simulations
local function makeTestTeam(name)
  local ok, existing = pcall(function()
    local all = MacroTools.Factions.FactionManager.GetAllTeams()
    for i = 0, all:getCount() - 1 do
      if all:get(i).Name == name then return all:get(i) end
    end
  end)
  if ok and existing then return existing end
  local t = MacroTools.Factions.Team(name)
  MacroTools.Factions.FactionManager.Register1(t)
  return t
end

local function makeTestFaction(name, team, slot, tradTeam)
  local existing = nil
  local ok, f = MacroTools.Factions.FactionManager.TryGetFactionByName(name)
  if ok and f then
    existing = f
  else
    local fac = MacroTools.Factions.Faction(name, PLAYER_COLOR_BLUE, "")
    fac.TraditionalTeam = tradTeam or team
    MacroTools.Factions.FactionManager.Register(fac)
    existing = fac
  end
  existing.ScoreStatus = 0 -- Undefeated
  local p = Player(slot)
  p.slotState = PLAYER_SLOT_STATE_PLAYING
  local pd = MacroTools.Extensions.PlayerExtensions.GetPlayerData(p)
  pd:SetTeam(team)
  pd:setFaction(existing)
  return existing
end

SIM.suites["oath"] = function()
  local hero, owner = SIM.bootBrann()
  local TS = WL.Setup.TeamSetup
  TS.NorthAlliance = makeTestTeam("North Alliance")
  TS.SouthAlliance = makeTestTeam("South Alliance")
  TS.NightElves = makeTestTeam("Night Elves")
  TS.Horde = makeTestTeam("Horde")
  TS.Legion = makeTestTeam("Legion")
  TS.ExplorersLeague = makeTestTeam("Explorers' League")
  local tGA = makeTestTeam("Great Alliance")
  SL.Events.GreatAlliance.Alliance = tGA

  local fSW = makeTestFaction("Stormwind", tGA, 0, TS.SouthAlliance)
  local fIF = makeTestFaction("Ironforge", tGA, 1, TS.SouthAlliance)
  local fLO = makeTestFaction("Lordaeron", tGA, 2, TS.NorthAlliance)
  local fDR = makeTestFaction("Druids", TS.NightElves, 3, TS.NightElves)
  local fOR = makeTestFaction("Frostwolf", TS.Horde, 4, TS.Horde)
  local fLG = makeTestFaction("Legion", TS.Legion, 5, TS.Legion)
  local fBR = makeTestFaction("Explorers' League", TS.ExplorersLeague, 17, TS.ExplorersLeague)

  -- Scenario 1: Great Alliance stands (SW 3, IF 2, LO 1 = 6 vs Druids 4) -> Great Alliance
  ADV.Contracts.Loyalty.Clear()
  ADV.EndGame.Oath.ResetForTest()
  SL.Events.TeamVictory.ResetForTest()
  for _ = 1, 3 do ADV.Contracts.Loyalty.RecordContractComplete(0, 0) end
  for _ = 1, 2 do ADV.Contracts.Loyalty.RecordContractComplete(1, 0) end
  ADV.Contracts.Loyalty.RecordContractComplete(2, 0)
  for _ = 1, 4 do ADV.Contracts.Loyalty.RecordContractComplete(3, 0) end
  local st1 = ADV.Contracts.Loyalty.Standings()
  SIM.assert(st1:get(0).Team == tGA and st1:get(0).Contracts == 6, "Oath ex1: GA=6 leads")

  -- Scenario 2: Great Alliance broken -> South 5, Night Elves 4, North 1
  MacroTools.Extensions.PlayerExtensions.GetPlayerData(Player(0)):SetTeam(TS.SouthAlliance)
  MacroTools.Extensions.PlayerExtensions.GetPlayerData(Player(1)):SetTeam(TS.SouthAlliance)
  MacroTools.Extensions.PlayerExtensions.GetPlayerData(Player(2)):SetTeam(TS.NorthAlliance)
  local st2 = ADV.Contracts.Loyalty.Standings()
  SIM.assert(st2:get(0).Team == TS.SouthAlliance and st2:get(0).Contracts == 5, "Oath ex2: South=5 leads")
  SIM.assert(st2:get(1).Team == TS.NightElves and st2:get(1).Contracts == 4, "Oath ex2: NE=4 second")
  SIM.assert(st2:get(2).Team == TS.NorthAlliance and st2:get(2).Contracts == 1, "Oath ex2: North=1 third")

  -- Scenario 3: Ironforge conquered by Horde -> South 3, Horde 2, NE 4 -> Night Elves
  MacroTools.Extensions.PlayerExtensions.GetPlayerData(Player(1)):SetTeam(TS.Horde)
  local st3 = ADV.Contracts.Loyalty.Standings()
  SIM.assert(st3:get(0).Team == TS.NightElves and st3:get(0).Contracts == 4, "Oath ex3: NE=4 leads when IF joins Horde")
  MacroTools.Extensions.PlayerExtensions.GetPlayerData(Player(1)):SetTeam(TS.SouthAlliance)

  -- Scenario 4: Destroyed client keeps points on its team
  fIF.ScoreStatus = 1 -- Defeated
  local st4 = ADV.Contracts.Loyalty.Standings()
  SIM.assert(st4:get(0).Team == TS.SouthAlliance and st4:get(0).Contracts == 5, "Oath ex4: defeated IF keeps South at 5")
  fIF.ScoreStatus = 0 -- Undefeated

  -- Scenario 5: Client turns evil (Legion) -> excluded, returns -> points back
  MacroTools.Extensions.PlayerExtensions.GetPlayerData(Player(0)):SetTeam(TS.Legion)
  local st5a = ADV.Contracts.Loyalty.Standings()
  SIM.assert(st5a:get(0).Team == TS.NightElves and st5a:get(0).Contracts == 4, "Oath ex5a: evil SW excluded")
  MacroTools.Extensions.PlayerExtensions.GetPlayerData(Player(0)):SetTeam(TS.SouthAlliance)
  local st5b = ADV.Contracts.Loyalty.Standings()
  SIM.assert(st5b:get(0).Team == TS.SouthAlliance and st5b:get(0).Contracts == 5, "Oath ex5b: SW returns -> South=5")

  -- Scenario 6: Tie on count broken by SizePoints, then LastOrder
  ADV.Contracts.Loyalty.Clear()
  ADV.Contracts.Loyalty.RecordContractComplete(0, 0) -- South: 1 contract, 1 sz
  ADV.Contracts.Loyalty.RecordContractComplete(3, 2) -- NE: 1 contract, 3 sz (L)
  local st6a = ADV.Contracts.Loyalty.Standings()
  SIM.assert(st6a:get(0).Team == TS.NightElves, "Oath tie1: bigger contract wins")
  ADV.Contracts.Loyalty.RecordContractComplete(0, 2) -- South: 2 contracts, 4 sz
  ADV.Contracts.Loyalty.RecordContractComplete(3, 0) -- NE: 2 contracts, 4 sz, LAST
  local st6b = ADV.Contracts.Loyalty.Standings()
  SIM.assert(st6b:get(0).Team == TS.NightElves, "Oath tie2: last completed wins exact tie")

  -- Scenario 7: 0 contracts -> Ironforge's team
  ADV.Contracts.Loyalty.Clear()
  local prevT, prevC = ADV.EndGame.Oath.PreviewTeam()
  SIM.assert(prevT == TS.SouthAlliance and prevC == 0, "Oath 0 contracts -> Ironforge team")

  -- Scenario 8: Swear joins team, TeamVictory.Count excludes Brann, SharedXP false, late win works
  ADV.Contracts.Loyalty.RecordContractComplete(0, 0)
  ADV.Contracts.Loyalty.RecordContractComplete(0, 0)
  SL.Events.TeamVictory.Win(TS.SouthAlliance)
  SIM.assert(SL.Events.TeamVictory.HasWon(TS.SouthAlliance), "TeamVictory.HasWon true")
  local beforeCount = SL.Events.TeamVictory.Count(TS.SouthAlliance)
  local swore = ADV.EndGame.Oath.Swear()
  SIM.assert(swore, "Oath.Swear succeeded")
  SIM.assert(ADV.AdventurerState.SwornTeam == TS.SouthAlliance, "SwornTeam is SouthAlliance")
  SIM.assert(MacroTools.Extensions.PlayerExtensions.GetPlayerData(owner).Team == TS.SouthAlliance, "E2: Brann SetTeam applied")
  SIM.assert(SL.Events.TeamVictory.Count(TS.SouthAlliance) == beforeCount, "D1: TeamVictory.Count excludes Brann")
  SIM.assert(not GetPlayerAlliance(owner, Player(0), ALLIANCE_SHARED_XP), "Diplomacy: no SharedXP with sworn teammate")
  SIM.assert(GetPlayerAlliance(owner, Player(0), ALLIANCE_SHARED_VISION), "Diplomacy: SharedVision with sworn teammate")

  -- Scenario 9: E6 AidLedger per client + E9 Locks 6-turn small team CD + D14 evil bounty
  ADV.Contracts.AidLedger.ResetForTest()
  ADV.Contracts.AidLedger.RecordForClient("Stormwind", 10, 600)
  local swFee, swBlock = ADV.Contracts.AidLedger.AdjustedFee(Player(0), 100)
  local ifFee, ifBlock = ADV.Contracts.AidLedger.AdjustedFee(Player(1), 100)
  SIM.assert(ifFee <= 100 and not ifBlock, "E6: Stormwind AV does not penalize Ironforge")
  ADV.Contracts.Locks.ResetForTest()
  ADV.Contracts.Locks.LockClient(3, 10) -- Night Elves has 1 client (<=3) -> 6 turns
  SIM.assert(ADV.Contracts.Locks.ClientUntilTurn:get(3) == 16, "E9: small team gets 6-turn CD, got " .. ADV.Contracts.Locks.ClientUntilTurn:get(3))

  -- D14: Evil bounty 100g on killing Brann
  ADV.Slot.Revival.NextBountyTurn = 0
  local legionGoldBefore = GetPlayerState(Player(5), PLAYER_STATE_RESOURCE_GOLD)
  local killerUnit = CreateUnit(Player(5), FourCC("hfoo"), 0, 0, 0)
  ADV.Slot.Revival.OnBrannDied(hero, killerUnit)
  SIM.assert(GetPlayerState(Player(5), PLAYER_STATE_RESOURCE_GOLD) == legionGoldBefore + 100, "D14: evil killer gets 100g bounty")
  ADV.Slot.Revival.CancelPending()
end

SIM.suites["sound_map"] = function()
  local hero, owner = SIM.bootBrann()
  ADV.Story.Cue.Setup()
  ADV.Story.Cue.ResetForTest()
  SIM.soundLog = {}

  -- Sound throttle: 1.5 s gap, higher priority preempts, lower/equal dropped
  ADV.AdventurerState.Clock = 10.0
  ADV.Story.Cue.Play("step.done", owner, 0) -- prio 2
  SIM.assert(#SIM.soundLog == 1, "Cue step.done played")
  ADV.AdventurerState.Clock = 10.5 -- within 1.5 s
  ADV.Story.Cue.Play("step.done", owner, 0) -- equal prio dropped
  SIM.assert(#SIM.soundLog == 1, "Cue equal prio within 1.5s dropped")
  ADV.Story.Cue.Play("boss.warn", owner, 0) -- prio 5 preempts prio 2
  SIM.assert(#SIM.soundLog == 2, "Cue higher prio preempts within 1.5s")

  -- Locality: playing for another player does not play on local client (P18)
  local beforeOther = #SIM.soundLog
  ADV.AdventurerState.Clock = 20.0
  ADV.Story.Cue.Play("contract.done", Player(0), 0)
  SIM.assert(#SIM.soundLog == beforeOther, "Cue locality: P0 sound not played on P18 client")

  -- Always cues (error, survey) ignore 1.5 s throttle
  local beforeErr = #SIM.soundLog
  ADV.Story.Cue.Play("error", owner, 0)
  ADV.Story.Cue.Play("survey.here", owner, 0)
  SIM.assert(#SIM.soundLog == beforeErr + 2, "Cue always events bypass throttle")

  -- Mute toggle silences playback
  ADV.Story.Cue.ToggleMute(owner)
  local beforeMute = #SIM.soundLog
  ADV.AdventurerState.Clock = 30.0
  ADV.Story.Cue.Play("oath", owner, 0)
  SIM.assert(#SIM.soundLog == beforeMute, "Cue mute suppresses sound")
  ADV.Story.Cue.ToggleMute(owner)

  -- Minimap icon caps: <= 6 closed, <= 13 open, 0 after ClearAll
  ADV.World.MapIcons.ClearAll()
  ADV.World.MapIcons.PanelOpen = false
  ADV.Digs.Dig.HasActive = true
  ADV.Digs.Dig.SearchX = 5000; ADV.Digs.Dig.SearchY = 5000
  ADV.World.MapIcons.Refresh()
  SIM.assert(ADV.World.MapIcons.ActiveIconCount <= 6, "MapIcons closed cap <= 6")
  SIM.assert(SIM.countTable(SIM.icons) == ADV.World.MapIcons.ActiveIconCount, "MapIcons matches active WC3 handles")
  ADV.World.MapIcons.PanelOpen = true
  ADV.World.MapIcons.Refresh()
  SIM.assert(ADV.World.MapIcons.ActiveIconCount <= 13, "MapIcons open cap <= 13")
  ADV.World.MapIcons.ClearAll()
  SIM.assert(SIM.countTable(SIM.icons) == 0, "MapIcons ClearAll leaves 0 icons")
  ADV.Digs.Dig.HasActive = false
end

SIM.suites["panel"] = function()
  local hero, owner = SIM.bootBrann()
  ADV.Contracts.ContractEngine.StopAndVoidAll()
  ADV.Contracts.LeagueDesk.ResetForTest()
  ADV.World.LeaguePanel.Built = false
  ADV.World.LeaguePanel.Setup()
  ADV.World.LeaguePanel.Build()
  SIM.assert(ADV.World.LeaguePanel.UseNewPanel, "Panel on by default")

  -- Post a contract for Stormwind (P0)
  local c1 = ADV.Contracts.ContractEngine.Post(Player(0), "OP-3", "none", true)
  SIM.assert(c1 ~= nil, "Posted OP-3 for panel test")

  -- Open panel: must NEVER change selection
  SIM.selected[17] = { [hero] = true }
  ADV.World.LeaguePanel.SetOpen(true)
  SIM.assert(ADV.World.LeaguePanel.IsOpen, "Panel opened")
  SIM.assert(SIM.selected[17][hero] == true, "Panel open did not alter selection")
  SIM.assert(ADV.World.LeaguePanel.OfferRowId(0) == c1.Id, "Offer row 0 shows OP-3")

  -- Accept via panel, verify Show + double-click GiveUp
  ADV.World.LeaguePanel.ClickAcceptForTest(0)
  SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 1, "Accepted via panel")
  ADV.Contracts.LeagueDesk.ShowJob(0)
  ADV.World.LeaguePanel.ClickGiveUpForTest(0) -- 1st click: confirm armed
  SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 1, "1st GiveUp click only arms confirm")
  ADV.World.LeaguePanel.ClickGiveUpForTest(0) -- 2nd click: abandons
  SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 0, "2nd GiveUp click abandons")

  -- Switch 10 times between new panel and old view without errors
  for i = 1, 10 do
    ADV.World.LeaguePanel.SwitchMode()
  end
  SIM.assert(ADV.World.LeaguePanel.UseNewPanel == true, "10 switches returns to new panel")

  -- Accept & complete in old view (UseNewPanel = false)
  ADV.World.LeaguePanel.SwitchMode()
  SIM.assert(ADV.World.LeaguePanel.UseNewPanel == false, "Old view active")
  local c2 = ADV.Contracts.ContractEngine.Post(Player(0), "OP-1", "none", true)
  SIM.assert(ADV.Contracts.LeagueDesk.AcceptOffer(c2.Id), "Accept works identically in old view")
  ADV.Contracts.ContractEngine.Complete(c2)
  SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 0, "Completed cleanly")

  -- Switch back and verify Esc closes panel
  ADV.World.LeaguePanel.SwitchMode()
  ADV.World.LeaguePanel.SetOpen(true)
  SIM.firePlayerEvent(EVENT_PLAYER_END_CINEMATIC, owner)
  SIM.assert(not ADV.World.LeaguePanel.IsOpen, "Esc closes panel")

  -- Verify mount toggle works once Gryphon unlocked
  ADV.AdventurerState.GryphonUnlocked = true
  ADV.AdventurerState.UseGryphonMount = true
  ADV.Contracts.LeagueDesk.ToggleMount()
  SIM.assert(ADV.AdventurerState.UseGryphonMount == false, "Mount toggle switched to Ram")
  ADV.Contracts.LeagueDesk.ToggleMount()
  SIM.assert(ADV.AdventurerState.UseGryphonMount == true, "Mount toggle switched to Gryphon")
end

SIM.suites["digs"] = function()
  local hero, owner = SIM.bootBrann()
  ADV.Digs.Dig.ResetForTest()
  ADV.Digs.Relics.ResetForTest()
  ADV.Digs.Dig.Setup()
  SelectHeroSkill(hero, ADV.AdventurerConfig.BeaconAbilId) -- learn W so Two Crystals can be tested

  -- Verify first dig is always Broken Statue (Type 2)
  SIM.assert(ADV.Digs.Dig.StartDigBySiteName("Loch Modan"), "Start Loch Modan dig")
  SIM.assert(ADV.Digs.Dig.SiteType == 2, "First dig is Broken Statue (2), got " .. tostring(ADV.Digs.Dig.SiteType))
  SIM.assert(not IsTerrainPathable(ADV.Digs.Dig.SearchX, ADV.Digs.Dig.SearchY, PATHING_TYPE_WALKABILITY), "Search point walkable")

  -- C6: Survey works while mounted (does NOT dismount)
  ADV.AdventurerState.Mounted = true
  SetUnitPosition(hero, ADV.Digs.Dig.AnchorX + 800, ADV.Digs.Dig.AnchorY)
  ADV.Digs.Survey.Cast(hero)
  SIM.assert(ADV.AdventurerState.Mounted == true, "C6: Survey keeps Brann mounted")

  -- Walk to anchor, Survey starts 3 s dig, dismounts cleanly without 8 s pause, opens site
  SetUnitPosition(hero, ADV.Digs.Dig.AnchorX, ADV.Digs.Dig.AnchorY)
  ADV.Digs.Survey.Cast(hero)
  SIM.assert(ADV.AdventurerState.Mounted == false, "Digging dismounts Brann")
  SIM.step(3.5)
  SIM.assert(ADV.Digs.Dig.SiteRevealed == true, "Dig site revealed after 3 s")

  -- Complete all 6 site types across all 31 sites (spot-verify walkability of every node)
  for s = 0, 30 do
    local stype = s % 6
    local theme = ADV.Digs.Dig.ThemeForSite(s)
    SIM.assert(ADV.Digs.Dig.StartDigAt(theme, s, false, stype), "Start site " .. s)
    ADV.Digs.Dig.RevealSite()
    SIM.assert(ADV.Digs.Dig.SiteRevealed, "Revealed site " .. s .. " type " .. stype)
    if stype == 0 then -- Rune Path
      for i = 0, 4 do
        SIM.assert(not IsTerrainPathable(ADV.Digs.Dig.NodeX(i), ADV.Digs.Dig.NodeY(i), PATHING_TYPE_WALKABILITY), "Rune walkable")
      end
    elseif stype == 3 then -- Two Crystals
      local dx = ADV.Digs.Dig.NodeX(0) - ADV.Digs.Dig.NodeX(1)
      local dy = ADV.Digs.Dig.NodeY(0) - ADV.Digs.Dig.NodeY(1)
      SIM.assert(dx * dx + dy * dy >= 1200 * 1200, "C12: Two Crystals >= 1200 apart")
    end
    ADV.Digs.Dig.CancelActive()
  end

  -- B1: Contract dig preempts personal dig and restores it after completion
  ADV.Digs.Dig.StartDigBySiteName("Wetlands")
  local personalSite = ADV.Digs.Dig.SiteIndex
  ADV.Digs.Dig.StartContractDig("Loch Modan")
  SIM.assert(ADV.Digs.Dig.IsContractDig == true and ADV.Digs.Dig.SiteIndex ~= personalSite, "Contract dig preempted personal dig")
  ADV.Digs.Dig.StartDigAt(0, ADV.Digs.Anchors.FindSite("Loch Modan"), true, 2) -- Broken Statue
  ADV.Digs.Dig.RevealSite()
  for i = 0, 2 do
    SetUnitPosition(hero, ADV.Digs.Dig.NodeX(i), ADV.Digs.Dig.NodeY(i))
    SIM.step(0.6)
  end
  SIM.assert(ADV.Digs.Dig.HasActive == true and ADV.Digs.Dig.SiteIndex == personalSite and not ADV.Digs.Dig.IsContractDig,
    "B1: Personal dig restored after contract dig completed")
  ADV.Digs.Dig.CancelActive()

  -- C16: All 8 collections + Highborne unlocked while Brann is dead -> applied on revive!
  ADV.Digs.Relics.ResetForTest()
  KillUnit(hero)
  local manaBefore = BlzGetUnitMaxMana(hero)
  for _ = 1, 3 do ADV.Digs.Relics.Award(4) end -- Highborne while dead
  SIM.assert(ADV.Digs.Relics.IsComplete(4), "Highborne complete")
  ADV.Slot.Revival.CompleteRevive(hero)
  SIM.assert(BlzGetUnitMaxMana(hero) == manaBefore + 150, "C16: Highborne +150 mana applied on revive")
  for _ = 1, 3 do ADV.Digs.Relics.Award(1) end -- Troll
  SIM.assert(ADV.Digs.Relics.SpeedBonus() == 20, "C16: Troll +20 speed")
  for _ = 1, 3 do ADV.Digs.Relics.Award(2) end -- Kaldorei
  SIM.assert(ADV.Digs.Relics.GlitterRange() == 600, "C16: Kaldorei 600 glitter")
  for _ = 1, 3 do ADV.Digs.Relics.Award(5) end -- Tol'vir
  SIM.assert(ADV.Digs.Relics.TrapAndBossFactor() == 0.75, "C16: Tol'vir -25% trap/boss dmg")
  for _ = 1, 3 do ADV.Digs.Relics.Award(7) end -- Titan
  SIM.assert(ADV.Digs.Relics.WatcherSlamPips() == 2, "C16: Titan Slam 2 pips")

  -- Foes.cs scaling math
  SIM.assert(ADV.Contracts.Foes.GuardHp(1) == 245 and ADV.Contracts.Foes.GuardDmg(1) == 7, "Foes L1 guard")
  SIM.assert(ADV.Contracts.Foes.DigGuardianHp(10) == 1350 and ADV.Contracts.Foes.DigGuardianDmg(10) == 30, "Foes L10 dig guardian")
end

SIM.suites["contracts"] = function()
  local hero, owner = SIM.bootBrann()
  local Features = SL.Rules.Features
  ADV.Contracts.ContractEngine.StopAndVoidAll()
  ADV.Contracts.ContractEngine.Setup()
  ADV.World.JournalStop2.ResetForTest()
  ADV.Digs.Dig.ResetForTest()
  ADV.Insurgency.InsurgencyDirector.Stop()
  SL.Terrain.UldumVeil.IsOpen = true

  -- Build minimal multi-faction world (seats, neutral camp, enemy CPs, distress) so all 33 contracts' Prepare() succeed
  local PD = MT.Extensions.PlayerExtensions.GetPlayerData
  local tSouth = makeTestTeam("South Alliance")
  local tNorth = makeTestTeam("North Alliance")
  local tHorde = makeTestTeam("Horde")
  local tScourge = makeTestTeam("Scourge")

  makeTestFaction("Stormwind", tSouth, 0)
  makeTestFaction("Ironforge", tSouth, 1)
  makeTestFaction("Lordaeron", tNorth, 2)
  makeTestFaction("Dalaran", tNorth, 3)
  makeTestFaction("Orcish Horde", tHorde, 5)
  makeTestFaction("Scourge", tScourge, 6)
  SL.Timelines.Core.FactionSurvival.Setup()

  local cpm = MT.ControlPoints.ControlPointManager.getInstance()
  local function addCp(pid, raw, cpName, x, y, withDefender)
    local id = FourCC(raw)
    local existing = WL.Ai.AiApi.SafeCp(id)
    if existing ~= nil then
      SetUnitOwner(existing.Unit, Player(pid), true)
      SetUnitPosition(existing.Unit, x, y)
      existing.Unit.name = cpName
      existing.Name = cpName
      if withDefender and not existing.Defender then
        existing.Defender = CreateUnit(Player(pid), FourCC("hgtw"), x, y, 270)
      end
      return existing
    end
    local u = CreateUnit(Player(pid), id, x, y, 270)
    u.name = cpName
    local cp = MT.ControlPoints.ControlPoint(u, 10, true)
    if withDefender then cp.Defender = CreateUnit(Player(pid), FourCC("hgtw"), x, y, 270) end
    cpm._byUnit:Add(u, cp)
    cpm._byUnitType:Add(id, cp)
    PD(Player(pid)).ControlPoints:Add(cp)
    return cp
  end

  addCp(0, "n010", "Stormwind City", 11000, -14000, true)
  addCp(1, "n015", "Ironforge", 13600, -5600, true)
  addCp(2, "n01G", "Lordaeron City", 11500, 9000, true)
  addCp(3, "n01B", "Dalaran", 10500, 5000, true)
  local hordeCp1 = addCp(5, "n07P", "Durotar", 12500, -11000, true)
  addCp(5, "n03M", "Thunderbluff", 12600, -10600, true)
  addCp(6, "n01L", "Stratholme", 13000, 8000, true)
  addCp(6, "n01M", "Brill", 12200, 8000, true)
  local campCp = addCp(PLAYER_NEUTRAL_AGGRESSIVE, "n020", "Andorhal", 12000, -13500, false)
  WL.Ai.SimpleBot._validCpIds = nil
  local prey = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("nkog"), 12050, -13500, 270)
  prey.maxHp = 800; prey.hp = 800
  CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("nkog"), 12100, -13500, 270)
  CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("nkog"), 12150, -13500, 270)

  -- Mark Ironforge (P1, same team as P0) & Lordaeron (P2) as distressed so OP-6 finds a distressed ally
  ADV.Contracts.Distress.Setup()
  SetPlayerAlliance(Player(0), Player(1), ALLIANCE_PASSIVE, true)
  SetPlayerAlliance(Player(1), Player(0), ALLIANCE_PASSIVE, true)
  ADV.Contracts.Distress.ForcedScore:set(1, 60)
  ADV.Contracts.Distress.ForcedScore:set(2, 60)
  ADV.Contracts.Distress.ForcedScore:set(0, 60)
  local loss = ADV.Contracts.Distress.CpLoss()
  loss.Turn = 0; loss.VictimSlot = 0; loss.AggressorSlot = 5; loss.Region = 4; loss.CpTypeId = FourCC("n07P")
  ADV.Contracts.Distress.RecentLosses:Add(loss)

  -- All 33 contract codes must exist in ContractCatalogue and be postable, acceptable, and cleanly
  -- terminable (complete, fail, abandon, client-lost) with Journal OFF and zero unit/mark leaks.
  local all33 = {
    "OP-1", "OP-2", "OP-3", "OP-4", "OP-5", "OP-6", "OP-7",
    "DW-1", "DW-2", "DW-3", "DW-4", "DW-5", "DW-6", "DW-7",
    "TH-1", "TH-2", "TH-3", "TH-4",
    "EV-1", "EV-2", "EV-3", "EV-4", "EV-5", "EV-6", "EV-7", "EV-8",
    "IN-3", "IN-6", "IN-7",
    "SC-1", "SC-2", "SC-3", "SC-4",
  }
  SIM.assert(#all33 == 33, "33 contract codes listed")

  -- Check all 33 at levels 1, 5, 10, 20: post -> accept -> complete, abandon, fail, client-lost
  local levels = { 1, 5, 10, 20 }
  for idx, code in ipairs(all33) do
    local lvl = levels[((idx - 1) % #levels) + 1]
    SetHeroLevel(hero, lvl, false)
    ADV.Contracts.ContractEngine.StopAndVoidAll()
    ADV.World.JournalStop2.ResetForTest()
    ADV.Digs.Dig.ResetForTest()
    ADV.Insurgency.InsurgencyDirector.Stop()
    ADV.AdventurerState.GryphonUnlocked = false

    -- Ensure prey alive for OP-4
    if code == "OP-4" and not UnitAlive(prey) then
      prey = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("nkog"), 12050, -13500, 270)
      prey.maxHp = 800; prey.hp = 800
    end

    -- Choose a valid client for this contract
    local client = Player(0)
    if code:sub(1, 3) == "DW-" then client = Player(1) end
    if code:sub(1, 3) == "SC-" then client = Player(6) end -- Scourge client for SC-1..4!

    -- Refill client gold so 33*4 runs never starve on gold
    SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, 5000)

    -- 1) Complete
    local c = ADV.Contracts.ContractEngine.Post(client, code, "none", true)
    SIM.assert(c ~= nil, "Posted " .. code .. " at L" .. lvl .. " lastChat=" .. tostring(SIM.chatLog[#SIM.chatLog] and SIM.chatLog[#SIM.chatLog].text))
    SIM.assert(ADV.Contracts.ContractEngine.Accept(c.Id), "Accepted " .. code)
    SIM.assert(c.WitnessReached == true, code .. " starts immediately on accept")
    ADV.Contracts.ContractEngine.Complete(c)
    SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 0, code .. " active=0 after Complete")
    SIM.assert(c.Marks == nil, code .. " marks cleaned after Complete")

    -- 2) Abandon
    local c2 = ADV.Contracts.ContractEngine.Post(client, code, "none", true)
    SIM.assert(c2 ~= nil and ADV.Contracts.ContractEngine.Accept(c2.Id), "Accepted " .. code .. " for Abandon")
    ADV.Contracts.ContractEngine.Abandon(c2.Id)
    SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 0, code .. " active=0 after Abandon")

    -- 3) Fail
    local c3 = ADV.Contracts.ContractEngine.Post(client, code, "none", true)
    SIM.assert(c3 ~= nil and ADV.Contracts.ContractEngine.Accept(c3.Id), "Accepted " .. code .. " for Fail")
    ADV.Contracts.ContractEngine.Fail(c3, "sim timeout")
    SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 0, code .. " active=0 after Fail")

    -- 4) Client lost (VoidWithRefund)
    local c4 = ADV.Contracts.ContractEngine.Post(client, code, "none", true)
    SIM.assert(c4 ~= nil and ADV.Contracts.ContractEngine.Accept(c4.Id), "Accepted " .. code .. " for Void")
    ADV.Contracts.ContractEngine.VoidWithRefund(c4, "client lost")
    SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 0, code .. " active=0 after Void")
  end

  -- Play-through tests of key mechanics:
  -- A) OP-3 Touch: 4 poles complete immediately on touch (no 1 s wait)
  ADV.Contracts.ContractEngine.StopAndVoidAll()
  ADV.Contracts.ContractEngine.Setup()
  local op3 = ADV.Contracts.ContractEngine.Post(Player(0), "OP-3", "none", true)
  ADV.Contracts.ContractEngine.Accept(op3.Id)
  for i = 0, 3 do
    SetUnitPosition(hero, op3.Marks.X:get(i), op3.Marks.Y:get(i))
    SIM.step(1.0)
  end
  SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 0, "OP-3 completes on instant Touch")

  -- B) Correction B (arrival gating): TH-2 spawns ZERO wagons until Brann arrives within 1200!
  ADV.Contracts.ContractEngine.StopAndVoidAll()
  ADV.Contracts.ContractEngine.Setup()
  SetUnitPosition(hero, -15000, -15000) -- far away
  local th2 = ADV.Contracts.ContractEngine.Post(Player(0), "TH-2", "none", true)
  ADV.Contracts.ContractEngine.Accept(th2.Id)
  SIM.step(5.0)
  SIM.assert(th2.WagonsSpawned == 0, "Correction B: TH-2 spawns 0 wagons while Brann is far away")
  SetUnitPosition(hero, th2.RoadAx, th2.RoadAy)
  SIM.step(1.5)
  SIM.assert(th2.WagonsSpawned == 1, "Correction B: TH-2 spawns first wagon upon Brann arrival")
  ADV.Contracts.ContractEngine.Abandon(th2.Id)

  -- C) Correction B + E7 scaling: OP-2 spawns 0 guards until Brann arrives, then 3 scaled guards
  SetHeroLevel(hero, 5, false)
  SetUnitPosition(hero, -15000, -15000)
  local op2 = ADV.Contracts.ContractEngine.Post(Player(0), "OP-2", "none", true)
  ADV.Contracts.ContractEngine.Accept(op2.Id)
  SIM.step(1.5)
  SIM.assert(op2.Spawns:getCount() == 0, "Correction B: OP-2 holds guard spawn until arrival")
  SetUnitPosition(hero, op2.TargetX + 900, op2.TargetY)
  SIM.step(1.5)
  SIM.assert(op2.Spawns:getCount() == 3, "E7: OP-2 spawns 3 scaled guards on arrival")
  SIM.assert(BlzGetUnitMaxHP(op2.Spawns:get(0)) == ADV.Contracts.Foes.GuardHp(5), "E7: guard HP matches L5 formula")
  ADV.Contracts.ContractEngine.Abandon(op2.Id)

  -- D) Shoot mode (EV-3): Blunderbuss hits 3 runes (2 pips each) -> GoalReached (opens Finding choice)
  local ev3 = ADV.Contracts.ContractEngine.Post(Player(0), "EV-3", "none", true)
  ADV.Contracts.ContractEngine.Accept(ev3.Id)
  SIM.assert(ev3.Marks.Mode == 3, "EV-3 uses Shoot mode (3)")
  for i = 0, 2 do
    local p = ev3.Marks.ShootTargets:get(i)
    ADV.Contracts.MarkSet.OnBlunderbussHit(p)
    ADV.Contracts.MarkSet.OnBlunderbussHit(p)
    SIM.step(1.0)
  end
  SIM.assert(ev3.GoalReached == true, "EV-3 reaches GoalReached via Shoot pips")
  ADV.Contracts.ContractEngine.Complete(ev3)
  SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 0, "EV-3 completes cleanly")

  -- E) Long mode toggle preserves old multi-step rules (e.g. OP-5 return leg)
  SL.Events.ThandolBridge.IsOpen = false
  Features.BrannLongContracts = true
  local op5Long = ADV.Contracts.ContractEngine.Post(Player(0), "OP-5", "none", true)
  ADV.Contracts.ContractEngine.Accept(op5Long.Id)
  SIM.assert(op5Long.LongMode == true, "OP-5 inherits BrannLongContracts=true")
  SetUnitPosition(hero, op5Long.Marks.X:get(0), op5Long.Marks.Y:get(0))
  SIM.step(5.0)
  SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 1 and op5Long.Stage == 1, "OP-5 Long mode requires return leg")
  ADV.Contracts.ContractEngine.Abandon(op5Long.Id)
  Features.BrannLongContracts = false

  -- F) OP-5 simple mode completes in one leg
  local op5Simple = ADV.Contracts.ContractEngine.Post(Player(0), "OP-5", "none", true)
  ADV.Contracts.ContractEngine.Accept(op5Simple.Id)
  SetUnitPosition(hero, op5Simple.Marks.X:get(0), op5Simple.Marks.Y:get(0))
  SIM.step(1.0)
  SIM.assert(ADV.Contracts.ContractEngine.Active:getCount() == 0, "OP-5 simple mode completes in 1 touch")

  -- G) Twists: Rush gives half turns and 1.5x gold
  local rushC = ADV.Contracts.ContractEngine.Post(Player(0), "OP-3", "none", true)
  rushC.Twist = 1 -- Rush
  local baseGold = rushC.Def.Gold
  SIM.assert(rushC:TwistSuffix() == " [Rush]", "TwistSuffix returns [Rush]")
  ADV.Contracts.ContractEngine.Abandon(rushC.Id)
  ADV.Contracts.ContractEngine.StopAndVoidAll()
end

SIM.suites["bosses"] = function()
  local hero, owner = SIM.bootBrann()
  ADV.Bosses.BossFrame.ResetForTest()
  ADV.Bosses.BossFrame.Setup()
  ADV.Brann.BrannSpells.Setup()
  SL.Rules.Features.BrannNewBosses = true
  SelectHeroSkill(hero, ADV.AdventurerConfig.BlunderbussId)
  SelectHeroSkill(hero, ADV.AdventurerConfig.BeaconAbilId)

  -- 1) Helper HP scaling: 1 player 40%, 2 players 70%, 3+ players 100%, dynamic join preserves HP%
  SetUnitPosition(hero, 18044, -11204)
  local b1 = ADV.Bosses.BossesStop2.WakeIronaya(0)
  SIM.assert(BlzGetUnitMaxHP(b1.Unit) == 8000, "Ironaya solo HP = 8000 (40% of 20k), got " .. BlzGetUnitMaxHP(b1.Unit))
  SetUnitState(b1.Unit, UNIT_STATE_LIFE, 4000) -- 50% HP
  local ally1 = CreateUnit(Player(0), FourCC("hfoo"), 18100, -11204, 270)
  SIM.step(1.0)
  SIM.assert(BlzGetUnitMaxHP(b1.Unit) == 14000, "Ironaya 2-player HP = 14000 (70%), got " .. BlzGetUnitMaxHP(b1.Unit))
  SIM.assert(math.abs(GetUnitState(b1.Unit, UNIT_STATE_LIFE) - 7000) < 5, "Dynamic HP scaling preserves 50% HP")
  local ally2 = CreateUnit(Player(1), FourCC("hfoo"), 18150, -11204, 270)
  SIM.step(1.0)
  SIM.assert(BlzGetUnitMaxHP(b1.Unit) == 20000, "Ironaya 3-player HP = 20000 (100%)")
  -- With 2+ other players near, Break Bar has 5 pips (vs 3 solo)
  SIM.assert(ADV.Bosses.BossFrame.HelperBarPips(18044, -11204) == 5, "5 pips with 2+ helpers")
  RemoveUnit(ally1); RemoveUnit(ally2)
  SIM.assert(ADV.Bosses.BossFrame.HelperBarPips(18044, -11204) == 3, "3 pips solo")

  -- 2) Break Bar: Q instant CD reset, 3 pips broken -> 4 s stun + 4 s Weak Point
  ADV.Bosses.BossFrame.StopBeam(b1)
  b1.BarOpen = false
  BlzStartUnitAbilityCooldown(hero, ADV.AdventurerConfig.BlunderbussId, 6.0)
  ADV.Bosses.BossFrame.StartBreakBar(b1, 3, 10.0, false, nil)
  SIM.assert(BlzGetUnitAbilityCooldownRemaining(hero, ADV.AdventurerConfig.BlunderbussId) == 0, "Q ready immediately on bar open")
  SIM.assert(b1.BarPipsLeft == 3, "Solo bar opens with 3 pips")
  ADV.Bosses.BossFrame.OnBreakPip(b1.Unit, true)
  ADV.Bosses.BossFrame.OnBreakPip(b1.Unit, true)
  ADV.Bosses.BossFrame.OnBreakPip(b1.Unit, true)
  SIM.assert(not b1.BarOpen, "Bar broken after 3 pips")
  SIM.assert(b1.Unit.paused == true, "Boss stunned on break")
  SIM.assert(b1.WeakPointOpen == true, "Weak Point opened on break")
  SIM.step(4.5)
  SIM.assert(b1.Unit.paused == false and not b1.WeakPointOpen, "4 s stun & 4 s Weak Point expire cleanly")

  -- 3) A8: Titan Watcher blocks Ironaya's rotating beam (Brann behind Watcher takes 0 dmg, Watcher takes 5% max HP/s)
  local watcher = CreateUnit(owner, ADV.AdventurerConfig.WatcherUnitId, 18044 + 200, -11204, 270)
  watcher.maxHp = 2000; watcher.hp = 2000
  ADV.AdventurerState.WatcherUnit = watcher
  SetUnitPosition(hero, 18044 + 380, -11204) -- directly behind Watcher on +X ray
  hero.maxHp = 1000; hero.hp = 1000
  ADV.Bosses.BossFrame.StartBreakBar(b1, 3, 12.0, false, nil)
  ADV.Bosses.BossFrame.StartRotatingBeam(b1)
  b1.BeamAngle = 0 -- aiming straight along +X at Watcher & Brann
  local wHpBefore = watcher.hp
  local hHpBefore = hero.hp
  SIM.step(2.5) -- windup 2.0 s + 0.5 s beam ticks
  SIM.assert(watcher.hp < wHpBefore, "A8: Watcher absorbed beam damage (5%/s)")
  SIM.assert(hero.hp == hHpBefore, "A8: Brann behind Watcher took 0 beam damage")
  ADV.AdventurerState.WatcherUnit = nil
  RemoveUnit(watcher)
  ADV.Bosses.BossFrame.Dismiss("B1")

  -- 4) Helper function: simulate solo mechanic-playing vs stand-and-shoot DPS comparison
  -- Mechanic-playing Brann lands Weak Points (+4% max HP each) + normal shots + Q; stand-and-shoot eats telegraphs & gets 0 WPs.
  local function runBossSim(name, spawnFn, level, mechanicFn)
    ADV.Bosses.BossFrame.ResetForTest()
    ADV.Bosses.BossFrame.Setup()
    SetHeroLevel(hero, level, false)
    hero.maxHp = 750 + level * 90; hero.hp = hero.maxHp; hero.mana = 500; hero.maxMana = 500
    local dps = 38 + level * 5 -- normal auto-attack + Q DPS
    local enc = spawnFn()
    SIM.assert(enc ~= nil and enc.Alive, name .. " spawned")
    local bx, by = GetUnitX(enc.Unit), GetUnitY(enc.Unit)
    SetUnitPosition(hero, bx + 220, by)
    local t = 0
    local wpHits = 0
    local qReadyAt = 0
    while enc.Alive and t < 240 do
      t = t + 0.5
      SIM.step(0.5)
      if not enc.Alive then break end
      -- Break open bars with Q (2.5 s CD during open bar)
      if enc.BarOpen and t >= qReadyAt then
        qReadyAt = t + 2.5
        ADV.Bosses.BossFrame.OnBreakPip(enc.Unit, true)
      end
      -- Consume Weak Point with Q immediately (+4% max HP burst!)
      if enc.WeakPointOpen and not enc.WeakPointShotUsed then
        if ADV.Bosses.BossFrame.OnBreakPip(enc.Unit, true) then
          wpHits = wpHits + 1
        end
      end
      -- Boss-specific mechanic handling (dodge/position/close chutes/shoot forges)
      if mechanicFn then
        mechanicFn(enc, t)
      else
        -- Orbit boss at 420 radius to dodge standard 10 s anti-army circles (350 r, 2 s delay)
        local orb = t * 0.8
        SetUnitPosition(hero, bx + 420 * math.cos(orb), by + 420 * math.sin(orb))
      end
      SIM.assert(UnitAlive(hero), name .. " mechanic Brann died at t=" .. t)
      -- Steady solo auto-attack DPS (reduced 90% when bar open)
      local mult = enc.BarOpen and 0.1 or 1.0
      UnitDamageTarget(hero, enc.Unit, dps * 0.5 * mult, true, true, ATTACK_TYPE_HERO, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS)
    end
    SIM.assert(not enc.Alive, name .. " beaten solo by mechanic script in " .. t .. "s (wpHits=" .. wpHits .. ", hpLeft=" .. math.floor(GetUnitState(enc.Unit, UNIT_STATE_LIFE)) .. ")")
    SIM.assert(wpHits >= 1, name .. " mechanic script triggered >= 1 Weak Point")
    return t
  end

  -- B1 Ironaya (L6): kites along northern arc behind Ironaya (outside south Smash cone & 350 r circles) + breaks Beam bar
  local tB1 = runBossSim("Ironaya", function()
    SetUnitPosition(hero, 18044, -11204 + 420)
    return ADV.Bosses.BossesStop2.WakeIronaya(0)
  end, 6, function(enc, t)
    -- Step cleanly between 4 northern points >550 apart every 1.5 s (never re-enters 350 r circle)
    local pts = { { -500, 200 }, { 0, 520 }, { 500, 200 }, { 0, 900 } }
    local p = pts[(math.floor(t / 1.5) % 4) + 1]
    SetUnitPosition(hero, GetUnitX(enc.Unit) + p[1], GetUnitY(enc.Unit) + p[2])
  end)

  -- B2 Stitches (L6): dodges 900-line Hook & Rot Cloud circles -> 4 s stun + Weak Point
  local tB2 = runBossSim("Stitches", function()
    SetUnitPosition(hero, 10304 + 480, -16512)
    return ADV.Bosses.BossesStop2.WakeStitches(0, 0)
  end, 6, function(enc, t)
    local bx, by = GetUnitX(enc.Unit), GetUnitY(enc.Unit)
    local a = (math.floor(t / 1.5) % 6) * 1.0472
    SetUnitPosition(hero, bx + 480 * math.cos(a), by + 480 * math.sin(a))
  end)

  -- B3 Thermaplugg (L7): runs onto open green-steam chutes (2 within 5 s -> Weak Point) + breaks 7 s Steam bar
  local tB3 = runBossSim("Thermaplugg", function()
    SetUnitPosition(hero, 7996 + 260, -5572)
    return ADV.Bosses.BossesStop2.WakeThermaplugg(0)
  end, 7, function(enc, t)
    -- Step across 120-deg vertices at r=390 (130 from 260-r chutes, always >= 390 > 350 away after 1 s and 2 s!)
    local step = math.floor(t / 1.0)
    local order = { 0, 2, 4, 1, 3, 5 }
    local a = order[(step % 6) + 1] * 1.0472
    SetUnitPosition(hero, 7996 + 390 * math.cos(a), -5572 + 390 * math.sin(a))
  end)

  -- B11a Sivara (L10): reads Sivara's blue/green glow, stands safely on opposite half & pulls Sivara into exploding half -> WP
  local tSiv = runBossSim("Sivara", function()
    SetUnitPosition(hero, -4556 + 380, 1400)
    return ADV.Bosses.BossesStop2.WakeSivara(2)
  end, 10, function(enc, t)
    local col = enc.Unit.color
    local west = (col and col[3] > col[2]) -- blue glow = West Frost; green glow = East Poison
    local ys = { -400, 400, 0, 800 }
    local dy = ys[(math.floor(t / 1.5) % 4) + 1]
    if col and col[1] < 200 then
      -- Sivara is glowing: lure her into her own exploding half while Brann stands safely on the opposite half!
      SetUnitPosition(enc.Unit, -4556 + (west and -80 or 80), 1400)
      SetUnitPosition(hero, -4556 + (west and 380 or -380), 1400 + dy)
    else
      SetUnitPosition(hero, -4556 + 380, 1400 + dy)
    end
  end)

  -- B11b Blackwater Behemoth (L14): keeps Beacon lit (0 darkness dmg), steps out of Bite circle -> WP, breaks Deep Breath
  local tBeh = runBossSim("Behemoth", function()
    SetUnitPosition(hero, 15672 + 350, -28364)
    local enc = ADV.Bosses.BossFrame.Spawn("B11b", "Blackwater Behemoth", ADV.AdventurerConfig.BossBehemothId,
      3, false, false, 15672, -28364, 800, ADV.AdventurerConfig.CoreBehemothId, "", "", "",
      ADV.Bosses.BossesStop3.TickBehemoth, nil)
    ADV.Bosses.BossesStop3.InitBehemoth(enc)
    local b = CreateUnit(owner, ADV.AdventurerConfig.BeaconUnitId, 15672 - 350, -28364, 270)
    ADV.AdventurerState.BeaconUnit = b
    ADV.AdventurerState.BeaconLevel = 1
    ADV.AdventurerState.BeaconExpiresAt = 99999
    SetUnitPosition(hero, 15672 - 350 + 420, -28364)
    return enc
  end, 14, function(enc, t)
    local a = (math.floor(t / 1.5) % 4) * 1.5708 -- 4 cardinal points at r=420 (594 apart!): inside 500 Beacon, outside 300 Bite & 350 circles!
    SetUnitPosition(hero, 15672 - 350 + 420 * math.cos(a), -28364 + 420 * math.sin(a))
    SIM.assert(ADV.Bosses.BossesStop3.IsInBehemothLight(enc, GetUnitX(hero), GetUnitY(hero)), "Brann stays in Beacon light")
  end)
  if ADV.AdventurerState.BeaconUnit then RemoveUnit(ADV.AdventurerState.BeaconUnit); ADV.AdventurerState.BeaconUnit = nil end

  -- Verify Behemoth darkness actually hurts when outside all light
  ADV.Bosses.BossFrame.ResetForTest(); ADV.Bosses.BossFrame.Setup()
  local behDark = ADV.Bosses.BossFrame.Spawn("B11b", "Blackwater Behemoth", ADV.AdventurerConfig.BossBehemothId,
    3, false, false, 15672, -28364, 800, 0, "", "", "", ADV.Bosses.BossesStop3.TickBehemoth, nil)
  ADV.Bosses.BossesStop3.InitBehemoth(behDark)
  SetUnitPosition(hero, 15672 + 750, -28364) -- far from all 4 fish (at 340 r) and no Beacon
  hero.maxHp = 2000; hero.hp = 2000
  SIM.step(2.0)
  SIM.assert(hero.hp < 2000, "Behemoth darkness deals 3% max HP/s outside light")
  ADV.Bosses.BossFrame.Dismiss("B11b")

  -- B12 Sjonnir (L14): shoots all 3 forges (2 pips each) -> 6 s Weak Point; <25% spawns 4 Earthen
  local forgeShotAt = 0
  local tSjo = runBossSim("Sjonnir", function()
    SetUnitPosition(hero, 128 + 420, 23424)
    local enc = ADV.Bosses.BossFrame.Spawn("B12", "Sjonnir", ADV.AdventurerConfig.BossSjonnirId,
      3, false, false, 128, 23424, 380, 0, "", "", "", ADV.Bosses.BossesStop3.TickSjonnir, nil)
    ADV.Bosses.BossesStop3.InitSjonnir(enc)
    return enc
  end, 14, function(enc, t)
    local a = (math.floor(t / 1.5) % 4) * 1.5708
    SetUnitPosition(hero, 128 + 440 * math.cos(a), 23424 + 440 * math.sin(a)) -- outside 300 lightning ring & 350 circles
    if t >= forgeShotAt then
      forgeShotAt = t + 2.5
      for i = 0, 2 do
        local f = ADV.Bosses.BossesStop3.SjonnirForges:get(i)
        if f ~= nil and ADV.Bosses.BossesStop3.ForgeSilentUntil:get(i) <= enc.Clock then
          ADV.Bosses.BossesStop3.OnForgeHit(f)
          break
        end
      end
    end
  end)

  -- Stand-and-shoot check on Ironaya: without dodging/WP/bar breaks, cannot beat Ironaya within the same time tB1!
  ADV.Bosses.BossFrame.ResetForTest(); ADV.Bosses.BossFrame.Setup()
  SetHeroLevel(hero, 6, false)
  hero.maxHp = 750 + 6 * 90; hero.hp = hero.maxHp
  local b1Stand = ADV.Bosses.BossesStop2.WakeIronaya(0)
  SetUnitPosition(hero, 18044, -11204 - 200) -- standing right in front of Smash cone (facing 270)
  local standDps = 38 + 6 * 5
  local elapsed = 0
  while b1Stand.Alive and UnitAlive(hero) and elapsed < tB1 do
    elapsed = elapsed + 0.5
    SIM.step(0.5)
    local mult = b1Stand.BarOpen and 0.1 or 1.0
    UnitDamageTarget(hero, b1Stand.Unit, standDps * 0.5 * mult, true, true, ATTACK_TYPE_HERO, DAMAGE_TYPE_NORMAL, WEAPON_TYPE_WHOKNOWS)
  end
  SIM.assert(b1Stand.Alive or not UnitAlive(hero), "Stand-and-shoot cannot beat Ironaya in mechanic time (" .. tB1 .. "s)")
  ADV.Bosses.BossFrame.ResetForTest()
end

SIM.suites["kit_equip"] = function()
  local hero, owner = SIM.bootBrann()
  ADV.Digs.Relics.ResetForTest()
  ADV.Brann.BrannSpells.Setup()
  ADV.Brann.BrannSpells.InitSwapButtons()
  SL.Rules.HeroBag.IsPatch3 = true
  ADV.Equipment.Loadout.Setup()
  ADV.Equipment.Gadgets.Setup()

  -- 1) Correction A: W/R hidden-ability swap (NO key events!)
  local W = ADV.AdventurerConfig.BeaconAbilId
  local WRec = ADV.AdventurerConfig.BrannRecallAbilId
  local R = ADV.AdventurerConfig.WatcherAbilId
  local RSlam = ADV.AdventurerConfig.BrannSlamAbilId
  SIM.assert(hero.hiddenAbils[WRec] == true and not hero.hiddenAbils[W], "WRec hidden initially, W visible")
  SIM.assert(hero.hiddenAbils[RSlam] == true and not hero.hiddenAbils[R], "RSlam hidden initially, R visible")

  -- Place Beacon & put W on cooldown -> W hides, WRec shows!
  local b = CreateUnit(owner, ADV.AdventurerConfig.BeaconUnitId, hero.x + 200, hero.y, 270)
  ADV.AdventurerState.BeaconUnit = b
  BlzStartUnitAbilityCooldown(hero, W, 60.0)
  ADV.Brann.BrannSpells.SyncSwapButtons()
  SIM.assert(hero.hiddenAbils[W] == true and hero.hiddenAbils[WRec] == false, "Correction A: W hidden & Recall shown while Beacon burns + W on CD")

  -- When W CD finishes, W returns so Brann can place a new Beacon!
  BlzEndUnitAbilityCooldown(hero, W)
  ADV.Brann.BrannSpells.SyncSwapButtons()
  SIM.assert(hero.hiddenAbils[W] == false and hero.hiddenAbils[WRec] == true, "Correction A: W restored when CD expires")
  RemoveUnit(b); ADV.AdventurerState.BeaconUnit = nil

  -- Watcher alive & Slam unused -> R hides, RSlam shows; after Slam used -> R returns!
  local w = CreateUnit(owner, ADV.AdventurerConfig.WatcherUnitId, hero.x + 150, hero.y, 270)
  ADV.AdventurerState.WatcherUnit = w
  ADV.AdventurerState.WatcherSlamUsed = false
  ADV.Brann.BrannSpells.SyncSwapButtons()
  SIM.assert(hero.hiddenAbils[R] == true and hero.hiddenAbils[RSlam] == false, "Correction A: R hidden & Slam shown while Watcher alive")
  ADV.AdventurerState.WatcherSlamUsed = true
  ADV.Brann.BrannSpells.SyncSwapButtons()
  SIM.assert(hero.hiddenAbils[R] == false and hero.hiddenAbils[RSlam] == true, "Correction A: R restored after Slam used")
  RemoveUnit(w); ADV.AdventurerState.WatcherUnit = nil

  -- 2) Command-bar D active ability (unified for all 3.0 trinkets & active gear) + unlosable Field Flask!
  ADV.Equipment.Loadout.LastCombatClock = -99
  local keyId = FourCC("IZ1p")
  local okEq, rsn = ADV.Equipment.Loadout.TryEquip(hero, keyId)
  SIM.assert(okEq, "Equipped Titan Key IZ1p: " .. tostring(rsn))
  SIM.assert(ADV.Equipment.Gadgets.CurrentDAbilityId() == FourCC("AZ74"), "Titan Key bound to D (AZ74)")
  local flailId = FourCC("IZ1u")
  local okFlail, rsnF = ADV.Equipment.Loadout.TryEquip(hero, flailId)
  SIM.assert(okFlail, "Equipped Flail of the Deep IZ1u: " .. tostring(rsnF))
  SIM.assert(ADV.Equipment.Gadgets.CurrentDAbilityId() == FourCC("AZ78"), "Flail of the Deep holds D (AZ78) as most recent active")
  -- Snapshot on death + revive preserves D and essential items without doubling
  ADV.Equipment.Loadout.SnapshotItemsOnDeath(hero)
  SIM.assert(ADV.Equipment.Loadout.SavedClassicItemIds:getCount() == 0, "Essential items excluded from SnapshotItemsOnDeath")
  ADV.Equipment.Loadout.VerifyItemsAfterRevive(hero)
  SIM.assert(ADV.Equipment.Gadgets.CurrentDAbilityId() == FourCC("AZ78"), "D ability persists after revive")

  -- Titan Key cast with no boss nearby refunds cooldown!
  ADV.Equipment.Gadgets.OnCommandBarCast(hero, FourCC("AZ74"))
  SIM.assert(BlzGetUnitAbilityCooldownRemaining(hero, FourCC("AZ74")) == 0, "Titan Key without boss refunds cooldown")
  ADV.Equipment.Loadout.UnequipSlot(hero, 7) -- clear Flail of the Deep -> Titan Key returns to D
  SIM.assert(ADV.Equipment.Gadgets.CurrentDAbilityId() == FourCC("AZ74"), "Titan Key returns to D after unequipping Flail")

  -- 2a) Steel Trap [E], Gyrocopter Air Strike [R], & Boss B4 Immol'thar Pylon puzzle
  ADV.Brann.BrannAirStrike.ResetForTest()
  ADV.Brann.BrannAirStrike.CastSteelTrap(hero, hero.x + 120, hero.y)
  ADV.Brann.BrannAirStrike.CastSteelTrap(hero, hero.x + 220, hero.y)
  ADV.Brann.BrannAirStrike.CastSteelTrap(hero, hero.x + 320, hero.y)
  SIM.assert(ADV.Brann.BrannAirStrike.Traps:getCount() == 2, "Steel Trap enforces base cap of 2 active traps")
  ADV.Brann.BrannAirStrike.CastAirStrike(hero, hero.x + 200, hero.y)
  SIM.step(9.0)
  ADV.Brann.BrannAirStrike.ResetForTest()

  ADV.Bosses.BossImmolthar.ResetForTest()
  local b4 = ADV.Bosses.BossImmolthar.Wake(1)
  SIM.assert(b4 ~= nil and b4.Alive and ADV.Bosses.BossImmolthar.LivingPylonCount() == 4, "Immol'thar spawns with 4 Arcane Pylons")
  SIM.assert(BlzIsUnitInvulnerable(b4.Unit) == true, "Immol'thar is invulnerable while Arcane Pylons stand")
  for pi = 0, 3 do
    KillUnit(ADV.Bosses.BossImmolthar.Pylons:get(pi))
  end
  ADV.Bosses.BossImmolthar.TickImmolthar(b4)
  SIM.assert(ADV.Bosses.BossImmolthar.LivingPylonCount() == 0 and BlzIsUnitInvulnerable(b4.Unit) == false,
    "Destroying all 4 Pylons breaks Immol'thar invulnerability")
  SIM.assert(b4.WeakPointOpen == true, "Breaking all 4 Pylons opens Immol'thar's Weak Point")
  ADV.Bosses.BossFrame.Dismiss("B4")
  ADV.Bosses.BossImmolthar.ResetForTest()

  -- 2b) Brann Talent Tree: Relic Savant auto-ranks, Lv 3/6/9/12/15/18 + boss early point, 3-tier scaling, reset
  ADV.Brann.BrannTalents.ResetForTest()
  ADV.AdventurerState.RelicSavantRank = 0
  SIM.assert(ADV.Brann.BrannTalents.ComputeSavantRankForLevel(15) == 4, "Relic Savant reaches rank 4 at Lv 15")
  SIM.assert(ADV.Brann.BrannTalents.ComputePointsForLevel(3) == 1, "1st talent point earned at Lv 3")
  SIM.assert(ADV.Brann.BrannTalents.ComputePointsForLevel(18) == 6, "6 talent points earned by Lv 18")
  ADV.Brann.BrannTalents.SyncForLevel(hero, 15)
  SIM.assert(ADV.AdventurerState.RelicSavantRank == 4, "SyncForLevel auto-ranked Relic Savant to 4")
  SIM.assert(ADV.Brann.BrannTalents.UnspentPoints() == 5, "SyncForLevel granted 5 talent points by Lv 15")
  ADV.Brann.BrannTalents.GrantBossBonusPoint(hero, "Ironaya")
  SIM.assert(ADV.Brann.BrannTalents.UnspentPoints() == 6, "Boss defeat granted +1 early talent point (6 total)")
  ADV.Brann.BrannTalents.SyncForLevel(hero, 18)
  SIM.assert(ADV.Brann.BrannTalents.UnspentPoints() == 6, "Total earned points cap cleanly at 6")
  SIM.assert(ADV.Brann.BrannTalents.Pick(hero, 1, 0, false), "Picked Crack the Shell (Row 2 Col 1)")
  SIM.assert(ADV.Brann.BrannTalents.Pick(hero, 1, 1, false) == false, "Cannot pick second talent in same row")
  local mBoss = ADV.Brann.BrannTalentHooks.ComputeOutgoingTalentMultPure(true, false, false, true, true, 5, true, true, false)
  local mCreep = ADV.Brann.BrannTalentHooks.ComputeOutgoingTalentMultPure(false, false, false, true, true, 5, true, true, false)
  local mPlayer = ADV.Brann.BrannTalentHooks.ComputeOutgoingTalentMultPure(false, true, false, true, true, 5, true, true, false)
  local mStruct = ADV.Brann.BrannTalentHooks.ComputeOutgoingTalentMultPure(false, true, true, true, true, 5, true, true, false)
  SIM.assert(mBoss > mCreep and mCreep > mPlayer and mPlayer > 1.0 and mStruct == 1.0,
    "3-tier scaling holds: Boss(" .. mBoss .. ") > Creep(" .. mCreep .. ") > Player(" .. mPlayer .. ") > 1 == Struct(" .. mStruct .. ")")
  SIM.assert(ADV.Brann.BrannTalents.ResetAll(hero, false), "ResetAll clears chosen talents")
  SIM.assert(ADV.Brann.BrannTalents.UnspentPoints() == 6, "All 6 points available after reset")

  -- 3) User Decision #5: Exactly 8 Smiths, Everlook & Howling Fjord workshop forge labels, R11 = Portal, 3 nearest revive workshops
  ADV.World.Workshops.ClearAll()
  ADV.World.Workshops.Setup()
  SIM.assert(ADV.World.Workshops.SmithCount() == 8, "User Decision #5: Exactly 8 Smiths spawned, got " .. ADV.World.Workshops.SmithCount())
  local evLabel = ADV.Equipment.Smith.SpecialtyLabelForWorkshop("Everlook")
  local hfLabel = ADV.Equipment.Smith.SpecialtyLabelForWorkshop("Howling Fjord")
  SIM.assert(evLabel:find("Frostbite") ~= nil and hfLabel:find("Flail") ~= nil, "Everlook & Howling Fjord have workshop specialty forge buttons")
  local near3 = ADV.World.Workshops.NearestOpenList(ADV.AdventurerConfig.IronforgeX, ADV.AdventurerConfig.IronforgeY, 3)
  SIM.assert(near3:getCount() == 3, "NearestOpenList returns 3 revive choices")
  local r11 = ADV.World.Routes.GetRoute(ADV.World.Routes.getRouteCount() - 1)
  SIM.assert(r11 ~= nil and r11.Id == "R11" and r11.Vehicle:find("MassTeleport") ~= nil, "R11 Dalaran-Area 52 uses Portal vehicle")

  -- 4) Drop 9: All 33 equipment pieces: equip -> verify non-zero stat/effect -> survive death/revive -> unequip -> exact stat identity!
  ADV.Equipment.Loadout.UnequipSlot(hero, 8) -- clear Titan Key from test 2
  ADV.Equipment.EquipEffects.ResetTracking()
  ADV.Equipment.EquipEffects.Reapply(hero)
  local baseStr, baseAgi, baseInt = hero.str, hero.agi, hero.int
  local baseHp, baseArmor, baseDmg = hero.maxHp, hero.armor, hero.damage
  local baseRange, baseSpeed, baseCd = hero.range, hero.speed, hero.atkCd

  ADV.Equipment.EquipCatalog.EnsureLoaded()
  local allEq = ADV.Equipment.EquipCatalog.All
  SIM.assert(allEq:getCount() == 36, "EquipCatalog has all 36 pieces, got " .. allEq:getCount())
  for i = 0, allEq:getCount() - 1 do
    local def = allEq:get(i)
    ADV.Equipment.Loadout.LastCombatClock = -99
    local ok, err = ADV.Equipment.Loadout.TryEquip(hero, def.ItemId)
    SIM.assert(ok, "Equip #" .. i .. " " .. def.IdStr .. " (" .. def.Name .. ") failed: " .. tostring(err))
    -- Verify specific stat/special effect while worn
    if def.IdStr == "IZ10" then SIM.assert(hero.int == baseInt + 3, "IZ10 +3 INT") end
    if def.IdStr == "IZ17" then SIM.assert(ADV.Equipment.EquipEffects.SurveyCooldownSec() == 2.0, "IZ17 Survey 2 s") end
    if def.IdStr == "IZ1e" then SIM.assert(ADV.Equipment.EquipEffects.RevealsTraps() == true, "IZ1e RevealsTraps") end
    if def.IdStr == "IZ1f" then SIM.assert(ADV.Equipment.EquipEffects.BossDamageFactor() == 0.85, "IZ1f -15% boss dmg") end
    if def.IdStr == "IZ1g" then SIM.assert(ADV.Equipment.EquipEffects.ChannelDuration(10.0) == 7.5, "IZ1g -25% channel") end
    if def.IdStr == "IZ1a" then SIM.assert(ADV.Equipment.EquipEffects.MountChannelSec() == 2.0, "IZ1a 2 s mount") end
    if def.IdStr == "IZ1h" then SIM.assert(ADV.Equipment.EquipEffects.SlowImmune() == true, "IZ1h slow immune") end
    if def.IdStr == "IZ1i" then SIM.assert(hero.str == baseStr + 4 and hero.agi == baseAgi + 4 and hero.int == baseInt + 4, "IZ1i +4 all") end
    if def.IdStr == "IZ1j" then SIM.assert(hero.damage == baseDmg + 22 and hero.range == baseRange + 100, "IZ1j +22 dmg +100 range") end
    if def.IdStr == "IZ1d" then SIM.assert(ADV.Equipment.EquipEffects.DigDurationSec() == 1.0, "IZ1d 1 s dig") end
    if def.IdStr == "IZ1w" then SIM.assert(ADV.Equipment.EquipEffects.HasPersonalLight() == true, "IZ1w personal light") end
    -- Survive death & revive without doubling stats or proxies
    ADV.Equipment.Loadout.SnapshotItemsOnDeath(hero)
    ADV.Equipment.Loadout.VerifyItemsAfterRevive(hero)
    -- Unequip and verify exact return to base stats!
    ADV.Equipment.Loadout.UnequipSlot(hero, def.Slot)
    SIM.assert(hero.str == baseStr and hero.agi == baseAgi and hero.int == baseInt, "Stats restored after " .. def.IdStr)
    SIM.assert(hero.maxHp == baseHp and math.abs(hero.armor - baseArmor) < 0.01 and hero.damage == baseDmg, "HP/Armor/Dmg restored after " .. def.IdStr)
    SIM.assert(math.abs(hero.range - baseRange) < 0.01 and math.abs(hero.speed - baseSpeed) < 0.01 and math.abs(hero.atkCd - baseCd) < 0.01, "Range/Speed/AtkCd restored after " .. def.IdStr)
  end

  -- 5) Drop 9: J1 step 2 does NOT auto-complete before Loch Modan dig; J2 triggers at level 5 (B5); J3 waits for J2 (B6)
  ADV.World.JournalJ1.ResetForTest()
  ADV.World.JournalJ1.EnsureStarted()
  ADV.World.JournalJ1.NoteWorkshopVisited("Ironforge")
  SIM.assert(ADV.World.JournalJ1.DidWorkshop == false, "J1 step 2 does NOT auto-complete before dig")
  ADV.World.JournalJ1.NoteDigCompleted("Loch Modan")
  ADV.World.JournalJ1.NoteIronforgeSmithVisited()
  SIM.assert(ADV.World.JournalJ1.DidWorkshop == true, "J1 step 2 completes when showing relic to Ironforge smith")
  ADV.World.JournalJ1.NoteMounted()
  SIM.assert(ADV.World.JournalJ1.Completed == true, "J1 completes after ride")

  ADV.World.JournalStop2.ResetForTest()
  ADV.World.JournalStop2.Setup()
  SetHeroLevel(hero, 2, false)
  SIM.step(10.5)
  SIM.assert(ADV.World.JournalStop2.J2Started == false, "B5: J2 does NOT start at level 2")
  SetHeroLevel(hero, 5, false)
  SIM.step(10.5)
  SIM.assert(ADV.World.JournalStop2.J2Started == true, "B5: J2 starts at level 5")
  SIM.assert(ADV.World.JournalStop2.J3Started == false, "B6: J3 waits until J2 is completed")
  ADV.World.JournalStop2.NoteIronayaDefeated()
  SIM.step(10.5)
  SIM.assert(ADV.World.JournalStop2.J3Started == true, "B6: J3 starts after J2 completed")

  -- 6) 0.89.5: Stormwind Workshop (14th), Cloak of Shadows ally-only invis (no self, no structures),
  --    multi-workshop RecipeEngine (78 recipes), Liberation priority, visible Boss Cores, Keeper's Map UI
  SIM.assert(#ADV.Equipment.RecipeData.WorkshopNames == 14, "RecipeData has all 14 Workshops (including Stormwind)")
  SIM.assert(ADV.Equipment.RecipeData.WorkshopNames:get(1) == "Stormwind" and ADV.Equipment.RecipeData.WorkshopActiveId:get(1) == "IZ1r",
    "Stormwind Workshop sells Cloak of Shadows (IZ1r) directly for Favor")
  SIM.assert(#ADV.Equipment.RecipeData.RecipeItemId == 78, "RecipeData has all 78 recipes")
  -- End-to-end auto-forge test: clear stray test items from slots 3..6, give Brann Favor + components + recipe -> auto-forges!
  for s = 3, 6 do
    if hero.items[s] then RemoveItem(hero.items[s]) end
  end
  ADV.Equipment.RecipeEngine.ResetForTest()
  SetPlayerState(owner, PLAYER_STATE_RESOURCE_LUMBER, 5)
  local recItemId = FourCC(ADV.Equipment.RecipeData.RecipeItemId:get(0))
  local recTargetId = FourCC(ADV.Equipment.RecipeData.RecipeOutId:get(0))
  local ingCsv = ADV.Equipment.RecipeData.RecipeInputsCsv:get(0)
  for code in string.gmatch(ingCsv, "[^,]+") do
    local ci = CreateItem(FourCC(code), hero.x, hero.y)
    UnitAddItem(hero, ci)
    ADV.Equipment.RecipeEngine.OnHeroPickup(hero, ci)
  end
  local ri = CreateItem(recItemId, hero.x, hero.y)
  UnitAddItem(hero, ri)
  ADV.Equipment.RecipeEngine.OnHeroPickup(hero, ri)
  local forgedFound = ADV.Equipment.Loadout.IsEquipped(ADV.Equipment.RecipeData.RecipeOutId:get(0))
  for s = 1, 6 do
    if hero.items[s] and hero.items[s].typeId == recTargetId then forgedFound = true end
  end
  for s = 0, 8 do
    if hero.equip[s] and hero.equip[s].typeId == recTargetId then forgedFound = true end
  end
  SIM.assert(forgedFound, "RecipeEngine auto-forged & equipped target item on recipe pickup with components carried")

  -- Cloak of Shadows target filter: allies (heroes/troops) YES, Brann NO, structures NO, enemies NO
  local allyFoot = CreateUnit(Player(0), FourCC("hfoo"), hero.x + 100, hero.y, 270)
  local allyTower = CreateUnit(Player(0), FourCC("htow"), hero.x + 120, hero.y, 270)
  allyTower.types[UNIT_TYPE_STRUCTURE] = true
  local enemyFoot = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("hfoo"), hero.x + 140, hero.y, 270)
  SetPlayerAlliance(owner, Player(0), ALLIANCE_PASSIVE, true)
  SetPlayerAlliance(Player(0), owner, ALLIANCE_PASSIVE, true)
  SIM.assert(ADV.Equipment.Gadgets.IsCloakEligible(allyFoot) == true, "Cloak of Shadows affects allied non-structure units")
  SIM.assert(ADV.Equipment.Gadgets.IsCloakEligible(hero) == false, "Cloak of Shadows never affects Brann himself")
  SIM.assert(ADV.Equipment.Gadgets.IsCloakEligible(allyTower) == false, "Cloak of Shadows never affects structures")
  SIM.assert(ADV.Equipment.Gadgets.IsCloakEligible(enemyFoot) == false, "Cloak of Shadows never affects enemies")
  SIM.assert(ADV.Equipment.Gadgets.CastCloakOfShadows(hero) == 1, "CastCloakOfShadows cloaks exactly the 1 allied non-structure unit")
  RemoveUnit(allyFoot); RemoveUnit(allyTower); RemoveUnit(enemyFoot)

  -- Liberation priority: active CP contract client > Sworn > nearest friendly ally > lastGood
  SIM.assert(ADV.Slot.Liberation.ResolveOwnerSlotPure(2, 4, true, 5, true, 1, 3) == 4, "Liberation gives CP to active contract client first")
  SIM.assert(ADV.Slot.Liberation.ResolveOwnerSlotPure(2, -1, false, 5, true, 1, 3) == 2, "Liberation falls back to Sworn teammate when no contract client")
  SIM.assert(ADV.Slot.Liberation.ResolveOwnerSlotPure(-1, -1, false, 5, true, 1, 3) == 1, "Liberation falls back to nearest friendly ally before stale lastGood")

  -- Boss Cores stay visible as real items (not deleted on pickup)
  ADV.Equipment.Loadout.ResetForTest()
  local coreItem = CreateItem(ADV.AdventurerConfig.CoreIds:get(0), hero.x, hero.y)
  UnitAddItem(hero, coreItem)
  SIM.firePlayerUnitEvent(EVENT_PLAYER_UNIT_PICKUP_ITEM, hero, { item = coreItem })
  SIM.assert(ADV.Equipment.Loadout.CoreCount() >= 1, "Boss Core counted while carried")
  SIM.assert(not coreItem.removed, "Boss Core item stays visible in inventory (not deleted)")

  -- Keeper's Map UI opens cleanly across 0..3 obelisk stages and closes cleanly
  ADV.EndGame.KeepersMapUi.OpenFor(owner, 0)
  SIM.assert(ADV.EndGame.KeepersMapUi.Built == true and ADV.EndGame.KeepersMapUi.IsOpen == true, "Keeper's Map UI builds & opens at stage 0")
  ADV.EndGame.KeepersMapUi.OpenFor(owner, 2)
  ADV.EndGame.KeepersMapUi.OpenFor(owner, 3)
  ADV.EndGame.KeepersMapUi.Close()
  SIM.assert(ADV.EndGame.KeepersMapUi.IsOpen == false, "Keeper's Map UI closes cleanly")

  -- HeroBag Patch 3.0 slot polling uses ConvertLoadoutSlot cleanly without Lua runtime error
  local eq0 = SL.Rules.HeroBag.Equipped(hero, 0)
  SIM.assert(eq0 == nil or eq0.typeId ~= nil, "HeroBag.Equipped(hero, 0) runs cleanly with ConvertLoadoutSlot")
end

SIM.suites["titan"] = function()
  local hero, owner = SIM.bootBrann()
  -- User Decision #4: BrannEndGame MUST stay false by default!
  SIM.assert(SL.Rules.Features.BrannEndGame == false, "User Decision #4: Features.BrannEndGame stays false")

  -- 1) 3 Obelisks (down from 6) + key dig
  ADV.EndGame.ObelisksAndKey.ResetForTest()
  ADV.EndGame.ObelisksAndKey.DrawObelisksAndKey()
  SIM.assert(ADV.EndGame.ObelisksAndKey.Obelisks:getCount() == 3, "Section 10: Draws exactly 3 obelisks")
  ADV.EndGame.ObelisksAndKey.ObelisksRead = 3
  local okMiss = ADV.EndGame.ObelisksAndKey.TryDigKeyPure(0, 0, 10)
  SIM.assert(not okMiss, "Key dig misses far away")
  local okCd = ADV.EndGame.ObelisksAndKey.TryDigKeyPure(ADV.EndGame.ObelisksAndKey.KeyX, ADV.EndGame.ObelisksAndKey.KeyY, 11)
  SIM.assert(not okCd, "Key dig respects 3-turn cooldown")
  local okHit = ADV.EndGame.ObelisksAndKey.TryDigKeyPure(ADV.EndGame.ObelisksAndKey.KeyX, ADV.EndGame.ObelisksAndKey.KeyY, 13)
  SIM.assert(okHit and ADV.EndGame.ObelisksAndKey.HasKey, "Key dig succeeds at KeyX, KeyY after cooldown")

  -- 2) V0-L7R-0N boarding, 3 s Laser Barrage sweep, 5 Proximity Mines (60 s), 10 s Orbital Drop onto friendly CP
  ADV.EndGame.TitanVoltron.ResetForTest()
  ADV.EndGame.TitanVoltron.Spawn(hero.x + 100, hero.y, false)
  local titan = ADV.EndGame.TitanVoltron.Titan
  SIM.assert(titan ~= nil and not ADV.EndGame.TitanVoltron.BrannInside, "Titan spawns empty")
  ADV.EndGame.TitanVoltron.BoardOrLeave()
  SIM.assert(ADV.EndGame.TitanVoltron.BrannInside == true, "Brann boarded V0-L7R-0N")

  -- Laser Barrage: 3 s sweep hits enemy along beam, cleans up at 3 s
  local foe = CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("nkog"), titan.x + 350, titan.y, 270)
  foe.maxHp = 1000; foe.hp = 1000
  ADV.EndGame.TitanVoltron.StartLaserBarrage(foe.x, foe.y)
  SIM.assert(ADV.EndGame.TitanVoltron.LaserActive == true, "Laser Barrage active")
  SIM.step(3.2)
  SIM.assert(not ADV.EndGame.TitanVoltron.LaserActive, "Laser Barrage stops cleanly after 3 s")
  SIM.assert(foe.hp < 1000, "Laser Barrage damaged enemy along sweep")

  -- Proximity Mines: 5 visible mines lasting 60 s, detonate on enemy within 160
  ADV.EndGame.TitanVoltron.DeployProximityMines()
  SIM.assert(ADV.EndGame.TitanVoltron.ActiveMines:getCount() == 5, "5 proximity mines deployed")
  local m0 = ADV.EndGame.TitanVoltron.ActiveMines:get(0)
  local foeHpBefore = foe.hp
  SetUnitPosition(foe, m0.X, m0.Y)
  SIM.step(0.5)
  SIM.assert(ADV.EndGame.TitanVoltron.ActiveMines:getCount() == 4, "Mine detonated on enemy contact")
  SIM.assert(foe.hp < foeHpBefore, "Mine dealt AoE damage")
  ADV.AdventurerState.Clock = ADV.AdventurerState.Clock + 65
  SIM.step(0.5)
  SIM.assert(ADV.EndGame.TitanVoltron.ActiveMines:getCount() == 0, "Remaining mines expire cleanly after 60 s")
  RemoveUnit(foe)

  -- Orbital Drop: 10 s channel, ONLY onto friendly CP on 2nd+ drops, cancels if Titan moves
  local cpm = MT.ControlPoints.ControlPointManager.getInstance()
  local friendlyCp = WL.Ai.AiApi.SafeCp(FourCC("n010"))
  if friendlyCp == nil then
    local uCp = CreateUnit(Player(0), FourCC("n010"), 11000, -14000, 270)
    uCp.name = "Stormwind City"
    friendlyCp = MT.ControlPoints.ControlPoint(uCp, 10, true)
    cpm._byUnit:Add(uCp, friendlyCp)
    cpm._byUnitType:Add(FourCC("n010"), friendlyCp)
    WL.Ai.SimpleBot._validCpIds = nil
  end
  SetUnitOwner(friendlyCp.Unit, owner, true)
  ADV.EndGame.TitanVoltron.FirstDropUsed = true
  SetPlayerState(owner, PLAYER_STATE_RESOURCE_LUMBER, 6)
  -- Reject non-friendly target (no CP nearby) with 0 Favor spent
  local badDrop = ADV.EndGame.TitanVoltron.TryOrbitalDrop(-20000, -20000)
  SIM.assert(not badDrop and ADV.World.Favor.Get() == 6, "2nd Orbital Drop rejects non-friendly spot with 0 Favor spent")
  -- Accept friendly CP target, then move Titan -> cancels & refunds 3 Favor!
  local okDrop = ADV.EndGame.TitanVoltron.TryOrbitalDrop(GetUnitX(friendlyCp.Unit), GetUnitY(friendlyCp.Unit))
  SIM.assert(okDrop and ADV.EndGame.TitanVoltron.OrbitalChannelling and ADV.World.Favor.Get() == 3, "Orbital Drop starts 10 s channel & charges 3 Favor")
  SetUnitPosition(titan, titan.x + 200, titan.y)
  SIM.step(0.5)
  SIM.assert(not ADV.EndGame.TitanVoltron.OrbitalChannelling and ADV.World.Favor.Get() == 6, "Moving cancels Orbital Drop & refunds 3 Favor")
  -- Stationary 10 s channel lands Titan at friendly CP!
  SIM.assert(ADV.EndGame.TitanVoltron.TryOrbitalDrop(GetUnitX(friendlyCp.Unit), GetUnitY(friendlyCp.Unit)), "Restart Orbital Drop")
  ADV.AdventurerState.Clock = ADV.AdventurerState.Clock + 10.5
  SIM.step(0.5)
  SIM.assert(not ADV.EndGame.TitanVoltron.OrbitalChannelling, "Orbital Drop finished after 10 s")
  SIM.assert(math.abs(titan.x - GetUnitX(friendlyCp.Unit)) < 10 and math.abs(titan.y - GetUnitY(friendlyCp.Unit)) < 10, "Titan landed on friendly CP")
  ADV.EndGame.TitanVoltron.ResetForTest()
end

SIM.suites["patch_0895"] = function()
  local hero, owner = SIM.bootBrann()
  SL.Rules.HeroBag.IsPatch3 = true

  -- 1) Workshop SELL_ITEM purchase of Direct Active (Flash Powder IZ1m) + dedup against PICKUP_ITEM
  ADV.Equipment.RecipeEngine.ResetForTest()
  ADV.World.Workshops.Setup()
  SetPlayerState(owner, PLAYER_STATE_RESOURCE_LUMBER, 5)
  local fp = CreateItem(FourCC("IZ1m"), hero.x, hero.y)
  SIM.firePlayerUnitEvent(EVENT_PLAYER_UNIT_SELL_ITEM, hero, { buyer = hero, item = fp })
  SIM.assert(ADV.World.Favor.Get() == 4, "SELL_ITEM charges 1 Favor for Flash Powder (IZ1m)")
  SIM.assert(not fp.removed, "Flash Powder stays in inventory/equipped (not deleted)")
  -- Firing PICKUP_ITEM for the exact same item handle must be deduplicated (no double Favor charge!)
  SIM.firePlayerUnitEvent(EVENT_PLAYER_UNIT_PICKUP_ITEM, hero, { item = fp })
  SIM.assert(ADV.World.Favor.Get() == 4, "Duplicate PICKUP_ITEM after SELL_ITEM does not double-charge Favor")

  -- 2) Feign Death [V]: activates pose + invulnerability, wakes cleanly
  ADV.Brann.FeignDeath.StopAll()
  ADV.Brann.FeignDeath.Toggle(hero)
  SIM.assert(ADV.Brann.FeignDeath.Active == true, "FeignDeath.Toggle activates Feign Death")
  SIM.assert(hero.invulnerable == true, "FeignDeath makes Brann invulnerable")
  ADV.Brann.FeignDeath.Wake(hero, false)
  SIM.assert(ADV.Brann.FeignDeath.Active == false, "FeignDeath.Wake ends Feign Death")
  SIM.assert(hero.invulnerable == false, "FeignDeath.Wake restores vulnerability")

  -- 3) One-way allied vision: allies share vision TO Brann when unsworn, NOT Brann -> allies
  ADV.AdventurerState.SwornTeam = nil
  ADV.Slot.Diplomacy.Refresh()
  SIM.assert(GetPlayerAlliance(Player(0), owner, ALLIANCE_SHARED_VISION) == true, "Allies share vision to unsworn Brann")
  SIM.assert(GetPlayerAlliance(owner, Player(0), ALLIANCE_SHARED_VISION) == false, "Unsworn Brann does not leak vision back to allies")

  -- 4) Dig Here [R] digs Mimiron's Key even with no regular dig site active
  ADV.EndGame.ObelisksAndKey.ResetForTest()
  ADV.EndGame.ObelisksAndKey.DrawObelisksAndKey()
  ADV.EndGame.ObelisksAndKey.ObelisksRead = 3
  SetUnitPosition(hero, ADV.EndGame.ObelisksAndKey.KeyX, ADV.EndGame.ObelisksAndKey.KeyY)
  ADV.Digs.Survey.TryDigHere(hero)
  SIM.step(8.5)
  SIM.assert(ADV.EndGame.ObelisksAndKey.HasKey == true, "Dig Here [R] finds Mimiron's Key when ObelisksRead == 3")

  -- 5) Waystations + Yak setup and clean teardown (12 guides + Yak = 13 NPC units)
  ADV.World.Waystations.ClearAll()
  local function countLiveUnits()
    local n = 0
    for _, u in pairs(SIM.units) do if not u.removed then n = n + 1 end end
    return n
  end
  local beforeWs = countLiveUnits()
  ADV.World.Waystations.Setup()
  SIM.assert(countLiveUnits() - beforeWs == 13, "12 decorative Waystations + Yak Nomad Guide spawned (13 NPCs)")
  ADV.World.Waystations.ClearAll()
  SIM.assert(countLiveUnits() == beforeWs, "Waystations.ClearAll removes all 13 guides cleanly")

  -- 6) Storytelling Insurgencies: zero blind random spawns when Brann is inactive
  ADV.Insurgency.InsurgencyDirector.Stop()
  ADV.AdventurerState.Active = false
  ADV.Insurgency.InsurgencyDirector.Setup()
  SIM.step(12)
  SIM.assert(ADV.Insurgency.InsurgencyDirector.Running:getCount() == 0, "No blind random insurgencies when Brann is inactive")
  ADV.AdventurerState.Active = true
end

-- Runner
local order = { "smoke", "repairs", "oath", "sound_map", "panel", "digs", "contracts", "bosses", "kit_equip", "titan", "patch_0895" }
for _, name in ipairs(order) do
  local fn = SIM.suites[name]
  if fn and (requestedSuite == "all" or requestedSuite == name) then
    local ok, err = xpcall(fn, debug.traceback)
    if ok then
      SIM.pass = SIM.pass + 1
      print("[PASS] brann_sim:" .. name)
    else
      SIM.fail = SIM.fail + 1
      print("[FAIL] brann_sim:" .. name .. "\n" .. tostring(err))
    end
  end
end

print(string.format("brann_sim summary: %d passed, %d failed", SIM.pass, SIM.fail))
if SIM.fail > 0 then
  if os and os.exit then os.exit(1) end
  error("brann_sim failed")
end

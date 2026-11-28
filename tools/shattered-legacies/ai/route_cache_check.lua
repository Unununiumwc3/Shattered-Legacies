-- Includes the portal publication regression before exercising live route-cache reuse.
dofile('tools/shattered-legacies/ai/portal_sweep_check.lua')
local function method(class, name)
  for _, m in ipairs(class.__metadata__.methods) do if m[1] == name then return m[3] end end
  error(name)
end
local ai=WarcraftLegacies.Source.Ai
local routes=ai.AiRoutes
ai.AiFerries.EntryAllowed=function() return true end
IsUnitHidden=function() return false end
IsPlayerAlly=function(a,b) return a==b end
ai.SimpleBot.SafeCp=function() return nil end
IsPlayerEnemy=function(a,b) return a~=b end
local tree=method(routes,'TreeFor')
local before=routes.Trees
ai.SimpleBot.getClock=function() return ai.SimpleBot.Clock end
ai.SimpleBot.Clock=1
tree(1,1)
assert(routes.Trees==before+1)
ai.SimpleBot.Clock=2
tree(1,1)
assert(routes.Trees==before+1, 'unchanged route recomputed on next tick')
local gate=routes.PortalGate(0)
gate.life=0
tree(1,1)
assert(routes.Trees==before+2, 'dead gate did not invalidate access')
method(routes,'ClearTrees')()
tree(1,1)
assert(routes.Trees==before+3, 'graph invalidation failed')
print('Route cache reuses across ticks and invalidates access/topology changes')
local cp={Unit={}}
ai.SimpleBot.SafeCp=function() return cp end
ai.SimpleBot.IsEnemyCp=function() return true end
ai.SimpleBot.Clock=3
tree(1,1)
assert(routes.Trees==before+4, 'changed enemy node costs retained a stale tree')
ai.SimpleBot.IsEnemyCp=function() return false end
ai.SimpleBot.Clock=4
tree(1,1)
assert(routes.Trees==before+5, 'ownership cost change was not invalidated')
print('Enemy control-point cost changes invalidate cached trees')

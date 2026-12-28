using MacroTools.ControlPoints;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt
{
  // 0.89.0: Legion Impostor on P15 (index 14).
  // Passive to good players; moved by script (T9 safe variant, no shared control).
  // Sabotages good CP towers for 60 s; unmasked by real Brann within 800 -> hostile for 30 s, lasts 4 turns.
  internal static class LegionImpostor
  {
    internal static unit Unit;
    internal static bool Unmasked;
    private static int _expiresTurn;
    private static float _nextSabotageAt;
    private static AiRepeat _tickTask;

    internal static void OnKill(unit hero, player legionPlayer)
    {
      if (Unit != null && AdventurerUtil.IsAlive(Unit))
      {
        return;
      }

      var x = GetUnitX(hero);
      var y = GetUnitY(hero);
      var turn = GameTimeManager.Turn;
      AdventurerUtil.After(10f, "brann impostor spawn", () => SpawnAt(x, y, turn + 4, legionPlayer));
    }

    private static void SpawnAt(float x, float y, int expiresTurn, player legionPlayer)
    {
      AdventurerConfig.EnsureIds();
      var p15 = Player(AdventurerConfig.ImpostorSlot);
      for (var i = 0; i < 24; i++)
      {
        if (i == AdventurerConfig.ImpostorSlot) continue;
        var passive = Diplomacy.MayHire(Player(i));
        SetPlayerAlliance(p15, Player(i), ALLIANCE_PASSIVE, passive);
        SetPlayerAlliance(Player(i), p15, ALLIANCE_PASSIVE, passive);
      }

      Unit = CreateUnit(p15, AdventurerConfig.ImpostorUnitId, x, y, 270f);
      BlzSetHeroProperName(Unit, "Brann Bronzebeard");
      Unmasked = false;
      _expiresTurn = expiresTurn;
      _nextSabotageAt = AdventurerState.Clock + 10f;

      Tell.Note(legionPlayer, "A dreadlord impostor walks in Brann's coat for 4 turns.");
      Tell.NoteBrann("Rumours speak of a second dwarf matching your description on the road...");

      _tickTask?.Stop();
      _tickTask = AiApi.Every("brann impostor", 2f, Tick);
    }

    internal static void Stop()
    {
      _tickTask?.Stop();
      _tickTask = null;
      if (Unit != null && GetUnitTypeId(Unit) != 0)
      {
        RemoveUnit(Unit);
      }

      Unit = null;
      Unmasked = false;
    }

    private static void Tick()
    {
      if (Unit == null || !AdventurerUtil.IsAlive(Unit) || GameTimeManager.Turn >= _expiresTurn)
      {
        Stop();
        return;
      }

      var ix = GetUnitX(Unit);
      var iy = GetUnitY(Unit);
      var hero = AdventurerState.Hero;

      // Unmask if real Brann comes within 800
      if (!Unmasked && AdventurerUtil.IsAlive(hero) && AdventurerUtil.DistSq(ix, iy, GetUnitX(hero), GetUnitY(hero)) <= 800f * 800f)
      {
        Unmasked = true;
        var p15 = Player(AdventurerConfig.ImpostorSlot);
        for (var i = 0; i < 24; i++)
        {
          if (i == AdventurerConfig.ImpostorSlot) continue;
          SetPlayerAlliance(p15, Player(i), ALLIANCE_PASSIVE, false);
          SetPlayerAlliance(Player(i), p15, ALLIANCE_PASSIVE, false);
        }

        BlzSetHeroProperName(Unit, "Legion Dreadlord Impostor");
        UnitApplyTimedLife(Unit, AdventurerConfig.TimedLifeBuffId, 30f);
        for (var i = 0; i < 24; i++)
        {
          if (Diplomacy.MayHire(Player(i)))
          {
            Tell.Alarm(Player(i), "impostor_unmask", "The impostor in Brann's coat has been unmasked as a dreadlord!", true, ix, iy);
          }
        }

        return;
      }

      // March toward nearest good CP and sabotage its defender tower for 60 s (90 s cd)
      if (!Unmasked && AdventurerState.Clock >= _nextSabotageAt)
      {
        var all = ControlPointManager.Instance.GetAllControlPoints();
        for (var i = 0; i < all.Count; i++)
        {
          var cp = all[i];
          if (cp?.Defender != null && Diplomacy.MayHire(cp.Owner))
          {
            if (AdventurerUtil.DistSq(ix, iy, GetUnitX(cp.Unit), GetUnitY(cp.Unit)) <= 600f * 600f)
            {
              _nextSabotageAt = AdventurerState.Clock + 90f;
              var def = cp.Defender;
              BlzSetUnitWeaponBooleanField(def, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, false);
              AdventurerUtil.After(60f, "brann impostor unsabotage", () =>
              {
                if (AdventurerUtil.IsAlive(def))
                {
                  BlzSetUnitWeaponBooleanField(def, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, true);
                }
              });
              break;
            }

            IssuePointOrder(Unit, "move", GetUnitX(cp.Unit), GetUnitY(cp.Unit));
            break;
          }
        }
      }
    }
  }
}

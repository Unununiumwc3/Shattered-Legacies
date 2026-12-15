using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.KezanEnterprise
{
  // 0.60, the Refugee Slave Camps (maintainer's design; replace the Goblin Empire quest's coast). Lore: when a kingdom
  // falls, its survivors flee to the goblin ports -- and sign Kezan contracts to get off the docks. The Enterprise
  // sells them as soldiers to whoever rules the port, and takes its cut of every contract.
  // - One camp per goblin town (Booty Bay, Ratchet, Gadgetzan, Venture Bay, Fuselight, Everlook), placed next to the
  //   town's CP when the Enterprise arrives (for now prebuilt -- later built one by one, TODO.md). Invulnerable; it
  //   belongs to whoever holds the town's CP (that ruler trades with Kezan; a neutral town: nobody), so taking the CP
  //   takes the camp. The Enterprise holding the CP uses the refugees itself.
  // - Each camp sells the refugees of its region: one unit per WL faction, only once that faction has fallen
  //   (defeated, or its fallback -- TimelineSystem.FactionFell); until then greyed out ("No refugees from X yet").
  // - Stock: 3 per unit, one back every 2 min (the owner's max-allowed = alive + stock; 0.62: a unit trained with no
  //   stock left is refunded and removed), and 4x the regular training time (data, kezan_objects.py).
  // - Unruled camps belong to Neutral Extra (0.62); a camp that is gone is placed again.
  // - Every sale to another player pays the Enterprise the unit's price (half the regular unit's, 0.61); a sale at
  //   every camp completes "Master of the Slave Trade" (QuestMasterOfTheSlaveTrade).
  // - 0.61: an entry stands for a slot with a pick ("Sentinels|The Exodar", "Frostwolf|Warsong", "Dalaran|Gilneas"):
  //   its refugees come when whichever faction plays the slot falls.
  // Every faction gets an object limit for the refugees: WL refunds any trained unit whose limit is 0 in the buyer's
  // faction (GameLogic/RefundZeroLimitUnits -- why the 0.39.8 creep market trained nothing).
  // Data: KezanEnterpriseSlaveCampsData (generated, tools/shattered-legacies/content/kezan_objects.py).
  internal static class KezanEnterpriseSlaveCamps
  {
    internal static player Kezan;
    internal static List<unit> Camps = new();
    internal static List<float> CampX = new();   // where each camp stands (to put it back)
    internal static List<float> CampY = new();
    internal static List<int> Stock = new();
    internal static List<bool> CampSold = new();  // per camp: a refugee was sold there (the quest)
    internal static List<string> Fallen = new();
    internal static List<ObjectiveAt> CampObjectives = new(); // QuestMasterOfTheSlaveTrade, one per camp (0.63)
    internal static bool GallywixTitled;          // its reward: new Gallywix units get the title too

    // map setup: limits for every faction, and fallen factions are recorded from the start (the Enterprise arrives late)
    internal static void Setup()
    {
      var units = KezanEnterpriseSlaveCampsData.Units;
      for (var i = 0; i < units.Length; i++)
      {
        Stock.Add(KezanEnterpriseConfig.CampStock);
      }

      for (var k = 0; k < KezanEnterpriseSlaveCampsData.Camps.Length; k++)
      {
        CampSold.Add(false);
      }

      foreach (var f in FactionManager.GetAllFactions())
      {
        Register(f);
      }

      FactionManager.FactionRegistered += Register;
      TimelineSystem.FactionFell.Add(Fall);
    }

    private static void Register(Faction f)
    {
      var units = KezanEnterpriseSlaveCampsData.Units;
      for (var i = 0; i < units.Length; i++)
      {
        f.ModObjectLimit(units[i], KezanEnterpriseConfig.RefugeeLimit);
      }

      f.ScoreStatusChanged += x =>
      {
        if (x.ScoreStatus == ScoreStatus.Defeated)
        {
          AiApi.Safe("slave camps fell", () => Fall(x.Name));
        }
      };
    }

    // the refugees of that faction become available -- to everyone (whoever rules a camp can buy them)
    private static void Fall(string name)
    {
      if (Fallen.Contains(name))
      {
        return;
      }

      Fallen.Add(name);
      var names = KezanEnterpriseSlaveCampsData.Factions;
      for (var i = 0; i < names.Length; i++)
      {
        if (!SlotHas(names[i], name))
        {
          continue;
        }

        for (var j = 0; j < 24; j++)
        {
          SetPlayerTechResearched(Player(j), KezanEnterpriseSlaveCampsData.Conditions[i], 1);
        }

        if (Kezan != null)
        {
          DisplayTimedTextToPlayer(Kezan, 0, 0, 12, "|cffffcc00Refugees from " + name + "|r arrive at the camp of "
            + KezanEnterpriseSlaveCampsData.CampTowns[KezanEnterpriseSlaveCampsData.UnitCamp[i]] + ".");
        }
      }
    }

    // 0.61: an entry stands for a slot -- "Sentinels|The Exodar": whichever of them plays it and falls
    private static bool SlotHas(string slot, string name)
    {
      var parts = slot.Split('|');
      for (var i = 0; i < parts.Length; i++)
      {
        if (parts[i] == name)
        {
          return true;
        }
      }

      return false;
    }

    // the Enterprise arrives: the camps rise at the goblin towns (the maintainer's spots, or next to the CP)
    internal static void Start(player p)
    {
      if (Kezan != null)
      {
        return;
      }

      Kezan = p;
      var types = KezanEnterpriseSlaveCampsData.Camps;
      var xy = KezanEnterpriseSlaveCampsData.CampXY;
      for (var k = 0; k < types.Length; k++)
      {
        unit camp = null;
        var x = xy[k * 2];
        var y = xy[k * 2 + 1];
        if (KezanEnterpriseSlaveCampsData.CampExact[k]
            || AiApi.FindBuildSpot(xy[k * 2], xy[k * 2 + 1], new List<float>(), new List<float>(), out x, out y))
        {
          camp = CreateUnit(Nobody(), types[k], x, y, 270f);
          SetUnitInvulnerable(camp, true);
        }
        else
        {
          AiApi.Log("slave camps: no room next to " + KezanEnterpriseSlaveCampsData.CampTowns[k]);
          x = 0f;
          y = 0f;
        }

        Camps.Add(camp);
        CampX.Add(x);
        CampY.Add(y);
      }

      // Single shared trigger for all 24 players (replaces 24 separate triggers).
      var trained = CreateTrigger();
      for (var j = 0; j < 24; j++)
      {
        TriggerRegisterPlayerUnitEvent(trained, Player(j), EVENT_PLAYER_UNIT_TRAIN_FINISH, null);
      }

      TriggerAddAction(trained, () => AiApi.Safe("slave camps sale", OnTrained));

      AiApi.Every("slave camps owners", 5f, SyncOwners);
      AiApi.Every("slave camps stock", KezanEnterpriseConfig.CampRestockEvery, Restock);
      SyncOwners();
    }

    // 0.62: an unruled camp belongs to Neutral Extra, not Neutral Passive -- WL cleans up / rescues Neutral Passive
    // units in its regions (the Venture Bay camp vanished early in the 0.61 playtest)
    private static player Nobody() => Player(26); // Neutral Extra (as AiLegion uses it)

    private static int _syncTicks;

    // each camp belongs to the ruler of its town's CP (neutral -> nobody); a camp that is gone comes back
    private static void SyncOwners()
    {
      _syncTicks++;
      var periodicRefresh = (_syncTicks % 6) == 1; // full tech-limit sync every 30s; owner flips sync immediately
      for (var k = 0; k < Camps.Count; k++)
      {
        var camp = Camps[k];
        var replaced = false;
        if (camp == null || GetUnitTypeId(camp) == 0 || GetUnitState(camp, UNIT_STATE_LIFE) <= 0.405f)
        {
          if (camp == null && CampX[k] == 0f && CampY[k] == 0f)
          {
            continue; // never placed (no room)
          }

          camp = CreateUnit(Nobody(), KezanEnterpriseSlaveCampsData.Camps[k], CampX[k], CampY[k], 270f);
          Camps[k] = camp;
          replaced = true;
          AiApi.Log("slave camps: the camp of " + KezanEnterpriseSlaveCampsData.CampTowns[k] + " was gone -- placed again");
        }

        if (!BlzIsUnitInvulnerable(camp))
        {
          SetUnitInvulnerable(camp, true); // whatever touched it (a rescue makes units vulnerable)
        }

        var cp = AiApi.SafeCp(KezanEnterpriseSlaveCampsData.CampCps[k]);
        var ruler = cp != null && cp.Unit != null ? GetOwningPlayer(cp.Unit) : Nobody();
        if (GetPlayerId(ruler) >= 24)
        {
          ruler = Nobody(); // a neutral town: nobody trades
        }

        var old = GetOwningPlayer(camp);
        if (old != ruler)
        {
          SetUnitOwner(camp, ruler, true);
          if (GetPlayerId(ruler) < 24 && Kezan != null && ruler != Kezan)
          {
            DisplayTimedTextToPlayer(ruler, 0, 0, 12, "|cffffcc00Refugee Slave Camp of "
              + KezanEnterpriseSlaveCampsData.CampTowns[k] + "|r: you rule the town -- you may buy its refugees "
              + "(the Bilgewater Cartel takes its cut).");
          }

          UpdateCamp(k, old);
          UpdateCamp(k, ruler);
        }
        else if (replaced || periodicRefresh)
        {
          UpdateCamp(k, old);
        }
      }
    }

    // the max-allowed of this camp's refugees for that player: alive + stock (owner), alive (anyone else)
    private static void UpdateCamp(int k, player who)
    {
      if (GetPlayerId(who) >= 24)
      {
        return;
      }

      var owner = Camps[k] != null ? GetOwningPlayer(Camps[k]) : null;
      var units = KezanEnterpriseSlaveCampsData.Units;
      for (var i = 0; i < units.Length; i++)
      {
        if (KezanEnterpriseSlaveCampsData.UnitCamp[i] == k)
        {
          var alive = GetPlayerUnitTypeCount(who, units[i]);
          SetPlayerTechMaxAllowed(who, units[i], who == owner ? alive + Stock[i] : alive);
        }
      }
    }

    private static void Restock()
    {
      for (var i = 0; i < Stock.Count; i++)
      {
        if (Stock[i] < KezanEnterpriseConfig.CampStock)
        {
          var more = Stock[i] + 1;
          Stock[i] = more;
        }
      }

      for (var k = 0; k < Camps.Count; k++)
      {
        if (Camps[k] != null)
        {
          UpdateCamp(k, GetOwningPlayer(Camps[k]));
        }
      }
    }

    private static void OnTrained()
    {
      var u = GetTrainedUnit();
      var t = GetUnitTypeId(u);
      if (t == KezanEnterpriseObjects.Gallywix && GallywixTitled)
      {
        BlzSetUnitName(u, KezanEnterpriseConfig.GallywixTitle); // the title stays with a new Gallywix
        return;
      }

      var units = KezanEnterpriseSlaveCampsData.Units;
      var i = 0;
      while (i < units.Length && units[i] != t)
      {
        i++;
      }

      if (i >= units.Length)
      {
        return;
      }

      var buyer = GetOwningPlayer(u);
      if (Stock[i] <= 0)
      {
        // 0.62: out of stock -> refunded (the max-allowed limit alone let the camps be spammed, 0.61 playtest)
        SetPlayerState(buyer, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(buyer, PLAYER_STATE_RESOURCE_GOLD)
                                                          + GetUnitGoldCost(t));
        MacroTools.Extensions.UnitExtensions.SafeDisposeDeferred(u);
        DisplayTimedTextToPlayer(buyer, 0, 0, 8, "|cffff6600No refugees left|r at this camp -- one more comes every "
                                                 + I2S(R2I(KezanEnterpriseConfig.CampRestockEvery)) + " seconds (refunded).");
        UpdateCamp(KezanEnterpriseSlaveCampsData.UnitCamp[i], buyer);
        return;
      }

      var left = Stock[i] - 1;
      Stock[i] = left;
      UpdateCamp(KezanEnterpriseSlaveCampsData.UnitCamp[i], buyer);
      if (Kezan != null && buyer != Kezan)
      {
        var price = GetUnitGoldCost(t);
        SetPlayerState(Kezan, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(Kezan, PLAYER_STATE_RESOURCE_GOLD) + price);
        KezanEnterpriseTrade.Earned += price; // the scoreboard's "Kezan trade"
        DisplayTimedTextToPlayer(Kezan, 0, 0, 8, "|cffffcc00Contract sold:|r " + GetUnitName(u) + " to "
          + GetPlayerName(buyer) + " (+" + I2S(price) + " gold).");
      }

      var camp = KezanEnterpriseSlaveCampsData.UnitCamp[i];
      if (!CampSold[camp])
      {
        CampSold[camp] = true; // 0.61 (maintainer): one sale per camp counts, not every kind
        if (camp < CampObjectives.Count)
        {
          CampObjectives[camp].Complete();
        }
      }
    }
  }
}

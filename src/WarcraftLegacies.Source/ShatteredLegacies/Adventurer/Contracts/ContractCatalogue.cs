using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Stop 2 contract catalogue (BRANN_PLAN.md step 3, 4, 5.1-5.5, PLAN_0.89 6.1):
  // OP-1, OP-2, OP-3, OP-6, DW-1, DW-4, DW-5, DW-6, TH-1, TH-2, EV-4, IN-3, IN-7.
  internal static class ContractCatalogue
  {
    internal static List<ContractDef> All = new();
    private static Dictionary<string, ContractDef> _byCode = new();
    internal static int[] IronforgeMacroUpgrades = new int[4]; // 0=DeepVeins, 1=RunedMasonry, 2=TitanAlloys, 3=LeagueCouriers
    internal static int IronforgeCommissionsDone;
    internal static int LastEv4Window = -2;

    internal static void EnsureLoaded()
    {
      if (All.Count > 0)
      {
        return;
      }

      Add("OP-1", "Dig for Knowledge", "Complete a dig site for 8 Knowledge.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op1.w", "c.op1.d", 40, "Loch Modan", 14656f, -7424f, 0, 1);
      Add("OP-2", "The Missing Patrol", "Rescue 8 captives from a guarded camp.",
        ContractKind.OpenWork, ContractSize.Medium, "[Unseen]", "c.op2.w", "c.op2.d", 200, "", 13696f, -16832f, RegionsTable.SouthAlliance, 1);
      Add("OP-3", "Cartographer's Fee", "Plant 4 survey poles for 3 turns of vision.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op3.w", "c.op3.d", 100, "", 15936f, 768f, RegionsTable.NorthAlliance, 4);
      Add("OP-6", "The Relief Drop", "Bring supplies and light a Beacon for a distressed ally.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op6.w", "c.op6.d", 100, "", 11232f, -4736f, 0, 1);

      Add("DW-1", "The Foundation Dig", "Dig in Swamp of Sorrows or Zul'Gurub (5 Knowledge, +5g/turn).",
        ContractKind.Dwarven, ContractSize.Small, "", "c.dw1.w", "c.dw1.d", 75, "Swamp of Sorrows", 16576f, -14720f, RegionsTable.SouthAlliance, 1);
      Add("DW-4", "Staff of Prehistoria", "Open Uldaman's vault and defeat Ironaya (10 Knowledge, 2 War Golems).",
        ContractKind.Dwarven, ContractSize.Medium, "[Beam, Construct]", "c.dw4.w", "c.dw4.d", 180, "", 18044f, -11204f, RegionsTable.SouthAlliance, 1);
      Add("DW-5", "Thermaplugg's Reckoning", "End the leper revolt and defeat Thermaplugg (10 Knowledge, 1 Steam Tank).",
        ContractKind.Dwarven, ContractSize.Medium, "[Construct, Poison]", "c.dw5.w", "c.dw5.d", 180, "", 7996f, -5572f, RegionsTable.SouthAlliance, 1);
      Add("DW-6", "Ore Survey", "Dig in Khaz Modan (+0.5 CP level/turn for 5 turns).",
        ContractKind.Dwarven, ContractSize.Small, "", "c.dw6.w", "c.dw6.d", 60, "Loch Modan", 14656f, -7424f, RegionsTable.SouthAlliance, 1);

      Add("TH-1", "Reclaim the Banner", "Complete 2 of 3 marks near a lost CP and reclaim it.",
        ContractKind.Regional, ContractSize.Medium, "[Chase]", "c.th1.w", "c.th1.d", 200, "", 0f, 0f, 0, 2);
      Add("TH-2", "Cut the Supply Line", "Destroy 3 of 6 enemy supply wagons on the road.",
        ContractKind.Regional, ContractSize.Medium, "[Chase]", "c.th2.w", "c.th2.d", 160, "", 0f, 0f, 0, 3);

      Add("EV-4", "The King's Coin", "Escort 4 of 5 Imperial Tax mules safely to Dalaran (lends Cloak).",
        ContractKind.Event, ContractSize.Medium, "[Chase]", "c.ev4.w", "c.ev4.d", 160, "", 10016f, -10112f, RegionsTable.SouthAlliance, 4);

      Add("IN-3", "Thing from Raven Hill", "Stop the Raven Hill uprising and defeat Stitches.",
        ContractKind.Insurgency, ContractSize.Medium, "[Poison]", "c.in3.w", "c.in3.d", 160, "", 10304f, -16512f, RegionsTable.SouthAlliance, 1);
      Add("IN-7", "The Leper Revolt", "Shut Gnomeregan's gas valves and stop Thermaplugg.",
        ContractKind.Insurgency, ContractSize.Medium, "[Construct, Poison]", "c.in7.w", "c.in7.d", 160, "", 7996f, -5572f, RegionsTable.SouthAlliance, 1);
    }

    private static void Add(string code, string title, string summary, int kind, int size, string tags,
      string wLine, string dLine, int av, string site, float ax, float ay, int reg, int req)
    {
      var def = new ContractDef
      {
        Code = code,
        Title = title,
        Summary = summary,
        Kind = kind,
        Size = size,
        Tags = tags,
        WitnessLine = wLine,
        DoneLine = dLine,
        AvValue = av,
        TargetSite = site,
        AnchorX = ax,
        AnchorY = ay,
        FixedRegion = reg,
        RequiredSteps = req
      };
      All.Add(def);
      _byCode[code] = def;
    }

    internal static ContractDef Get(string code)
    {
      EnsureLoaded();
      return !string.IsNullOrEmpty(code) && _byCode.TryGetValue(code, out var d) ? d : null;
    }

    // Returns up to 4 contracts currently eligible for this client (B 4.2, 4.5, 5.1-5.5).
    internal static List<ContractDef> EligibleFor(player client, bool ignoreTurnGate)
    {
      EnsureLoaded();
      var list = new List<ContractDef>();
      if (client == null || !Diplomacy.MayHire(client))
      {
        return list;
      }

      var pid = GetPlayerId(client);
      var turn = GameTimeManager.Turn;
      var fac = client.GetPlayerData().Faction;
      if (fac == null)
      {
        return list;
      }

      var isIronforge = Diplomacy.IsIronforgeAlive(client);
      var distress = Distress.GetScore(pid);
      var leadTeam = Distress.LeadingTeam();
      var isLeading = leadTeam != null && client.GetPlayerData().Team == leadTeam;

      for (var i = 0; i < All.Count && list.Count < 4; i++)
      {
        var def = All[i];
        if (!ignoreTurnGate && turn < 6 && def.Size == ContractSize.Large)
        {
          continue; // Slow start (B 4.2)
        }

        if (Locks.IsTypeLocked(def.Code, turn))
        {
          continue;
        }

        if (def.Kind == ContractKind.Dwarven)
        {
          if (!isIronforge)
          {
            continue;
          }

          if (def.Code == "DW-4" && ContractEngine.WasCompleted("DW-4"))
          {
            continue;
          }

          if (def.Code == "DW-5" && ContractEngine.WasCompleted("DW-5"))
          {
            continue;
          }

          if (def.Code == "DW-1" && ContractEngine.WasCompleted("DW-1"))
          {
            continue;
          }

          list.Add(def);
          continue;
        }

        if (def.Kind == ContractKind.Regional)
        {
          if (isLeading || distress < Distress.OfferThreshold)
          {
            continue;
          }

          var reg = Distress.BestDistressRegion(pid, out var agg, out var cpId);
          if (reg <= 0 || agg < 0)
          {
            continue;
          }

          if (def.Code == "TH-1" && cpId == 0)
          {
            continue;
          }

          list.Add(def);
          continue;
        }

        if (def.Kind == ContractKind.Event)
        {
          if (def.Code == "EV-4")
          {
            var isSouth = fac.Name == "Stormwind" || fac.Name == "Lordaeron" || fac.Name == "Dalaran";
            var win = turn / 10;
            if (isSouth && GreatAllianceTaxation.IsActiveAndStanding && win - LastEv4Window >= 2)
            {
              list.Add(def);
            }
          }

          continue;
        }

        if (def.Kind == ContractKind.Insurgency)
        {
          if (def.Code == "IN-3" && InsurgencyDirector.IsActive("IN-3"))
          {
            list.Add(def);
          }
          else if (def.Code == "IN-7" && InsurgencyDirector.IsActive("IN-7"))
          {
            list.Add(def);
          }

          continue;
        }

        // Open Work
        if (def.Code == "OP-6" && FindDistressedAlly(client) < 0)
        {
          continue;
        }

        list.Add(def);
      }

      return list;
    }

    internal static int FindDistressedAlly(player client)
    {
      var myTeam = client.GetPlayerData().Team;
      var myPid = GetPlayerId(client);
      for (var i = 0; i < 24; i++)
      {
        if (i == myPid || i == AdventurerConfig.BrannSlot)
        {
          continue;
        }

        var other = Player(i);
        if (Diplomacy.MayHire(other) && other.GetPlayerData().Team == myTeam && Distress.GetScore(i) >= 25f)
        {
          return i;
        }
      }

      return -1;
    }

    internal static void ApplyClientReward(ContractInstance c)
    {
      var client = Player(c.ClientSlot);
      var pd = client.GetPlayerData();
      var code = c.Def.Code;

      if (code == "OP-1")
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER) + 8);
      }
      else if (code == "OP-2")
      {
        SpawnClientUnits(client, FourCC("hfoo"), c.TargetX, c.TargetY, 8);
        World.JournalStop2.UnlockSpringspindle();
      }
      else if (code == "OP-3")
      {
        // 4 poles give 700 vision for 3 turns (180 s)
        for (var i = 0; i < 4; i++)
        {
          var fm = CreateFogModifierRadius(client, FOG_OF_WAR_VISIBLE, c.MarkX[i], c.MarkY[i], 700f, true, false);
          FogModifierStart(fm);
          var keep = fm;
          AdventurerUtil.After(180f, "brann op3 vision end", () =>
          {
            FogModifierStop(keep);
            DestroyFogModifier(keep);
          });
        }
      }
      else if (code == "OP-6")
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER) + 4);
        var ally = c.AllyTargetSlot >= 0 ? Player(c.AllyTargetSlot) : client;
        SetPlayerState(ally, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(ally, PLAYER_STATE_RESOURCE_GOLD) + 80);
      }
      else if (code == "DW-1")
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER) + 5);
        GrantStipend(client, 5, 10);
        IronforgeCommissionsDone++;
      }
      else if (code == "DW-4")
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER) + 10);
        SpawnClientUnits(client, UNIT_N02D_WAR_GOLEM_IRONFORGE, AdventurerConfig.IronforgeX, AdventurerConfig.IronforgeY, 2);
        IronforgeCommissionsDone++;
      }
      else if (code == "DW-5")
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER) + 10);
        SpawnClientUnits(client, UNIT_H01P_STEAM_TANK_IRONFORGE, AdventurerConfig.IronforgeX, AdventurerConfig.IronforgeY, 1);
        IronforgeCommissionsDone++;
      }
      else if (code == "DW-6")
      {
        BoostOwnControlPoints(client, 2.5f);
        IronforgeCommissionsDone++;
      }
      else if (code == "EV-4")
      {
        GreatAllianceTaxation.SuppressNextAmbush = true;
        LastEv4Window = GameTimeManager.Turn / 10;
      }
      else if (code == "TH-2" && c.AggressorSlot >= 0)
      {
        // For 3 turns (180 s), aggressor units near road move 10% slower (applied gently to active group)
        SlowAggressorRoad(Player(c.AggressorSlot), c.TargetX, c.TargetY);
      }
      else if (code == "IN-3" || code == "IN-7")
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD) + 60);
      }

      AidLedger.Record(client, c.Def.AvValue);
    }

    private static void SpawnClientUnits(player p, int unitType, float x, float y, int count)
    {
      for (var i = 0; i < count; i++)
      {
        var angle = i * 0.785f;
        CreateUnit(p, unitType, x + 110f * Cos(angle), y + 110f * Sin(angle), 270f);
      }
    }

    private static void GrantStipend(player p, int perTurn, int turns)
    {
      var left = turns;
      AiRepeat rep = null;
      rep = AiApi.Every("brann dw1 stipend", 60f, () =>
      {
        if (left <= 0 || !AiApi.IsActive(p))
        {
          rep?.Stop();
          return;
        }

        left--;
        SetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(p, PLAYER_STATE_RESOURCE_GOLD) + perTurn);
      });
    }

    private static void BoostOwnControlPoints(player p, float totalLevels)
    {
      var cps = p.GetPlayerData().ControlPoints;
      for (var i = 0; i < cps.Count; i++)
      {
        if (cps[i].UseControlLevels)
        {
          cps[i].ControlLevel += totalLevels;
        }
      }
    }

    private static void SlowAggressorRoad(player agg, float x, float y)
    {
      var slowed = new List<unit>();
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, 4000f, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (GetOwningPlayer(u) == agg && AdventurerUtil.IsAlive(u) && !IsUnitType(u, UNIT_TYPE_STRUCTURE))
        {
          var spd = GetUnitMoveSpeed(u);
          if (spd > 60f)
          {
            SetUnitMoveSpeed(u, spd * 0.9f);
            slowed.Add(u);
          }
        }
      }

      DestroyGroup(g);
      AdventurerUtil.After(180f, "brann th2 restore", () =>
      {
        for (var i = 0; i < slowed.Count; i++)
        {
          var s = slowed[i];
          if (AdventurerUtil.IsAlive(s))
          {
            SetUnitMoveSpeed(s, GetUnitDefaultMoveSpeed(s));
          }
        }
      });
    }
  }
}

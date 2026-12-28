using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Terrain;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Stop 2 contract catalogue:
  // OP-1, OP-2, OP-3, OP-6, DW-1, DW-4, DW-5, DW-6, TH-1, TH-2, EV-4, IN-3, IN-7.
  internal static class ContractCatalogue
  {
    internal static List<ContractDef> All = new();
    private static Dictionary<string, ContractDef> _byCode = new();
    internal static int[] IronforgeMacroUpgrades = new int[4]; // 0=DeepVeins, 1=RunedMasonry, 2=TitanAlloys, 3=LeagueCouriers
    internal static int IronforgeCommissionsDone;
    internal static int LastEv4Window = -2;
    internal static int MajorEventsDone; // G19: max 3 major event contracts per game (EV-4 and EV-8 excluded)
    internal static int LastEv8Turn = -15;

    internal static void EnsureLoaded()
    {
      if (All.Count > 0)
      {
        return;
      }

      Add("OP-1", "Dig for Knowledge", "Complete a dig site for 8 Knowledge.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op1.w", "c.op1.ok", 40, "Loch Modan", 14656f, -7424f, 0, 1);
      Add("OP-2", "The Missing Patrol", "Rescue 8 captives from a guarded camp.",
        ContractKind.OpenWork, ContractSize.Medium, "[Unseen]", "c.op2.w", "c.op2.ok", 200, "", 13696f, -16832f, RegionsTable.SouthAlliance, 1);
      Add("OP-3", "Cartographer's Fee", "Plant 4 survey poles for 3 turns of vision.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op3.w", "c.op3.ok", 100, "", 15936f, 768f, RegionsTable.NorthAlliance, 4);
      Add("OP-4", "Lame the Beast", "Slay the pack leader at a neutral creep camp.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op4.w", "c.op4.ok", 80, "", 13120f, -2112f, RegionsTable.SouthAlliance, 1);
      Add("OP-5", "Letter Across the Span", "Carry letters over the sealed Thandol Span.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op5.w", "c.op5.ok", 60, "", 15744f, -800f, RegionsTable.SouthAlliance, 1);
      Add("OP-6", "The Relief Drop", "Bring supplies and light a Beacon for a distressed ally.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op6.w", "c.op6.ok", 100, "", 11232f, -4736f, 0, 1);
      Add("OP-7", "Behind Enemy Lines", "Read an enemy war table (10 s) for 60 s capital vision and 10 Knowledge.",
        ContractKind.OpenWork, ContractSize.Medium, "[Unseen]", "c.op7.w", "c.op7.ok", 150, "", 12736f, 10432f, RegionsTable.NorthAlliance, 1);

      Add("DW-1", "The Foundation Dig", "Dig in Swamp of Sorrows or Zul'Gurub (5 Knowledge, +5g/turn).",
        ContractKind.Dwarven, ContractSize.Small, "", "c.dw1.w", "c.dw1.ok", 75, "Swamp of Sorrows", 16576f, -14720f, RegionsTable.SouthAlliance, 1);
      Add("DW-2", "Kalimdor Expedition", "Dig in Kalimdor (30 Knowledge, 250 gold).",
        ContractKind.Dwarven, ContractSize.Large, "", "c.dw2.w", "c.dw2.ok", 400, "Eldarath", -8256f, 4288f, RegionsTable.NorthKalimdor, 1);
      Add("DW-3", "Secrets of Uldum", "Enter Uldum and claim an ancient relic (5 Knowledge, 150 gold).",
        ContractKind.Dwarven, ContractSize.Large, "[Beam]", "c.dw3.w", "c.dw3.ok", 350, "Uldum", -14784f, -18496f, RegionsTable.SouthKalimdor, 1);
      Add("DW-4", "Staff of Prehistoria", "Open Uldaman's vault and defeat Ironaya (10 Knowledge, 2 War Golems).",
        ContractKind.Dwarven, ContractSize.Medium, "[Beam, Construct]", "c.dw4.w", "c.dw4.ok", 180, "", 18044f, -11204f, RegionsTable.SouthAlliance, 1);
      Add("DW-5", "Thermaplugg's Reckoning", "End the leper revolt and defeat Thermaplugg (10 Knowledge, 1 Steam Tank).",
        ContractKind.Dwarven, ContractSize.Medium, "[Construct, Poison]", "c.dw5.w", "c.dw5.ok", 180, "", 7996f, -5572f, RegionsTable.SouthAlliance, 1);
      Add("DW-6", "Ore Survey", "Dig in Khaz Modan (+0.5 CP level/turn for 5 turns).",
        ContractKind.Dwarven, ContractSize.Small, "", "c.dw6.w", "c.dw6.ok", 60, "Loch Modan", 14656f, -7424f, RegionsTable.SouthAlliance, 1);

      Add("TH-1", "Reclaim the Banner", "Complete 2 of 3 marks near a lost CP and reclaim it.",
        ContractKind.Regional, ContractSize.Medium, "[Chase]", "c.th1.w", "c.th1.ok", 200, "", 0f, 0f, 0, 2);
      Add("TH-2", "Cut the Supply Line", "Destroy 3 of 6 enemy supply wagons on the road.",
        ContractKind.Regional, ContractSize.Medium, "[Chase]", "c.th2.w", "c.th2.ok", 160, "", 0f, 0f, 0, 3);
      Add("TH-3", "Hold the Gate", "Light 3 ward stones around the capital (-25% structure damage).",
        ContractKind.Regional, ContractSize.Large, "[Swarm]", "c.th3.w", "c.th3.ok", 300, "", 0f, 0f, 0, 3);
      Add("TH-4", "Save the Archives", "Recover 2 hidden strongboxes in the Beacon's light (30 Knowledge, 200g).",
        ContractKind.Regional, ContractSize.Large, "[Dark, Unseen]", "c.th4.w", "c.th4.ok", 350, "", 0f, 0f, 0, 2);

      Add("EV-1", "The Cauldron Ledger", "Burn 3 cult ledgers in the Plaguelands (weakens Plague).",
        ContractKind.Event, ContractSize.Medium, "", "c.ev1.w", "c.ev1.ok", 180, "", 12352f, 9536f, RegionsTable.NorthAlliance, 1);
      Add("EV-2", "Khadgar's Last Seal", "Restore 3 rune stones in the Swamp (shuts 1 Demon Gate for 4 turns).",
        ContractKind.Event, ContractSize.Medium, "", "c.ev2.w", "c.ev2.ok", 180, "", 16576f, -14720f, RegionsTable.SouthAlliance, 1);
      Add("EV-3", "Hydraxian Waters", "Carry water to Sulfuron Spire runes (weakens Fireland wave).",
        ContractKind.Event, ContractSize.Medium, "", "c.ev3.w", "c.ev3.ok", 180, "", -11136f, 4736f, RegionsTable.NorthKalimdor, 1);
      Add("EV-4", "The King's Coin", "Escort 4 of 5 Imperial Tax mules safely to Dalaran (lends Cloak).",
        ContractKind.Event, ContractSize.Medium, "[Chase]", "c.ev4.w", "c.ev4.ok", 160, "", 10016f, -10112f, RegionsTable.SouthAlliance, 4);
      Add("EV-5", "Razorfen Quarantine", "Cull infected matriarchs at Razorfen Downs.",
        ContractKind.Event, ContractSize.Medium, "[Poison]", "c.ev5.w", "c.ev5.ok", 160, "", -12700f, -8200f, RegionsTable.SouthKalimdor, 1);
      Add("EV-6", "The Titans Must Stand", "Gather 3 titan cores in Uldum to fortify the Veil's guardians.",
        ContractKind.Event, ContractSize.Medium, "[Construct]", "c.ev6.w", "c.ev6.ok", 180, "", -14784f, -18496f, RegionsTable.SouthKalimdor, 1);
      Add("EV-7", "Heart of the Volcano", "Read 3 crater vents in Un'Goro (calms or intensifies eruption for 10 turns).",
        ContractKind.Event, ContractSize.Medium, "", "c.ev7.w", "c.ev7.ok", 160, "", -13690f, -13709f, RegionsTable.SouthKalimdor, 1);
      Add("EV-8", "Cave-In", "Place 3 charges at the east aqir tunnel mouth (shuts tunnel for 4 turns).",
        ContractKind.Event, ContractSize.Small, "", "c.ev8.w", "c.ev8.ok", 90, "", -14900f, -17478f, RegionsTable.SouthKalimdor, 1);

      Add("IN-3", "Thing from Raven Hill", "Stop the Raven Hill uprising and defeat Stitches.",
        ContractKind.Insurgency, ContractSize.Medium, "[Poison]", "c.in3.w", "c.in3.ok", 160, "", 10304f, -16512f, RegionsTable.SouthAlliance, 1);
      Add("IN-6", "Tides of Azshara", "Defeat Commander Sivara on the coast and claim the Tidestone.",
        ContractKind.Insurgency, ContractSize.Large, "[Swarm]", "c.in6.w", "c.in6.ok", 260, "", -4556f, 1400f, RegionsTable.TheIslands, 1);
      Add("IN-7", "The Leper Revolt", "Shut Gnomeregan's gas valves and stop Thermaplugg.",
        ContractKind.Insurgency, ContractSize.Medium, "[Construct, Poison]", "c.in7.w", "c.in7.ok", 160, "", 7996f, -5572f, RegionsTable.SouthAlliance, 1);

      // Undead Brann Scourge Orders (B 16.2)
      Add("SC-1", "Fill the Wells", "Poison 3 regional wells (enemies lose regen for 3 turns).",
        ContractKind.OpenWork, ContractSize.Medium, "", "c.sc1.w", "c.sc1.ok", 140, "", 12352f, 9536f, RegionsTable.NorthAlliance, 1);
      Add("SC-2", "A Familiar Face", "Silence a good Control Point defender tower for 90 s.",
        ContractKind.OpenWork, ContractSize.Medium, "", "c.sc2.w", "c.sc2.ok", 140, "", 15936f, 768f, RegionsTable.NorthAlliance, 1);
      Add("SC-3", "The Corpse Cart", "Gather fallen bones to raise 6 timed skeletons.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.sc3.w", "c.sc3.ok", 60, "", 12352f, 9536f, RegionsTable.NorthAlliance, 1);
      Add("SC-4", "The League's Archive", "Rob a good capital archive for 15 Knowledge.",
        ContractKind.OpenWork, ContractSize.Large, "", "c.sc4.w", "c.sc4.ok", 250, "", 11232f, -4736f, RegionsTable.SouthAlliance, 1);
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
          else if (def.Code == "EV-8")
          {
            var isKal = fac.Name == "Tauren Tribes" || fac.Name == "Druids" || fac.Name == "Darkspear Tribe" || fac.Name == "Zandalari Empire";
            if (isKal && turn >= 10 && turn - LastEv8Turn >= 15)
            {
              list.Add(def);
            }
          }
          else if (MajorEventsDone < 3 && !ContractEngine.WasCompleted(def.Code))
          {
            if (def.Code == "EV-1" && turn >= 3 && turn <= 10 && (fac.Name == "Lordaeron" || fac.Name == "Dalaran" || fac.Name == "Quel'thalas"))
              list.Add(def);
            else if (def.Code == "EV-2" && turn >= 3 && turn <= 10 && (fac.Name == "Stormwind" || fac.Name == "Ironforge" || fac.Name == "Kul'tiras"))
              list.Add(def);
            else if (def.Code == "EV-3" && turn >= 4 && turn <= 14 && (fac.Name == "Druids" || fac.Name == "Sentinels" || fac.Name == "Orcish Horde" || fac.Name == "Tauren Tribes"))
              list.Add(def);
            else if (def.Code == "EV-7" && turn >= 18 && turn <= 45)
              list.Add(def);
          }

          continue;
        }

        if (def.Kind == ContractKind.Insurgency)
        {
          if ((def.Code == "IN-3" && InsurgencyDirector.IsActive("IN-3"))
              || (def.Code == "IN-6" && InsurgencyDirector.IsActive("IN-6"))
              || (def.Code == "IN-7" && InsurgencyDirector.IsActive("IN-7")))
          {
            list.Add(def);
          }

          continue;
        }

        // Scourge orders only when Brann is undead
        if (def.Code.Length >= 3 && def.Code.Substring(0, 3) == "SC-")
        {
          if (AdventurerState.Standing == AdventurerState.StandingUndead)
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

        if (def.Code == "OP-5" && ThandolBridge.IsOpen)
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
      else if (code == "EV-2")
      {
        MajorEventsDone++;
        DemonGates.ShutOneGateForTurns(4);
      }
      else if (code == "EV-7")
      {
        MajorEventsDone++;
        UngoroCrater.SetContractMode(2, 10); // Calm Un'Goro for 10 turns
      }
      else if (code == "EV-8")
      {
        LastEv8Turn = GameTimeManager.Turn;
        AqirTunnel.CloseForTurns(4);
      }
      else if (code == "EV-1" || code == "EV-3" || code == "EV-5" || code == "EV-6")
      {
        MajorEventsDone++;
        SetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER) + 10);
      }
      else if (code == "DW-2")
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER) + 30);
        SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD) + 250);
        IronforgeCommissionsDone++;
      }
      else if (code == "DW-3")
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER) + 5);
        SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD) + 150);
        IronforgeCommissionsDone++;
      }
      else if (code == "OP-5" || code == "OP-7" || code == "SC-4")
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER) + 10);
      }
      else if (code == "TH-4")
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER, GetPlayerState(client, PLAYER_STATE_RESOURCE_LUMBER) + 30);
        SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD) + 200);
      }
      else if (code == "SC-3")
      {
        SpawnClientUnits(client, FourCC("uske"), c.TargetX, c.TargetY, 6);
      }
      else if (code == "IN-6")
      {
        SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD) + 120);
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

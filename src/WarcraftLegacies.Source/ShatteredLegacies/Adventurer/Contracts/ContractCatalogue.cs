using System.Collections.Generic;
using MacroTools.Artifacts;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Insurgency;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Events;
using WarcraftLegacies.Source.ShatteredLegacies.Terrain;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // The contracts there are, who may post which one now, and what a client gets. What Brann does in them:
  // OpenWorkContracts (OP, digs of DW), RegionalContracts (TH, SC), EventContracts (EV), bosses (DW-4, DW-5, IN).
  internal static class ContractCatalogue
  {
    internal static List<ContractDef> All = new();
    private static Dictionary<string, ContractDef> _byCode = new();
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
        ContractKind.OpenWork, ContractSize.Small, "", "c.op1.w", "c.op1.ok", 40, "Loch Modan", 14656f, -7424f, 0);
      Add("OP-2", "The Missing Patrol", "Free 8 prisoners from a guarded camp (8 Footmen for the client).",
        ContractKind.OpenWork, ContractSize.Medium, "[Unseen]", "c.op2.w", "c.op2.ok", 200, "", 13696f, -16832f, RegionsTable.SouthAlliance);
      Add("OP-3", "Cartographer's Fee", "Plant 4 survey poles for 3 turns of vision.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op3.w", "c.op3.ok", 100, "", 15936f, 768f, RegionsTable.NorthAlliance);
      Add("OP-4", "Lame the Beast", "Slay the leader of a creep camp: the rest fights 30% weaker for 2 turns.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op4.w", "c.op4.ok", 80, "", 13120f, -2112f, RegionsTable.SouthAlliance);
      Add("OP-5", "Letter Across the Span", "Carry letters over the sealed Thandol Span and back (6 Knowledge and a look at each other's capital).",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op5.w", "c.op5.ok", 60, "", 15744f, -800f, RegionsTable.SouthAlliance);
      Add("OP-6", "The Relief Drop", "Bring supplies and light a Beacon for a distressed ally.",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op6.w", "c.op6.ok", 100, "", 11232f, -4736f, 0);
      Add("OP-7", "Behind Enemy Lines", "Read an enemy war table and get away alive (60 s sight of his capital, 10 Knowledge).",
        ContractKind.OpenWork, ContractSize.Medium, "[Unseen]", "c.op7.w", "c.op7.ok", 150, "", 12736f, 10432f, RegionsTable.NorthAlliance);
      Add("OP-8a", "Intercepted Dispatch", "Find & shoot the Banded Courier Raven among 18 wild ravens in Kalimdor, then return the stolen scroll before rivals fence it (90 s rival hero vision + Spyglass).",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op8a.w", "c.op8a.ok", 120, "", -11840f, -2176f, RegionsTable.SouthKalimdor);
      Add("OP-8b", "The Harbor Scavenger", "Find & shoot the Ring-Footed Albatross among 18 coastal birds in Eastern Kingdoms and return the Harbor Seal (free ship + trade income + 2 free Sea Ferry passes).",
        ContractKind.OpenWork, ContractSize.Small, "", "c.op8b.w", "c.op8b.ok", 120, "", 8384f, -15168f, RegionsTable.SouthAlliance);
      Add("OP-9", "Undercity Drain Purge", "Enter the Undercity Sewer Grate west of Capital City and destroy 4 Plague Rat Nests + rats (Apothecary Antitoxin & Flask refill).",
        ContractKind.OpenWork, ContractSize.Medium, "[Poison]", "c.op9.w", "c.op9.ok", 180, "", 6336f, 8544f, RegionsTable.NorthAlliance);
      Add("OP-10", "Collapse the Shaft", "Pin Aqir Dune Burrowers with Steel Trap [E] and shatter them with Blunderbuss [Q] (+5 min delay to AQ's Northrend tunnel, -3 min AQ bonus if failed!).",
        ContractKind.OpenWork, ContractSize.Medium, "", "c.op10.w", "c.op10.ok", 180, "", -9920f, -14208f, RegionsTable.SouthKalimdor);

      Add("DW-1", "The Foundation Dig", "Dig in Swamp of Sorrows or Zul'Gurub (5 Knowledge, +5g/turn).",
        ContractKind.Dwarven, ContractSize.Small, "", "c.dw1.w", "c.dw1.ok", 75, "Swamp of Sorrows", 16576f, -14720f, RegionsTable.SouthAlliance);
      Add("DW-2", "Kalimdor Expedition", "Two digs in Kalimdor, one north, one south (30 Knowledge, 250 gold).",
        ContractKind.Dwarven, ContractSize.Large, "", "c.dw2.w", "c.dw2.ok", 400, "Eldarath", -8256f, 4288f, RegionsTable.NorthKalimdor);
      Add("DW-3", "Secrets of Uldum", "Dig in Uldum for a legendary artifact (5 Knowledge).",
        ContractKind.Dwarven, ContractSize.Large, "[Beam]", "c.dw3.w", "c.dw3.ok", 350, "Uldum", -14784f, -18496f, RegionsTable.SouthKalimdor);
      Add("DW-4", "Staff of Prehistoria", "Open Uldaman's vault and defeat Ironaya (10 Knowledge, 2 War Golems).",
        ContractKind.Dwarven, ContractSize.Medium, "[Beam, Construct]", "c.dw4.w", "c.dw4.ok", 180, "", 15936f, -9408f, RegionsTable.SouthAlliance);
      Add("DW-5", "Thermaplugg's Reckoning", "End the leper revolt and defeat Thermaplugg (10 Knowledge, 1 Steam Tank).",
        ContractKind.Dwarven, ContractSize.Medium, "[Construct, Poison]", "c.dw5.w", "c.dw5.ok", 180, "", 8700f, -6300f, RegionsTable.SouthAlliance);
      Add("DW-6", "Ore Survey", "Dig in Khaz Modan (+0.5 CP level/turn for 5 turns).",
        ContractKind.Dwarven, ContractSize.Small, "", "c.dw6.w", "c.dw6.ok", 60, "Loch Modan", 14656f, -7424f, RegionsTable.SouthAlliance);
      Add("DW-7", "Wings of Alterac", "Hold the Wildhammer aviary perch in Alterac Mountains (10 Knowledge, 2 Gryphon Riders, and Brann's Gryphon mount).",
        ContractKind.Dwarven, ContractSize.Medium, "", "c.dw7.w", "c.dw7.ok", 160, "", 11264f, 6208f, RegionsTable.NorthAlliance);

      Add("TH-1", "Reclaim the Banner", "Complete 2 of 3 marks near a lost CP and reclaim it.",
        ContractKind.Regional, ContractSize.Medium, "[Chase]", "c.th1.w", "c.th1.ok", 200, "", 0f, 0f, 0);
      Add("TH-2", "Cut the Supply Line", "Destroy 3 of 6 supply wagons (his army neither heals nor marches at full speed for 3 turns).",
        ContractKind.Regional, ContractSize.Medium, "[Chase]", "c.th2.w", "c.th2.ok", 160, "", 0f, 0f, 0);
      Add("TH-3", "Hold the Gate", "Keep 3 ward stones burning round the capital for 150 s (buildings take 25% less damage).",
        ContractKind.Regional, ContractSize.Large, "[Swarm]", "c.th3.w", "c.th3.ok", 300, "", 0f, 0f, 0);
      Add("TH-4", "Save the Archives", "Bring 2 of 3 hidden strongboxes out of the lost capital (30 Knowledge, 200 gold).",
        ContractKind.Regional, ContractSize.Large, "[Dark, Unseen]", "c.th4.w", "c.th4.ok", 350, "", 0f, 0f, 0);

      Add("EV-1", "The Cauldron Ledger", "Find 3 cult ledgers and burn their store before the Plague (one thing goes wrong for it).",
        ContractKind.Event, ContractSize.Medium, "", "c.ev1.w", "c.ev1.ok", 180, "", 12352f, 9536f, RegionsTable.NorthAlliance);
      Add("EV-2", "Khadgar's Last Seal", "Restore 3 rune stones before the Dark Portal opens (it opens later, or a Demon Gate stays shut).",
        ContractKind.Event, ContractSize.Medium, "", "c.ev2.w", "c.ev2.ok", 180, "", 16576f, -14720f, RegionsTable.SouthAlliance);
      Add("EV-3", "Hydraxian Waters", "Carry water from Eldarath to 3 runes of Sulfuron Spire (the Fireland Invasion comes weaker).",
        ContractKind.Event, ContractSize.Medium, "", "c.ev3.w", "c.ev3.ok", 180, "", -11136f, 4736f, RegionsTable.NorthKalimdor);
      Add("EV-4", "The King's Coin", "Escort 4 of 5 Imperial Tax mules safely to Dalaran (lends Cloak).",
        ContractKind.Event, ContractSize.Medium, "[Chase]", "c.ev4.w", "c.ev4.ok", 160, "", 10016f, -10112f, RegionsTable.SouthAlliance);
      Add("EV-5", "Razorfen Quarantine", "Kill 3 infected matriarchs at Razorfen Downs (fewer or later plague boars).",
        ContractKind.Event, ContractSize.Medium, "[Poison]", "c.ev5.w", "c.ev5.ok", 160, "", -12700f, -8200f, RegionsTable.SouthKalimdor);
      Add("EV-6", "The Titans Must Stand", "Bring 3 titan cores to the constructs that keep the Veil of Uldum (+50% life, +30% damage).",
        ContractKind.Event, ContractSize.Medium, "[Construct]", "c.ev6.w", "c.ev6.ok", 180, "", -14784f, -18496f, RegionsTable.SouthKalimdor);
      Add("EV-7", "Heart of the Volcano", "Read 3 vents in Un'Goro (you choose: the volcano sleeps or rages for 10 turns).",
        ContractKind.Event, ContractSize.Medium, "", "c.ev7.w", "c.ev7.ok", 160, "", -12544f, -15168f, RegionsTable.SouthKalimdor);
      Add("EV-8", "Cave-In", "Place 3 charges at the east aqir tunnel mouth (shuts tunnel for 4 turns).",
        ContractKind.Event, ContractSize.Small, "", "c.ev8.w", "c.ev8.ok", 90, "", -14900f, -17478f, RegionsTable.SouthKalimdor);

      Add("IN-3", "Thing from Raven Hill", "Stop the Raven Hill uprising and defeat Stitches.",
        ContractKind.Insurgency, ContractSize.Medium, "[Poison]", "c.in3.w", "c.in3.ok", 160, "", 11584f, -14656f, RegionsTable.SouthAlliance);
      Add("IN-6", "Tides of Azshara", "Defeat Commander Sivara on the coast and claim the Tidestone.",
        ContractKind.Insurgency, ContractSize.Large, "[Swarm]", "c.in6.w", "c.in6.ok", 260, "", -3600f, 1400f, RegionsTable.TheIslands);
      Add("IN-7", "The Leper Revolt", "Shut Gnomeregan's gas valves and stop Thermaplugg.",
        ContractKind.Insurgency, ContractSize.Medium, "[Construct, Poison]", "c.in7.w", "c.in7.ok", 160, "", 8700f, -6300f, RegionsTable.SouthAlliance);

      // Undead Brann Scourge Orders (B 16.2)
      Add("SC-1", "Fill the Wells", "Poison 3 wells (enemies near them do not regenerate for 3 turns).",
        ContractKind.Scourge, ContractSize.Medium, "", "c.sc1.w", "c.sc1.ok", 140, "", 12352f, 9536f, RegionsTable.NorthAlliance);
      Add("SC-2", "A Familiar Face", "Silence a good Control Point defender tower for 90 s.",
        ContractKind.Scourge, ContractSize.Medium, "", "c.sc2.w", "c.sc2.ok", 140, "", 15936f, 768f, RegionsTable.NorthAlliance);
      Add("SC-3", "The Corpse Cart", "Collect 10 corpses after a battle (6 skeletons for 3 turns).",
        ContractKind.Scourge, ContractSize.Small, "", "c.sc3.w", "c.sc3.ok", 60, "", 12352f, 9536f, RegionsTable.NorthAlliance);
      Add("SC-4", "The League's Archive", "Rob the archive of an enemy capital and get out (15 Knowledge).",
        ContractKind.Scourge, ContractSize.Large, "", "c.sc4.w", "c.sc4.ok", 250, "", 11232f, -4736f, RegionsTable.SouthAlliance);
    }

    private static void Add(string code, string title, string summary, int kind, int size, string tags,
      string wLine, string dLine, int av, string site, float ax, float ay, int reg)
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
        FixedRegion = reg
      };
      All.Add(def);
      _byCode[code] = def;
    }

    internal static ContractDef Get(string code)
    {
      EnsureLoaded();
      return !string.IsNullOrEmpty(code) && _byCode.TryGetValue(code, out var d) ? d : null;
    }

    // ---- who may post what ------------------------------------------------------------------------------------------------

    private static string[] EvNorth = { "Lordaeron", "Dalaran", "Quel'thalas" };
    private static string[] EvSouth = { "Stormwind", "Ironforge", "Kul'tiras" };
    private static string[] EvHyjal = { "Druids", "Sentinels", "Orcish Horde", "Tauren Tribes" };
    private static string[] EvKalimdor =
      { "Orcish Horde", "Tauren Tribes", "Darkspear Tribe", "Zandalari Empire", "Druids", "Sentinels" };
    private static string[] EvUldum = { "Orcish Horde", "Tauren Tribes", "Darkspear Tribe", "Zandalari Empire" };
    private static string[] EvTax = { "Stormwind", "Lordaeron", "Dalaran" };

    // ALL contracts this client could post now. 0.89.0 stopped after the first four of the table -- and the first four are
    // always possible, so nobody was ever offered anything but OP-1 to OP-4.
    internal static List<ContractDef> EligibleFor(player client, bool ignoreTurnGate)
    {
      EnsureLoaded();
      var list = new List<ContractDef>();
      var fac = client?.GetPlayerData().Faction;
      if (fac == null || !Diplomacy.MayHire(client))
      {
        return list;
      }

      var turn = GameTimeManager.Turn;
      for (var i = 0; i < All.Count; i++)
      {
        var def = All[i];
        if (def.Size == ContractSize.Large && !ignoreTurnGate && turn < 6)
        {
          continue; // slow start (B 4.2)
        }

        if (!Locks.IsTypeLocked(def.Code, turn) && !ContractEngine.IsOpen(def.Code, GetPlayerId(client))
            && Possible(def, client, fac.Name, turn))
        {
          list.Add(def);
        }
      }

      return list;
    }

    private static bool Possible(ContractDef def, player client, string name, int turn)
    {
      var undead = AdventurerState.Standing == AdventurerState.StandingUndead;
      var code = def.Code;
      if (def.Kind == ContractKind.Scourge)
      {
        return undead && (code == "SC-3" || (code == "SC-2" ? ContractSites.EnemyCpNear(client, true) != null : turn >= 6));
      }

      if (undead)
      {
        // the Legion team's Brann: small work, raids behind the lines, help in distress -- nothing for the League
        return code == "OP-1" || code == "OP-2" || code == "OP-3" || code == "OP-4" || code == "OP-7"
               || (def.Kind == ContractKind.Regional && code != "TH-4" && RegionalPossible(code, client));
      }

      if (def.Kind == ContractKind.Dwarven)
      {
        return Diplomacy.IsIronforgeAlive(client) && (code == "DW-6" || !ContractEngine.WasCompleted(code))
               && (code != "DW-3" || Terrain.UldumVeil.IsOpen)
               && (code != "DW-4" || !Bosses.BossFrame.DefeatedCodes.Contains("B1"))
               && (code != "DW-5" || !Bosses.BossFrame.DefeatedCodes.Contains("B3"))
               && (code != "DW-7" || (turn >= 4 && !AdventurerState.GryphonUnlocked));
      }

      if (def.Kind == ContractKind.Regional)
      {
        return RegionalPossible(code, client);
      }

      if (def.Kind == ContractKind.Event)
      {
        return EventPossible(code, client, name, turn);
      }

      if (def.Kind == ContractKind.Insurgency)
      {
        return InsurgencyDirector.IsActive(code);
      }

      if (code == "OP-4")
      {
        return ContractSites.CampNear(client, out _) != null;
      }

      if (code == "OP-5")
      {
        return !ThandolBridge.IsOpen && ContractSites.AcrossTheSpan(client) != null;
      }

      if (code == "OP-6")
      {
        return FindDistressedAlly(client) >= 0;
      }

      if (code == "OP-8a")
      {
        return Among(name, EvKalimdor);
      }

      if (code == "OP-8b")
      {
        return Among(name, EvNorth) || Among(name, EvSouth) || name == "Gilneas";
      }

      if (code == "OP-9")
      {
        return (Among(name, EvNorth) || Among(name, EvSouth))
               && (Timelines.Factions.Forsaken.ForsakenUndercity.Square == null || !Timelines.Factions.Forsaken.ForsakenUndercity.Square.IsOpen);
      }

      if (code == "OP-10")
      {
        return turn >= 8 && ShatteredLegacies.Dungeons.AqTunnelExcavation.IsSealed;
      }

      return code != "OP-7" || ContractSites.EnemyCpNear(client, false) != null;
    }

    private static bool RegionalPossible(string code, player client)
    {
      var pid = GetPlayerId(client);
      if (Distress.GetScore(pid) < Distress.OfferThreshold)
      {
        return false;
      }

      var lead = Distress.LeadingTeam();
      if (lead != null && client.GetPlayerData().Team == lead)
      {
        return false;
      }

      if (Distress.BestDistressRegion(pid, out var foe, out var cpId) <= 0 || foe < 0)
      {
        return false;
      }

      if (code == "TH-1" || code == "TH-2")
      {
        return cpId != 0 && (code == "TH-1" || RegionalContracts.HasRoad(cpId, foe));
      }

      var seat = ContractSites.SeatOf(client);
      if (seat == null)
      {
        return false;
      }

      // TH-3 while they stand at the gate, TH-4 once the seat is lost
      return code == "TH-3" ? seat.Owner == client && ContractSites.AttackersAt(client, seat) >= 6 : seat.Owner != client;
    }

    private static bool EventPossible(string code, player client, string name, int turn)
    {
      if (code == "EV-4")
      {
        return Among(name, EvTax) && GreatAllianceTaxation.IsActiveAndStanding && turn / 10 - LastEv4Window >= 2;
      }

      if (!EventContracts.InWindow(code, turn))
      {
        return false;
      }

      if (code == "EV-8")
      {
        return Among(name, EvKalimdor) && name != "Orcish Horde" && name != "Sentinels" && turn - LastEv8Turn >= 15;
      }

      if (MajorEventsDone >= 3 || ContractEngine.WasCompleted(code))
      {
        return false;
      }

      return Among(name, code == "EV-1" ? EvNorth : code == "EV-2" ? EvSouth : code == "EV-3" ? EvHyjal
        : code == "EV-6" ? EvUldum : EvKalimdor);
    }

    private static bool Among(string name, string[] list)
    {
      for (var i = 0; i < list.Length; i++)
      {
        if (list[i] == name)
        {
          return true;
        }
      }

      return false;
    }

    // The four cards a player sees (B 4.2): what is urgent first, then what only this faction has, then Open Work. The
    // rest rotates every 3 turns, the same on every client (no random number: opening the menu must not change the game).
    internal static List<ContractDef> OfferFor(player client)
    {
      var all = EligibleFor(client, false);
      var offer = new List<ContractDef>();
      var shift = GameTimeManager.Turn / 3 + GetPlayerId(client);
      Take(all, offer, ContractKind.Regional, 2, shift);
      Take(all, offer, ContractKind.Insurgency, 1, shift);
      Take(all, offer, ContractKind.Event, 1, shift);
      Take(all, offer, ContractKind.Scourge, 2, shift);
      Take(all, offer, ContractKind.Dwarven, 3, shift);
      Take(all, offer, ContractKind.OpenWork, OfferSize, shift);
      return offer;
    }

    internal const int OfferSize = 4;

    private static void Take(List<ContractDef> all, List<ContractDef> offer, int kind, int max, int shift)
    {
      var of = new List<ContractDef>();
      for (var i = 0; i < all.Count; i++)
      {
        if (all[i].Kind == kind)
        {
          of.Add(all[i]);
        }
      }

      for (var i = 0; i < of.Count && i < max && offer.Count < OfferSize; i++)
      {
        offer.Add(of[(i + shift) % of.Count]);
      }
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
      var code = c.Def.Code;
      if (c.Def.Kind == ContractKind.Dwarven)
      {
        DwarvenReward(code, client);
        IronforgeCommissionsDone++;
      }
      else if (c.Def.Kind == ContractKind.Insurgency)
      {
        AdventurerUtil.AddGold(client, code == "IN-6" ? 120 : 60);
      }
      else if (!OpenWorkContracts.Reward(c, client) && !EventContracts.Reward(c) && !RegionalContracts.Reward(c, client))
      {
        AiApi.LogPin("brann contract " + code + ": no reward defined");
      }

      AidLedger.Record(client, c.Def.AvValue);
    }

    private static void DwarvenReward(string code, player client)
    {
      if (code == "DW-1")
      {
        AdventurerUtil.AddKnowledge(client, 5);
        GrantStipend(client, 5, 10);
      }
      else if (code == "DW-2")
      {
        AdventurerUtil.AddKnowledge(client, 30);
        AdventurerUtil.AddGold(client, 250);
      }
      else if (code == "DW-3")
      {
        AdventurerUtil.AddKnowledge(client, 5);
        UnearthArtifact(client);
      }
      else if (code == "DW-4")
      {
        AdventurerUtil.AddKnowledge(client, 10);
        ContractEffects.GiveUnits(client, UNIT_N02D_WAR_GOLEM_IRONFORGE, AdventurerConfig.IronforgeX, AdventurerConfig.IronforgeY, 2, 0f);
      }
      else if (code == "DW-5")
      {
        AdventurerUtil.AddKnowledge(client, 10);
        ContractEffects.GiveUnits(client, UNIT_H01P_STEAM_TANK_IRONFORGE, AdventurerConfig.IronforgeX, AdventurerConfig.IronforgeY, 1, 0f);
      }
      else if (code == "DW-6")
      {
        ContractEffects.RaiseControl(client, 0.5f, 5);
      }
      else if (code == "DW-7")
      {
        AdventurerUtil.AddKnowledge(client, 10);
        ContractEffects.GiveUnits(client, FourCC("hgry"), AdventurerConfig.IronforgeX, AdventurerConfig.IronforgeY, 2, 0f);
        Brann.SaddleUp.UnlockGryphon();
        World.JournalStop2.NoteAlteracGryphonDone();
      }
    }

    // DW-3 replaces Ironforge's quest "Secrets of Uldum": the same four artifacts, one that nobody has yet. It waits in
    // Ironforge for a hero of the client; if all four exist already, their places are shown, as the quest does.
    private static void UnearthArtifact(player client)
    {
      int[] types = { ITEM_I01A_DEMON_SOUL, ITEM_I00F_GLOVES_OF_AHN_QIRAJ, ITEM_I00Z_THUNDERFURY, ITEM_I01T_FANDRAL_S_FLAMESCYTHE };
      var start = GetRandomInt(0, types.Length - 1);
      for (var i = 0; i < types.Length; i++)
      {
        var type = types[(start + i) % types.Length];
        if (ArtifactManager.GetFromTypeId(type) != null)
        {
          continue;
        }

        ArtifactManager.Register(new Artifact(CreateItem(type, AdventurerConfig.IronforgeX - 200f, AdventurerConfig.IronforgeY - 200f)));
        Tell.Note(client, "The League brought " + GetObjectName(type) + " from Uldum. It waits for a hero at the Ironforge workshop.");
        return;
      }

      ArtifactManager.GetFromTypeId(types[start])?.Ping(client);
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
  }
}

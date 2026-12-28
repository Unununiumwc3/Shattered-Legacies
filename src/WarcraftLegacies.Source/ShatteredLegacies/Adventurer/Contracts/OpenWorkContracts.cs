using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.1: what Brann really does in Open Work (OP) and in the digs of Ironforge's commissions (DW-1, 2, 3, 6).
  // Prepare: the places, when the contract is posted (false = not possible now). Start: he reached the witness.
  internal static class OpenWorkContracts
  {
    private const float EscapeDist = 1800f;

    internal static bool Prepare(ContractInstance c, player client)
    {
      var code = c.Def.Code;
      if (code == "OP-1")
      {
        return UseSite(c, ContractSites.SiteNear(client, 5));
      }

      if (code == "DW-1")
      {
        return UseSite(c, Anchors.FindSite(GetRandomInt(0, 1) == 0 ? "Swamp of Sorrows" : "Zul'Gurub"));
      }

      if (code == "DW-2")
      {
        c.SecondSite = GetRandomInt(0, 1) == 0 ? "Dire Maul" : "Zul'Farrak";
        return UseSite(c, Anchors.FindSite(GetRandomInt(0, 1) == 0 ? "Eldarath" : "Stonetalon"));
      }

      if (code == "DW-3")
      {
        return UseSite(c, Anchors.FindSite("Uldum"));
      }

      if (code == "DW-6")
      {
        var pick = GetRandomInt(0, 2);
        return UseSite(c, Anchors.FindSite(pick == 0 ? "Loch Modan" : pick == 1 ? "Wetlands" : "Searing Gorge"));
      }

      if (code == "DW-7")
      {
        c.TargetX = 11840f;
        c.TargetY = 4800f;
        AdventurerUtil.FindWalkable(ref c.TargetX, ref c.TargetY);
        return true;
      }

      if (code == "OP-2" || code == "OP-3")
      {
        var site = ContractSites.SiteNear(client, 4);
        var first = code == "OP-2" ? GetRandomInt(0, Anchors.AnchorsPerSite - 1) : 0;
        c.Site = Anchors.SiteNames[site];
        c.TargetX = ContractSites.AnchorX(site, first);
        c.TargetY = ContractSites.AnchorY(site, first);
        return true;
      }

      if (code == "OP-4")
      {
        var cp = ContractSites.CampNear(client, out var leader);
        if (cp == null)
        {
          return false;
        }

        c.Prey = leader;
        c.TargetCpTypeId = cp.UnitType;
        PlaceBeside(c, GetUnitX(cp.Unit), GetUnitY(cp.Unit), 1500f, client);
        return true;
      }

      if (code == "OP-5")
      {
        // 0.89.2: never declare an `out` variable behind || or ?: when it is used later -- CSharp.lua declares it inside
        // that branch and it is nil afterwards (OP-5 stopped all bot postings of the turn, OP-6 had no goal). LESSONS 37.
        var partner = ContractSites.AcrossTheSpan(client);
        var hasHome = ContractSites.HomeOf(client, out _, out var cy);
        if (partner == null || !hasHome)
        {
          return false;
        }

        c.AllyTargetSlot = GetPlayerId(partner);
        c.TargetX = 15744f;
        c.TargetY = cy > 400f ? 1400f : -1000f;
        return true;
      }

      if (code == "OP-6")
      {
        c.AllyTargetSlot = ContractCatalogue.FindDistressedAlly(client);
        if (c.AllyTargetSlot < 0)
        {
          return false;
        }

        var allyHome = ContractSites.HomeOf(Player(c.AllyTargetSlot), out var ax, out var ay);
        if (!allyHome)
        {
          return false;
        }

        if (!ContractSites.HomeOf(client, out var hx, out var hy))
        {
          return false;
        }

        // the supplies wait at the client's home, the ally's home is the goal
        c.RoadBx = ax;
        c.RoadBy = ay;
        c.TargetX = hx + 420f;
        c.TargetY = hy - 260f;
        AdventurerUtil.FindWalkable(ref c.TargetX, ref c.TargetY);
        return true;
      }

      if (code == "OP-7")
      {
        var cp = ContractSites.EnemyCpNear(client, false);
        if (cp == null)
        {
          return false;
        }

        c.TargetCpTypeId = cp.UnitType;
        c.AggressorSlot = GetPlayerId(cp.Owner);
        PlaceBeside(c, GetUnitX(cp.Unit), GetUnitY(cp.Unit), 2200f, client);
        return true;
      }

      return false;
    }

    private static bool UseSite(ContractInstance c, int site)
    {
      if (site < 0)
      {
        return false;
      }

      c.Site = Anchors.SiteNames[site];
      c.TargetX = ContractSites.AnchorX(site, 0);
      c.TargetY = ContractSites.AnchorY(site, 0);
      return true;
    }

    // the witness stands `dist` away from a dangerous place, on the client's side of it
    internal static void PlaceBeside(ContractInstance c, float x, float y, float dist, player client)
    {
      if (!ContractSites.HomeOf(client, out var hx, out var hy))
      {
        hx = AdventurerConfig.IronforgeX;
        hy = AdventurerConfig.IronforgeY;
      }

      var a = Atan2(hy - y, hx - x);
      c.TargetX = x + dist * Cos(a);
      c.TargetY = y + dist * Sin(a);
      if (!AdventurerUtil.FindWalkable(ref c.TargetX, ref c.TargetY))
      {
        c.TargetX = x;
        c.TargetY = y;
        AdventurerUtil.FindWalkable(ref c.TargetX, ref c.TargetY);
      }
    }

    internal static void Start(ContractInstance c)
    {
      var code = c.Def.Code;
      if (c.Site != "" && code != "OP-2" && code != "OP-3")
      {
        TryDig(c);
      }
      else if (code == "DW-7")
      {
        c.Marks = new MarkSet(5f);
        c.Marks.Add(11264f, 6208f, true);
        c.Step("Hold the Wildhammer aviary perch in Alterac Mountains (5 s without being hit)");
        c.PingBrann(11264f, 6208f);
      }
      else if (code == "OP-2")
      {
        StartCamp(c);
      }
      else if (code == "OP-3")
      {
        var site = Anchors.FindSite(c.Site);
        c.Marks = new MarkSet(1f);
        for (var i = 1; i <= 4; i++)
        {
          c.Marks.Add(ContractSites.AnchorX(site, i), ContractSites.AnchorY(site, i), false);
        }

        c.Step("Plant 4 survey poles (0 of 4)");
      }
      else if (code == "OP-4")
      {
        c.Step("Slay the pack leader: " + (c.Prey != null ? GetUnitName(c.Prey) : "gone"));
        if (AdventurerUtil.IsAlive(c.Prey))
        {
          c.Effects.Add(AddSpecialEffectTarget(GetLocalPlayer() == AdventurerState.Owner
            ? "Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl" : "", c.Prey, "overhead"));
          c.PingBrann(GetUnitX(c.Prey), GetUnitY(c.Prey));
        }
      }
      else if (code == "OP-5")
      {
        c.Marks = new MarkSet(3f);
        c.Marks.Add(15744f, c.TargetY > 0f ? -1000f : 1400f, true);
        c.Step("Carry the letters over the sealed Thandol Span (smugglers' ledge or gryphon)");
      }
      else if (code == "OP-6")
      {
        c.Marks = new MarkSet(9999f); // only its symbol: the Beacon's light decides
        c.Marks.Add(c.RoadBx, c.RoadBy, true);
        c.Step("Bring the supplies to your client's ally and light a Beacon there");
      }
      else if (code == "OP-7")
      {
        var cp = AiApi.SafeCp(c.TargetCpTypeId);
        c.Marks = new MarkSet(10f) { Radius = 420f };
        c.Marks.Add(GetUnitX(cp.Unit), GetUnitY(cp.Unit), true);
        c.Step("Read the war table at " + cp.Name + " (stand there for 10 s without being hit)");
      }
    }

    internal static void Tick(ContractInstance c, float dt)
    {
      var code = c.Def.Code;
      if (c.Site != "" && code != "OP-2" && code != "OP-3")
      {
        // another dig was still open, or this one was given up: it starts as soon as nothing else is dug
        if (!Dig.HasActive)
        {
          TryDig(c);
        }

        return;
      }

      if (code == "DW-7")
      {
        if (c.Marks.Tick(dt))
        {
          ContractEngine.Complete(c);
        }

        return;
      }

      if (code == "OP-2")
      {
        TickCamp(c);
      }
      else if (code == "OP-3")
      {
        if (c.Marks.Tick(dt))
        {
          c.Step("Plant 4 survey poles (" + I2S(c.Marks.DoneCount) + " of 4)");
          if (c.Marks.DoneCount >= 4)
          {
            ContractEngine.Complete(c);
          }
        }
      }
      else if (code == "OP-4")
      {
        if (!AdventurerUtil.IsAlive(c.Prey))
        {
          ContractEngine.Complete(c);
        }
      }
      else if (code == "OP-5")
      {
        TickLetters(c, dt);
      }
      else if (code == "OP-6")
      {
        if (BrannSpells.IsInBeaconLight(c.Marks.X[0], c.Marks.Y[0]))
        {
          ContractEngine.Complete(c);
        }
      }
      else if (code == "OP-7")
      {
        TickWarTable(c, dt);
      }
    }

    // ---- digs -------------------------------------------------------------------------------------------------------

    private static void TryDig(ContractInstance c)
    {
      if (Dig.HasActive)
      {
        if (!c.DigStarted)
        {
          c.DigStarted = true; // said once
          Tell.NoteBrann("Finish your current dig first. The dig in " + c.Site + " starts right after it.");
          c.Step("Finish your current dig, then dig in " + c.Site);
        }

        return;
      }

      c.DigStarted = true;
      Dig.StartDigBySiteName(c.Site);
      c.Step("Complete the dig in " + c.Site);
    }

    // a dig is finished; true when this contract wanted it
    internal static bool OnDig(ContractInstance c, string siteName)
    {
      if (!c.WitnessReached || c.Site != siteName || c.Def.Code == "OP-2" || c.Def.Code == "OP-3")
      {
        return false;
      }

      if (c.SecondSite != "")
      {
        c.Site = c.SecondSite;
        c.SecondSite = "";
        c.DigStarted = false;
        c.Step("The second dig: " + c.Site);
        return true;
      }

      ContractEngine.Complete(c);
      return true;
    }

    // ---- OP-2: the prisoners ----------------------------------------------------------------------------------------

    private static void StartCamp(ContractInstance c)
    {
      // the camp lies at another spot of the same site, with a patrol around it
      var site = Anchors.FindSite(c.Site);
      var best = 0;
      var bestDist = 1e14f;
      for (var a = 0; a < Anchors.AnchorsPerSite; a++)
      {
        var d = AdventurerUtil.DistSq(c.TargetX, c.TargetY, ContractSites.AnchorX(site, a), ContractSites.AnchorY(site, a));
        if (d > 700f * 700f && d < bestDist)
        {
          bestDist = d;
          best = a;
        }
      }

      c.RoadAx = ContractSites.AnchorX(site, best);
      c.RoadAy = ContractSites.AnchorY(site, best);
      for (var i = 0; i < 4; i++)
      {
        var a = i * 1.570796f;
        c.Spawns.Add(CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), AdventurerConfig.InsurgentRaiderId,
          c.RoadAx + 230f * Cos(a), c.RoadAy + 230f * Sin(a), a * 57.29578f));
      }

      c.Marks = new MarkSet(3f) { Radius = 170f };
      c.Marks.Add(c.RoadAx, c.RoadAy, true);
      c.Step("Free the prisoners in the camp (sneak to them or beat the guards, 3 s)");
    }

    private static void TickCamp(ContractInstance c)
    {
      if (c.Marks.Tick(1f))
      {
        ContractEngine.Complete(c);
      }
    }

    // ---- OP-4: the pack without its head ------------------------------------------------------------------------------

    internal static void WeakenCamp(ContractInstance c)
    {
      var cp = AiApi.SafeCp(c.TargetCpTypeId);
      if (cp?.Unit == null || GetPlayerId(cp.Owner) < 24)
      {
        return;
      }

      var camp = ContractSites.CampOf(cp);
      for (var i = 0; i < camp.Count; i++)
      {
        ContractEffects.LowerDamage(camp[i], 0.7f, 120f);
      }
    }

    // ---- OP-5 -------------------------------------------------------------------------------------------------------

    private static void TickLetters(ContractInstance c, float dt)
    {
      if (Events.ThandolBridge.IsOpen)
      {
        Tell.NoteBrann("The Thandol Span is open. Nobody needs a smuggler any more.");
        ContractEngine.EndContract(c, ContractStatus.Void);
        return;
      }

      if (!c.Marks.Tick(dt))
      {
        return;
      }

      if (c.Stage == 0)
      {
        c.Stage = 1;
        c.Marks.Add(c.TargetX, c.TargetY, true);
        c.Step("Bring the answer back over the Span");
        return;
      }

      ContractEngine.Complete(c);
    }

    // ---- OP-7 -------------------------------------------------------------------------------------------------------

    private static void TickWarTable(ContractInstance c, float dt)
    {
      var hero = AdventurerState.Hero;
      if (c.Stage == 0)
      {
        if (c.Marks.Tick(dt))
        {
          c.Stage = 1;
          c.Step("Get away alive (" + I2S(R2I(EscapeDist)) + " from the war table)");
          Tell.NoteBrann("You know the plan by heart. Now get away alive.");
        }

        return;
      }

      if (!AdventurerUtil.IsAlive(hero))
      {
        c.Stage = 0; // dead men tell no tales
        c.Marks.Reopen(0);
        c.Step("You fell before you could tell anybody. Read the war table again");
        return;
      }

      if (!IsUnitHidden(hero) && AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), c.Marks.X[0], c.Marks.Y[0])
          > EscapeDist * EscapeDist)
      {
        ContractEngine.Complete(c);
      }
    }

    // ---- what the client gets -----------------------------------------------------------------------------------------

    internal static bool Reward(ContractInstance c, player client)
    {
      var code = c.Def.Code;
      if (code == "OP-1")
      {
        AdventurerUtil.AddKnowledge(client, 8);
      }
      else if (code == "DW-7")
      {
        c.Marks = new MarkSet(5f);
        c.Marks.Add(11264f, 6208f, true);
        c.Step("Hold the Wildhammer aviary perch in Alterac Mountains (5 s without being hit)");
        c.PingBrann(11264f, 6208f);
      }
      else if (code == "OP-2")
      {
        ContractEffects.GiveUnits(client, FourCC("hfoo"), c.RoadAx, c.RoadAy, 8, 0f);
      }
      else if (code == "OP-3")
      {
        for (var i = 0; i < c.Marks.X.Count; i++)
        {
          ContractEffects.Reveal(client, c.Marks.X[i], c.Marks.Y[i], 700f, 180f);
        }
      }
      else if (code == "OP-4")
      {
        WeakenCamp(c);
      }
      else if (code == "OP-5")
      {
        var partner = Player(c.AllyTargetSlot);
        AdventurerUtil.AddKnowledge(client, 6);
        AdventurerUtil.AddKnowledge(partner, 6);
        ContractEffects.RevealHome(client, partner, 60f);
        ContractEffects.RevealHome(partner, client, 60f);
        Tell.PlayKey(partner, c.Def.DoneLine);
      }
      else if (code == "OP-6")
      {
        AdventurerUtil.AddKnowledge(client, 4);
        AdventurerUtil.AddGold(c.AllyTargetSlot >= 0 ? Player(c.AllyTargetSlot) : client, 80);
      }
      else if (code == "OP-7")
      {
        AdventurerUtil.AddKnowledge(client, 10);
        if (c.AggressorSlot >= 0)
        {
          ContractEffects.RevealHome(client, Player(c.AggressorSlot), 60f);
        }
      }
      else
      {
        return false;
      }

      return true;
    }
  }
}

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

      if (code == "OP-8a") return BirdHuntContract.Prepare(c, client, false);
      if (code == "OP-8b") return BirdHuntContract.Prepare(c, client, true);
      if (code == "OP-9") return RatInfestationContract.Prepare(c);
      if (code == "OP-10") return AqTunnelSabotageContract.Prepare(c);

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
      if (code == "OP-8a")
      {
        BirdHuntContract.Start(c, false);
        return;
      }

      if (code == "OP-8b")
      {
        BirdHuntContract.Start(c, true);
        return;
      }

      if (code == "OP-9")
      {
        RatInfestationContract.Start(c);
        return;
      }

      if (code == "OP-10")
      {
        AqTunnelSabotageContract.Start(c);
        return;
      }

      if (c.Site != "" && code != "OP-2" && code != "OP-3")
      {
        TryDig(c);
      }
      else if (code == "OP-2")
      {
        StartCamp(c);
      }
      else if (code == "OP-3")
      {
        var site = Anchors.FindSite(c.Site);
        c.Marks = c.LongMode ? new MarkSet(1f) : MarkSet.Touch();
        for (var i = 1; i <= 4; i++)
        {
          c.Marks.Add(ContractSites.AnchorX(site, i), ContractSites.AnchorY(site, i), false);
        }

        c.Step(c.LongMode ? "Plant 4 survey poles (0 of 4, 1 s each)" : "Touch 4 survey poles (0 of 4)");
      }
      else if (code == "OP-4")
      {
        EnsurePreyDeathHook();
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
        c.Marks = c.LongMode ? new MarkSet(3f) : MarkSet.Touch();
        c.Marks.Add(15744f, c.TargetY > 0f ? -1000f : 1400f, true);
        c.Step("Carry the letter across the Thandol Span");
      }
      else if (code == "OP-6")
      {
        c.Marks = new MarkSet(9999f); // only its symbol: the Beacon's light decides
        c.Marks.Add(c.RoadBx, c.RoadBy, true);
        c.Step("Light an Expedition Beacon [W] within 400 of the ally's capital");
      }
      else if (code == "OP-7")
      {
        var cp = AiApi.SafeCp(c.TargetCpTypeId);
        if (cp?.Unit == null)
        {
          ContractEngine.VoidWithRefund(c, "The war table is no longer there.");
          return;
        }

        c.Marks = MarkSet.Quietly(10f, 420f);
        c.Marks.Add(GetUnitX(cp.Unit), GetUnitY(cp.Unit), true);
        c.Step("Read the war table at " + cp.Name + " (10 s without being hit)");
      }
    }

    internal static void Tick(ContractInstance c, float dt)
    {
      var code = c.Def.Code;
      if (code == "OP-8a" || code == "OP-8b")
      {
        BirdHuntContract.Tick(c);
        return;
      }

      if (code == "OP-9")
      {
        RatInfestationContract.Tick(c);
        return;
      }

      if (code == "OP-10")
      {
        AqTunnelSabotageContract.Tick(c);
        return;
      }

      if (c.Site != "" && code != "OP-2" && code != "OP-3")
      {
        // another dig was still open, or this one was given up: it starts as soon as nothing else is dug
        if (!Dig.HasActive)
        {
          TryDig(c);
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
          if (c.PreyCredited)
          {
            ContractEngine.Complete(c);
          }
          else
          {
            ContractEngine.VoidWithRefund(c, "Someone else killed the beast before you or your client.");
          }
        }
      }
      else if (code == "OP-5")
      {
        TickLetters(c, dt);
      }
      else if (code == "OP-6")
      {
        var beacon = AdventurerState.BeaconUnit;
        if (AdventurerUtil.IsAlive(beacon)
            && AdventurerUtil.DistSq(GetUnitX(beacon), GetUnitY(beacon), c.Marks.X[0], c.Marks.Y[0]) <= 400f * 400f)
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
      if (Dig.HasActive && Dig.IsContractDig && Anchors.SiteNames[Dig.SiteIndex] == c.Site)
      {
        c.DigStarted = true;
        return;
      }

      // B1: Contract digs always go first; personal dig pauses and resumes afterwards automatically
      c.DigStarted = true;
      Dig.StartContractDig(c.Site);
      c.Step("Complete the dig in " + c.Site);
    }

    // a dig is finished; true when this contract wanted it
    internal static bool OnDig(ContractInstance c, string siteName)
    {
      if (!c.WitnessReached || c.Site != siteName || c.Def.Code == "OP-2" || c.Def.Code == "OP-3")
      {
        return false;
      }

      if (c.LongMode && c.SecondSite != "")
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

    // ---- OP-4 kill credit: only Brann's or client's kill counts -----------------------------------------------------

    private static trigger _preyDeathTrig;

    private static void EnsurePreyDeathHook()
    {
      if (_preyDeathTrig != null)
      {
        return;
      }

      _preyDeathTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_preyDeathTrig, Player(PLAYER_NEUTRAL_AGGRESSIVE), EVENT_PLAYER_UNIT_DEATH, null);
      TriggerAddAction(_preyDeathTrig, () =>
      {
        var dead = GetTriggerUnit();
        var killer = GetKillingUnit();
        var kOwner = killer != null ? GetOwningPlayer(killer) : null;
        for (var i = 0; i < ContractEngine.Active.Count; i++)
        {
          var c = ContractEngine.Active[i];
          if (c.Def.Code == "OP-4" && c.Prey == dead)
          {
            var client = Player(c.ClientSlot);
            if (kOwner == AdventurerState.Owner || kOwner == client)
            {
              c.PreyCredited = true;
            }
          }
        }
      });
    }

    // ---- OP-2: the prisoners (beat 3 scaled guards at the cage; spawn on arrival <= 1200) ---------------------------

    private static void StartCamp(ContractInstance c)
    {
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
      c.TargetX = c.RoadAx;
      c.TargetY = c.RoadAy;
      c.Step("Beat the guards at the prisoner cage (0 of 3)");
    }

    private static void TickCamp(ContractInstance c)
    {
      // Correction B: guards spawn only when Brann arrives within 1200
      if (!c.Arrived)
      {
        if (!AdventurerUtil.HeroWithin(c.RoadAx, c.RoadAy, Foes.SpawnDist))
        {
          return;
        }

        c.Arrived = true;
        var count = Foes.GuardCountNear(c.RoadAx, c.RoadAy, 3);
        var sleep = c.Twist == ContractInstance.TwistNight;
        for (var i = 0; i < count; i++)
        {
          var a = i * (6.283185f / count);
          var g = Foes.SpawnGuard(c.RoadAx + 230f * Cos(a), c.RoadAy + 230f * Sin(a), false, sleep, 0);
          if (g != null) c.Spawns.Add(g);
        }

        if (c.Twist == ContractInstance.TwistElite)
        {
          var cap = Foes.SpawnCaptain(c.RoadAx + 260f, c.RoadAy, sleep, 0);
          if (cap != null) c.Spawns.Add(cap);
        }
      }

      var total = c.Spawns.Count;
      var dead = 0;
      for (var i = 0; i < total; i++)
      {
        if (!AdventurerUtil.IsAlive(c.Spawns[i]))
        {
          dead++;
        }
      }

      if (dead != c.Progress)
      {
        c.Progress = dead;
        c.HasMadeProgress = true;
        c.Step("Beat the guards (" + I2S(dead) + " of " + I2S(total) + ")");
      }

      if (total > 0 && dead >= total)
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

      if (c.Stage == 0 && c.LongMode)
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
          if (!c.LongMode)
          {
            ContractEngine.Complete(c);
            return;
          }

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
      else if (code == "OP-2")
      {
        ContractEffects.GiveUnits(client, FourCC("hfoo"), c.RoadAx, c.RoadAy, 8, 0f);
        Cue.Play(Cue.Rescue, AdventurerState.Owner);
        Cue.Play(Cue.Rescue, client);
      }
      else if (code == "OP-3" && c.Marks != null)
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
      else if (code == "OP-8a" || code == "OP-8b")
      {
        return BirdHuntContract.Reward(c, client);
      }
      else if (code == "OP-9")
      {
        return RatInfestationContract.Reward(c, client);
      }
      else if (code == "OP-10")
      {
        return AqTunnelSabotageContract.Reward(c, client);
      }
      else
      {
        return false;
      }

      return true;
    }
  }
}

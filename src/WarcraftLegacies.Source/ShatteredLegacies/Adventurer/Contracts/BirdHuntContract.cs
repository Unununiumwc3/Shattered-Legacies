using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.5: Two regional Bird Hunt minigames:
  //   OP-8a (Kalimdor):        18 identical-looking Neutral Passive Ravens (nZ51); target is named "Banded Courier Raven".
  //   OP-8b (Eastern Kingdoms): 18 identical-looking Neutral Passive Albatrosses (nZ57); target is named "Ring-Footed Albatross".
  // - Players click birds to inspect names; Surveyor's Kit flashes the target for 1.5 s ONLY within 1000 range.
  // - Every downed bird drops stackable Bird Flesh (IZji).
  // - Target drops a physical quest item (IZjj / IZjk) Brann must return -- and rival heroes can steal & fence for 250g!
  internal static class BirdHuntContract
  {
    private const int FlockSize = 18;
    private const float HuntSeconds = 110f;
    private const float SurveyRange = 1000f;

    internal static int FreeSeaFerryPasses;

    private static ContractInstance _active;
    private static List<unit> _flock = new();
    private static unit _targetBird;
    private static item _droppedItem;
    private static bool _isEk;
    private static float _expiresAt;
    private static float _nextPatrolAt;
    private static trigger _deathTrig;

    internal static bool IsActiveBird(unit u)
    {
      if (u == null || _flock.Count == 0) return false;
      for (var i = 0; i < _flock.Count; i++)
      {
        if (_flock[i] == u) return true;
      }

      return false;
    }

    internal static bool HasActiveNear(unit hero)
    {
      if (_active == null || !AdventurerUtil.IsAlive(hero)) return false;
      return AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), _active.TargetX, _active.TargetY) <= 1200f * 1200f;
    }

    internal static bool Prepare(ContractInstance c, player client, bool isEasternKingdoms)
    {
      // Pick a site matching the continent (Kalimdor for OP-8a, Eastern Kingdoms for OP-8b)
      var pool = isEasternKingdoms
        ? new[] { "Westfall", "Wetlands", "Arathi", "Stranglethorn", "Loch Modan" }
        : new[] { "Barrens", "Tanaris", "Eldarath", "Darkshore", "Stonetalon" };

      var best = -1;
      var bestDist = 1e14f;
      var hasHome = ContractSites.HomeOf(client, out var hx, out var hy);
      if (!hasHome)
      {
        best = Anchors.FindSite(pool[GetRandomInt(0, pool.Length - 1)]);
      }
      else
      {
        var choices = new List<int>();
        for (var i = 0; i < pool.Length; i++)
        {
          var si = Anchors.FindSite(pool[i]);
          if (si < 0) continue;
          var d = AdventurerUtil.DistSq(hx, hy, ContractSites.AnchorX(si, 0), ContractSites.AnchorY(si, 0));
          if (d < bestDist)
          {
            bestDist = d;
            best = si;
          }

          choices.Add(si);
        }

        if (choices.Count > 1 && GetRandomInt(0, 1) == 0)
        {
          best = choices[GetRandomInt(0, choices.Count - 1)];
        }
      }

      if (best < 0) return false;
      c.Site = Anchors.SiteNames[best];
      c.TargetX = ContractSites.AnchorX(best, 0);
      c.TargetY = ContractSites.AnchorY(best, 0);
      return true;
    }

    internal static void Start(ContractInstance c, bool isEasternKingdoms)
    {
      Cleanup(c);
      EnsureDeathHook();
      _active = c;
      _isEk = isEasternKingdoms;
      var birdWord = isEasternKingdoms ? "Ring-Footed Albatross" : "Banded Courier Raven";
      c.Step("Travel to " + c.Site + " and shoot down the " + birdWord + " (click birds or use Survey within 1000)");
    }

    internal static void Tick(ContractInstance c)
    {
      if (_active != c) return;

      // Stage 0 -> Arrival spawns the 18-bird neutral passive flock
      if (!c.Arrived)
      {
        if (!AdventurerUtil.HeroWithin(c.TargetX, c.TargetY, Foes.SpawnDist))
        {
          return;
        }

        c.Arrived = true;
        c.HasMadeProgress = true;
        SpawnFlock(c);
        var secs = c.Twist == ContractInstance.TwistRush ? 75f : HuntSeconds;
        _expiresAt = AdventurerState.Clock + secs;
        _nextPatrolAt = AdventurerState.Clock + 3f;
        var birdWord = _isEk ? "Ring-Footed Albatross" : "Banded Courier Raven";
        c.Step("Find & shoot the " + birdWord + " (" + I2S(R2I(secs)) + " s left). Click birds to read names!");
        Tell.NoteBrann("18 birds overhead! Click them to spot the " + birdWord + ", or cast Survey within 1000 range to flash it.");
        return;
      }

      // Stage 1 -> Item dropped: deliver to witness / client workshop / client home
      if (c.Stage == 1)
      {
        TickDelivery(c);
        return;
      }

      // Stage 0 active flock hunt
      var rem = _expiresAt - AdventurerState.Clock;
      if (rem <= 0f)
      {
        ContractEngine.Fail(c, "The flock migrated out of reach before you downed the courier bird.");
        return;
      }

      if (AdventurerState.Clock >= _nextPatrolAt)
      {
        _nextPatrolAt = AdventurerState.Clock + 4.5f;
        KeepFlockCircling(c);
      }

      var left = CountAliveBirds();
      var lbl = _isEk ? "Ring-Footed Albatross" : "Banded Courier Raven";
      c.Step("Shoot the " + lbl + " (" + I2S(left) + " birds left, " + I2S(R2I(rem)) + " s)");
    }

    // Called from Survey.cs when Brann casts Surveyor's Kit
    internal static bool OnSurveyPulse(unit hero)
    {
      if (_active == null || !_active.Arrived || _active.Stage != 0 || !AdventurerUtil.IsAlive(_targetBird) || !AdventurerUtil.IsAlive(hero))
      {
        return false;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var bx = GetUnitX(_targetBird);
      var by = GetUnitY(_targetBird);
      var dSq = AdventurerUtil.DistSq(hx, hy, bx, by);
      if (dSq > SurveyRange * SurveyRange)
      {
        if (AdventurerUtil.DistSq(hx, hy, _active.TargetX, _active.TargetY) <= 1800f * 1800f)
        {
          AdventurerUtil.FloatText(hx, hy, "Target bird is over 1000 away!", 255, 190, 90, 1.8f);
          return true;
        }

        return false;
      }

      // Briefly flash the real bird for 1.5 s
      var path = GetLocalPlayer() == AdventurerState.Owner
        ? "Abilities\\Spells\\Human\\Feedback\\SpellBreakerAttack.mdl" : "";
      var fx = AddSpecialEffectTarget(path, _targetBird, "overhead");
      var ringPath = GetLocalPlayer() == AdventurerState.Owner
        ? "Abilities\\Spells\\Other\\TalkToMe\\TalkToMe.mdl" : "";
      var rfx = AddSpecialEffectTarget(ringPath, _targetBird, "overhead");
      AdventurerUtil.After(1.5f, "bird survey flash", () =>
      {
        DestroyEffect(fx);
        DestroyEffect(rfx);
      });
      AdventurerUtil.FloatText(bx, by, "Banded!", 120, 255, 150, 1.6f);
      Cue.Play(Cue.SurveyHot, AdventurerState.Owner);
      return true;
    }

    internal static void OnBlunderbussHit(unit caster, unit bird, float dmg)
    {
      if (!AdventurerUtil.IsAlive(bird)) return;
      UnitDamageTarget(caster, bird, dmg, false, false, ATTACK_TYPE_HERO, DAMAGE_TYPE_MAGIC, WEAPON_TYPE_WHOKNOWS);
      DestroyEffect(AddSpecialEffect("Abilities\\Weapons\\Rifle\\RifleImpact.mdl", GetUnitX(bird), GetUnitY(bird)));
    }

    internal static void OnQuestItemFenced(player rival, int itemId)
    {
      if (_active == null || _active.Stage != 1) return;
      var wantId = _isEk ? AdventurerConfig.HarborSealItemId : AdventurerConfig.CodedDispatchItemId;
      if (itemId != wantId) return;

      var fname = rival != null ? AdventurerUtil.FactionName(GetPlayerId(rival)) : "A rival";
      for (var i = 0; i < 24; i++)
      {
        DisplayTimedTextToPlayer(Player(i), 0, 0, 10f,
          "|cffff8833" + fname + " intercepted and fenced the courier prize for 250 gold!|r");
      }

      _droppedItem = null;
      ContractEngine.Fail(_active, fname + " stole the quest item and sold it before you could deliver it!");
    }

    internal static bool Reward(ContractInstance c, player client)
    {
      if (c.Def.Code != "OP-8a" && c.Def.Code != "OP-8b")
      {
        return false;
      }

      if (c.Def.Code == "OP-8a")
      {
        // Decoded Enemy Battle Plan: 90 s vision of rival heroes & capitals + temporary MS boost
        var rivalCp = ContractSites.EnemyCpNear(client, false);
        if (rivalCp?.Owner != null)
        {
          var rp = rivalCp.Owner;
          var g = CreateGroup();
          GroupEnumUnitsOfPlayer(g, rp, null);
          var mods = new List<fogmodifier>();
          unit u;
          while ((u = FirstOfGroup(g)) != null)
          {
            GroupRemoveUnit(g, u);
            if (AdventurerUtil.IsAlive(u) && (IsUnitType(u, UNIT_TYPE_HERO) || IsUnitType(u, UNIT_TYPE_TOWNHALL)))
            {
              var fm = CreateFogModifierRadius(client, FOG_OF_WAR_VISIBLE, GetUnitX(u), GetUnitY(u), 900f, true, false);
              FogModifierStart(fm);
              mods.Add(fm);
            }
          }

          DestroyGroup(g);
          AdventurerUtil.After(90f, "op8a vision end", () =>
          {
            for (var i = 0; i < mods.Count; i++) DestroyFogModifier(mods[i]);
          });
        }

        // Brann Spyglass True Sight boon for 4 min
        if (AdventurerUtil.IsAlive(AdventurerState.Hero))
        {
          var h = AdventurerState.Hero;
          var ts = FourCC("Agyv");
          UnitAddAbility(h, ts);
          Tell.NoteBrann("Spyglass Boon: True Sight active for 4 minutes!");
          AdventurerUtil.After(240f, "op8a spyglass end", () =>
          {
            if (h != null && GetUnitTypeId(h) != 0) UnitRemoveAbility(h, ts);
          });
        }

        AdventurerUtil.AddKnowledge(client, 8);
        return true;
      }

      // OP-8b Harbor Scavenger: +15g/turn for 5 turns + free Transport Ship + 2 Free Sea Ferry Passes for Brann!
      var turnsLeft = 5;
      AiRepeat stip = null;
      stip = AiApi.Every("op8b harbor trade", 60f, () =>
      {
        if (turnsLeft <= 0 || !AiApi.IsActive(client))
        {
          stip?.Stop();
          return;
        }

        turnsLeft--;
        SetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD, GetPlayerState(client, PLAYER_STATE_RESOURCE_GOLD) + 15);
      });
      if (ContractSites.HomeOf(client, out var hx, out var hy))
      {
        ContractEffects.GiveUnits(client, FourCC("hbot"), hx, hy, 1, 0f);
      }

      FreeSeaFerryPasses += 2;
      Tell.NoteBrann("Harbor Master's Gratitude: your next 2 sea ferry crossings cost 0 Favor (total passes: " + I2S(FreeSeaFerryPasses) + ").");
      return true;
    }

    internal static void Cleanup(ContractInstance c)
    {
      if (_active != c && c != null) return;
      for (var i = 0; i < _flock.Count; i++)
      {
        var b = _flock[i];
        if (b != null && GetUnitTypeId(b) != 0)
        {
          RemoveUnit(b);
        }
      }

      _flock.Clear();
      _targetBird = null;
      if (_droppedItem != null)
      {
        RemoveItem(_droppedItem);
        _droppedItem = null;
      }

      _active = null;
    }

    private static void SpawnFlock(ContractInstance c)
    {
      AdventurerConfig.EnsureIds();
      var typeId = _isEk ? AdventurerConfig.FlockAlbatrossId : AdventurerConfig.FlockRavenId;
      var count = c.Twist == ContractInstance.TwistElite ? FlockSize + 2 : FlockSize;
      var targetIdx = GetRandomInt(0, count - 1);
      var passive = Player(PLAYER_NEUTRAL_PASSIVE);

      for (var i = 0; i < count; i++)
      {
        var a = i * (6.283185f / count);
        var rad = GetRandomReal(220f, 680f);
        var bx = c.TargetX + rad * Cos(a);
        var by = c.TargetY + rad * Sin(a);
        var u = CreateUnit(passive, typeId, bx, by, GetRandomReal(0f, 360f));
        if (u == null) continue;
        if (i == targetIdx)
        {
          BlzSetUnitName(u, _isEk ? "Ring-Footed Albatross" : "Banded Courier Raven");
          _targetBird = u;
        }

        _flock.Add(u);
      }
    }

    private static void KeepFlockCircling(ContractInstance c)
    {
      for (var i = 0; i < _flock.Count; i++)
      {
        var b = _flock[i];
        if (!AdventurerUtil.IsAlive(b)) continue;
        var a = GetRandomReal(0f, 6.283185f);
        var r = GetRandomReal(180f, 700f);
        IssuePointOrder(b, "move", c.TargetX + r * Cos(a), c.TargetY + r * Sin(a));
      }
    }

    private static int CountAliveBirds()
    {
      var n = 0;
      for (var i = 0; i < _flock.Count; i++)
      {
        if (AdventurerUtil.IsAlive(_flock[i])) n++;
      }

      return n;
    }

    private static void EnsureDeathHook()
    {
      if (_deathTrig != null) return;
      _deathTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_deathTrig, Player(PLAYER_NEUTRAL_PASSIVE), EVENT_PLAYER_UNIT_DEATH, null);
      TriggerAddAction(_deathTrig, () => AiApi.Safe("bird hunt death", OnBirdDied));
    }

    private static void OnBirdDied()
    {
      var dead = GetTriggerUnit();
      if (_active == null || !IsActiveBird(dead)) return;

      var x = GetUnitX(dead);
      var y = GetUnitY(dead);
      BirdFleshItem.DropAt(x, y);

      if (dead == _targetBird && _active.Stage == 0)
      {
        _active.Stage = 1;
        var dropId = _isEk ? AdventurerConfig.HarborSealItemId : AdventurerConfig.CodedDispatchItemId;
        _droppedItem = CreateItem(dropId, x + 32f, y);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Other\\Levelup\\Levelupcaster.mdl", x, y));
        Cue.Play(Cue.StepDone, AdventurerState.Owner);
        var itemLabel = _isEk ? "Harbor Master's Seal" : "Coded Courier Dispatch";
        Tell.NoteBrann("Got it! Pick up the " + itemLabel + " and return it to the witness or client capital (rivals can steal & sell it for 250g)!");
        _active.Step("Deliver the " + itemLabel + " to the witness or client's capital");
      }
      else
      {
        AdventurerUtil.FloatText(x, y, "+Bird Flesh", 255, 225, 130, 1.3f);
      }
    }

    private static void TickDelivery(ContractInstance c)
    {
      var hero = AdventurerState.Hero;
      var wantId = _isEk ? AdventurerConfig.HarborSealItemId : AdventurerConfig.CodedDispatchItemId;

      if (_droppedItem == null || GetItemTypeId(_droppedItem) == 0)
      {
        // Check if Brann still carries it
        if (!HasItem(hero, wantId))
        {
          ContractEngine.Fail(c, "The courier item was lost before delivery.");
          return;
        }
      }

      if (!AdventurerUtil.IsAlive(hero) || !HasItem(hero, wantId))
      {
        return;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var nearWitness = c.Witness != null && AdventurerUtil.DistSq(hx, hy, c.Witness.X, c.Witness.Y) <= 450f * 450f;
      var nearHome = ContractSites.HomeOf(Player(c.ClientSlot), out var chx, out var chy)
                     && AdventurerUtil.DistSq(hx, hy, chx, chy) <= 650f * 650f;
      var nearWs = Workshops.IsAtOpenWorkshop(hx, hy);
      if (!nearWitness && !nearHome && !nearWs)
      {
        return;
      }

      RemoveItemFromHero(hero, wantId);
      _droppedItem = null;
      ContractEngine.Complete(c);
    }

    private static bool HasItem(unit hero, int itemId)
    {
      if (hero == null) return false;
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it != null && GetItemTypeId(it) == itemId) return true;
      }

      return false;
    }

    private static void RemoveItemFromHero(unit hero, int itemId)
    {
      for (var i = 0; i < 6; i++)
      {
        var it = UnitItemInSlot(hero, i);
        if (it != null && GetItemTypeId(it) == itemId)
        {
          RemoveItem(it);
          return;
        }
      }
    }
  }
}

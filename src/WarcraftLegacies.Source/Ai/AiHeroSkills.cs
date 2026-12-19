using MacroTools.Legends;

namespace WarcraftLegacies.Source.Ai
{
  // 0.38: bot heroes learn their skills. Order per hero type from AiData.HeroSkills (generated): auras/passives
  // first, then the other skills in map order, the attribute bonus last. 0.73: each free point goes to the
  // learnable skill with the lowest level (round robin, see LearnOne); WC3 refuses maxed skills and ultimates
  // below level 6 by itself.
  // Runs on every hero level-up of a bot (event) and every 15 s for heroes with unspent points (heroes given by
  // quests, revived heroes, new forms). No unit scans.
  // 0.91.4: never Wise Council (see NeverLearn) -- the cause of the 0.91.1-0.91.3 freezes.
  // 0.80.1: skills at their last level or above the hero's level are not asked for (see Learnable).
  internal static class AiHeroSkills
  {
    private static trigger _trig;

    // 0.91.4: skills bots never learn. Wise Council (A033; A0OF has the same data) is a 4-level hero skill built on
    // the 1-level ITEM ability AImr. The 0.91.3 freeze post-mortem (tools/shattered-legacies/ai/FREEZE_DIAGNOSTICS.md,
    // "The 0.91.3 game") found WC3's main thread dead of an endless engine-internal tech check ("DepCheckAlias") on
    // Wise Council of The Dark Prophet (OZxj, Zandalari fallback since 0.80.0): 3706 nested rounds with the same
    // arguments until the 2 MiB stack ran out, in a fight of his. LearnOne gives a new point to his lowest skill and
    // Wise Council is second in his list, so a bot learning it is the most likely trigger (why only this skill and
    // hero: still open, see the guide). Bots never cast Wise Council (spell_rules.txt: skip), so their points go to
    // skills they use.
    private static bool NeverLearn(int skill)
    {
      return skill == ABILITY_A033_WISE_COUNCIL_KEL_THUZAD_LADY_VASHJ || skill == ABILITY_A0OF_WISE_COUNCIL_ANTONIDAS;
    }

    // 0.80.1: can this LEARNED skill take another level now? WC3 refuses a maxed skill or one the hero is too young
    // for, but LearnOne asked anyway: an ultimate at its last level is the lowest-level skill, so every later level-up
    // tried it first (a refused SelectHeroSkill and a bogus op=learn checkpoint each time). A skill not learned yet
    // has no ability handle -- it is always tried (WC3 refuses an ultimate below its level by itself).
    private static bool Learnable(unit u, int skill, int lvl)
    {
      if (lvl <= 0)
      {
        return true;
      }

      var ab = BlzGetUnitAbility(u, skill);
      if (ab == null)
      {
        return true;
      }

      if (lvl >= BlzGetAbilityIntegerField(ab, ABILITY_IF_LEVELS))
      {
        return false;
      }

      // level N needs hero level "required level" + (N - 1) x "level skip". A field left at 0 (WC3 then uses its
      // default) only makes this lower than WC3's rule: the skill is tried and refused as before, never wrongly skipped.
      var needs = BlzGetAbilityIntegerField(ab, ABILITY_IF_REQUIRED_LEVEL)
                  + lvl * BlzGetAbilityIntegerField(ab, ABILITY_IF_LEVEL_SKIP_REQUIREMENT);
      return GetHeroLevel(u) >= needs;
    }

    internal static void Setup()
    {
      _trig = CreateTrigger();
      for (var i = 0; i < 24; i++)
      {
        TriggerRegisterPlayerUnitEvent(_trig, Player(i), EVENT_PLAYER_HERO_LEVEL, null);
      }

      TriggerAddAction(_trig, OnLevel);
    }

    private static void OnLevel()
    {
      var u = GetLevelingUnit();
      var owner = GetOwningPlayer(u);
      if (SimpleBot.IsBot(owner) && SimpleBot.ControlsHeroes(owner))
      {
        Learn(u);
      }
    }

    // wave tick: all living bot heroes with unspent points (0.83.0 I6: includes non-legend fork heroes)
    internal static void Run()
    {
      var g = CreateGroup();
      for (var i = 0; i < SimpleBot.Bots.Count; i++)
      {
        var p = SimpleBot.Bots[i];
        if (!SimpleBot.ControlsHeroes(p))
        {
          continue;
        }
        GroupEnumUnitsOfPlayer(g, p, null);
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (IsUnitType(u, UNIT_TYPE_HERO) && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f && GetHeroSkillPoints(u) > 0)
          {
            Learn(u);
          }
        }
      }

      DestroyGroup(g);
    }

    internal static void Learn(unit u)
    {
      if (SimpleBot.SkipHero(GetOwningPlayer(u), u))
      {
        return;
      }
      var t = GetUnitTypeId(u);
      if (!AiData.HeroSkills.ContainsKey(t))
      {
        return;
      }

      var order = AiData.HeroSkills[t];
      var guard = 0;
      while (GetHeroSkillPoints(u) > 0 && guard < 10)
      {
        guard++;
        if (!LearnOne(u, order))
        {
          return; // nothing learnable right now (all maxed / level too low)
        }
      }
    }

    // 0.73: round robin. The point goes to the learnable skill with the LOWEST current level (ties: list order),
    // so every active spell is learned by hero level 3-4 instead of maxing the aura first. The attribute bonus
    // (Aamk) only when nothing else can be learned.
    private static bool LearnOne(unit u, int[] order)
    {
      var tried = 0;
      for (var pass = 0; pass < order.Length; pass++)
      {
        var best = -1;
        var bestLevel = 99;
        for (var k = 0; k < order.Length; k++)
        {
          if (order[k] == Attribute || NeverLearn(order[k]) || (tried & (1 << k)) != 0)
          {
            continue;
          }

          var lvl = GetUnitAbilityLevel(u, order[k]);
          if (!Learnable(u, order[k], lvl))
          {
            continue;
          }

          if (lvl < bestLevel)
          {
            best = k;
            bestLevel = lvl;
          }
        }

        if (best < 0)
        {
          break;
        }

        tried |= 1 << best;
        var before = GetHeroSkillPoints(u);
        // 0.91.4: -trace freeze checkpoint -- a freeze right after a skill choice names hero, skill and level
        AiDiag.FreezeCheckpoint("op=learn hero=" + AiDebug.RawCode(GetUnitTypeId(u)) + " pid=P"
                                + I2S(GetPlayerId(GetOwningPlayer(u))) + " skill=" + AiDebug.RawCode(order[best])
                                + " to-level=" + I2S(bestLevel + 1));
        SelectHeroSkill(u, order[best]);
        if (GetHeroSkillPoints(u) < before)
        {
          return true;
        }
      }

      for (var k = 0; k < order.Length; k++)
      {
        if (order[k] == Attribute)
        {
          if (!Learnable(u, Attribute, GetUnitAbilityLevel(u, Attribute)))
          {
            return false;
          }

          var before = GetHeroSkillPoints(u);
          SelectHeroSkill(u, order[k]);
          return GetHeroSkillPoints(u) < before;
        }
      }

      return false;
    }

    private const int Attribute = 1096904043; // Aamk
  }
}

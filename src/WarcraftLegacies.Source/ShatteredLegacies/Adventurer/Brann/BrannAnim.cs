using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.2: Brann's weapon stance (Blunderbuss Alternate vs Melee Axe) and special channeling motion.
  // TurieL's BrahnBronzebeard.mdx carries rifle animations under "alternate" and axe/hands-free animations under default.
  internal static class BrannAnim
  {
    private const string ChannelOverheadFx = "Abilities\\Spells\\Human\\MagicSentry\\MagicSentryCaster.mdl";
    private const string ChannelDustFx = "Objects\\Spawnmodels\\Undead\\ImpaleTargetDust\\ImpaleTargetDust.mdl";

    private static string _channelTag = "";
    private static unit _channelHero;
    private static float _baseFacing;
    private static int _phase;
    private static effect _channelFx;
    private static AiRepeat _channelTask;
    private static bool _axeStance;
    private static float _lastOwnAttackAt = -99f;

    internal static void NoteOwnAttack()
    {
      _lastOwnAttackAt = AdventurerState.Clock;
    }

    internal static void ApplyDefaultStance(unit hero)
    {
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      _axeStance = false;
      AddUnitAnimationProperties(hero, "alternate", true);
    }

    // Switches between Blunderbuss (ranged Hero attack) and Dwarven Axe (Siege vs structures or close melee).
    internal static void OnAttackTarget(unit hero, unit target)
    {
      if (!AdventurerUtil.IsAlive(hero) || !AdventurerUtil.IsAlive(target) || AdventurerState.Mounted || _channelTag != "")
      {
        return;
      }

      var useAxe = IsUnitType(target, UNIT_TYPE_STRUCTURE)
                   || AdventurerUtil.DistSq(GetUnitX(hero), GetUnitY(hero), GetUnitX(target), GetUnitY(target)) <= 185f * 185f;
      if (useAxe == _axeStance)
      {
        return;
      }

      _axeStance = useAxe;
      AddUnitAnimationProperties(hero, "alternate", !useAxe);
    }

    internal static void StartChannel(unit hero, string tag)
    {
      if (!AdventurerUtil.IsAlive(hero) || string.IsNullOrEmpty(tag))
      {
        return;
      }

      if (_channelTag == tag && _channelHero == hero)
      {
        return;
      }

      StopChannel(_channelTag);
      _channelTag = tag;
      _channelHero = hero;
      _baseFacing = GetUnitFacing(hero);
      _phase = 0;

      // Sling blunderbuss onto back so both hands work with gear during the channel
      _axeStance = true;
      AddUnitAnimationProperties(hero, "alternate", false);
      SetUnitAnimation(hero, "spell one");
      DestroyEffect(AddSpecialEffect(ChannelDustFx, GetUnitX(hero), GetUnitY(hero)));
      _channelFx = AddSpecialEffectTarget(ChannelOverheadFx, hero, "overhead");

      _channelTask?.Stop();
      _channelTask = AiApi.Every("brann channel anim", 0.5f, TickChannel);
    }

    internal static void StopChannel(string tag)
    {
      if (_channelTag == "" || (!string.IsNullOrEmpty(tag) && _channelTag != tag))
      {
        return;
      }

      var hero = _channelHero;
      _channelTag = "";
      _channelHero = null;
      _channelTask?.Stop();
      _channelTask = null;
      if (_channelFx != null)
      {
        DestroyEffect(_channelFx);
        _channelFx = null;
      }

      if (AdventurerUtil.IsAlive(hero) && !AdventurerState.Mounted && !IsUnitHidden(hero))
      {
        ApplyDefaultStance(hero);
        QueueUnitAnimation(hero, "stand");
      }
    }

    internal static void StopAll()
    {
      StopChannel("");
    }

    private static void TickChannel()
    {
      var hero = _channelHero;
      if (_channelTag == "" || !AdventurerUtil.IsAlive(hero) || AdventurerState.Mounted || IsUnitHidden(hero))
      {
        StopChannel("");
        return;
      }

      // A5: never override facing or play kneeling pose while Brann has an order or recently attacked
      if (GetUnitCurrentOrder(hero) != 0 || AdventurerState.Clock - _lastOwnAttackAt < 2f)
      {
        return;
      }

      _phase++;
      // Gentle left-right surveying sweep while kneeling/working on gear
      var offset = (_phase % 4 == 1) ? 35f : (_phase % 4 == 3) ? -35f : 0f;
      SetUnitFacing(hero, _baseFacing + offset);
      if (_phase % 3 == 0)
      {
        SetUnitAnimation(hero, "spell one");
      }
    }
  }
}

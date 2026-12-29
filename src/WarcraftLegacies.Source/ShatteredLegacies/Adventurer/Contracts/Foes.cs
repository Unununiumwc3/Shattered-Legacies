using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.2 (Section 5 & Correction F): single level-scaled enemy spawner for Digs, Contracts, and Journal J3.
  // Strength is fixed at spawn from Brann's level L:
  //   Guard:        HP = 200 + 45*L, Dmg = 6 + L, count = 3 (+1 per extra player hero within 1200)
  //   Captain:      HP = 2.5x guard, Dmg = 1.5x guard
  //   Dig guardian: HP = 450 + 90*L, Dmg = 10 + 2*L
  // Never spawns closer than 350 to Brann.
  internal static class Foes
  {
    internal const float SpawnDist = 1200f;
    internal const float MinHeroDist = 350f;

    internal static int HeroLevel()
    {
      var h = AdventurerState.Hero;
      var l = h != null && GetUnitTypeId(h) != 0 ? GetHeroLevel(h) : 1;
      return l < 1 ? 1 : l;
    }

    internal static int GuardHp(int level) => 200 + 45 * (level < 1 ? 1 : level);
    internal static int GuardDmg(int level) => 6 + (level < 1 ? 1 : level);
    internal static int CaptainHp(int level) => GuardHp(level) * 5 / 2;
    internal static int CaptainDmg(int level) => GuardDmg(level) * 3 / 2;
    internal static int DigGuardianHp(int level) => 450 + 90 * (level < 1 ? 1 : level);
    internal static int DigGuardianDmg(int level) => 10 + 2 * (level < 1 ? 1 : level);

    internal static int GuardCountNear(float x, float y, int baseCount = 3)
    {
      var extra = 0;
      var g = CreateGroup();
      GroupEnumUnitsInRange(g, x, y, SpawnDist, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (!AdventurerUtil.IsAlive(u) || !IsUnitType(u, UNIT_TYPE_HERO))
        {
          continue;
        }

        if (u == AdventurerState.Hero)
        {
          continue;
        }

        var pid = GetPlayerId(GetOwningPlayer(u));
        if (pid >= 0 && pid < 24)
        {
          extra++;
        }
      }

      DestroyGroup(g);
      return baseCount + extra;
    }

    internal static unit SpawnGuard(float x, float y, bool weak = false, bool sleep = false, int skinId = 0)
    {
      AdventurerConfig.EnsureIds();
      var lvl = HeroLevel();
      var hp = weak ? GuardHp(lvl) / 2 : GuardHp(lvl);
      var dmg = GuardDmg(lvl);
      return SpawnScaled(AdventurerConfig.InsurgentRaiderId, x, y, hp, dmg, sleep, skinId);
    }

    internal static unit SpawnCaptain(float x, float y, bool sleep = false, int skinId = 0)
    {
      AdventurerConfig.EnsureIds();
      var lvl = HeroLevel();
      return SpawnScaled(AdventurerConfig.InsurgentRaiderId, x, y, CaptainHp(lvl), CaptainDmg(lvl), sleep, skinId);
    }

    internal static unit SpawnDigGuardian(float x, float y)
    {
      AdventurerConfig.EnsureIds();
      var lvl = HeroLevel();
      return SpawnScaled(AdventurerConfig.GuardianUnitId, x, y, DigGuardianHp(lvl), DigGuardianDmg(lvl), true, 0);
    }

    internal static unit SpawnScaled(int typeId, float x, float y, int hp, int dmg, bool sleep, int skinId)
    {
      PushAwayFromHero(ref x, ref y);
      AdventurerUtil.FindWalkable(ref x, ref y);
      var u = AdventurerUtil.SpawnRoamer(typeId, x, y, 270f);
      if (u == null)
      {
        return null;
      }

      if (hp > 0)
      {
        BlzSetUnitMaxHP(u, hp);
        SetUnitState(u, UNIT_STATE_LIFE, hp);
      }

      if (dmg > 0)
      {
        BlzSetUnitBaseDamage(u, dmg, 0);
      }

      if (skinId != 0)
      {
        BlzSetUnitSkin(u, skinId);
      }

      if (sleep)
      {
        UnitAddSleep(u, true);
      }

      return u;
    }

    private static void PushAwayFromHero(ref float x, ref float y)
    {
      var hero = AdventurerUtil.ActiveUnit();
      if (!AdventurerUtil.IsAlive(hero))
      {
        return;
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      var d2 = AdventurerUtil.DistSq(hx, hy, x, y);
      if (d2 >= MinHeroDist * MinHeroDist)
      {
        return;
      }

      var ang = d2 > 1f ? Atan2(y - hy, x - hx) : GetRandomReal(0f, 6.283f);
      x = hx + MinHeroDist * Cos(ang);
      y = hy + MinHeroDist * Sin(ang);
    }
  }
}

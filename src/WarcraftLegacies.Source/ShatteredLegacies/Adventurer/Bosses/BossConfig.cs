namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses
{
  // 0.89.0: ALL boss tuning numbers as constants in ONE file.
  // Dial 1: war3mapMisc.txt Divine column. Dial 2: BossPower. Dial 3: WeakPointPct.
  internal static class BossConfig
  {
    internal const float BossPower = 1.0f;
    internal const float LocalModeHpFactor = 0.60f;   // 40% less HP in local mode (B 6.4)
    internal const float LocalModeAoeFactor = 0.50f;  // halved AoE damage in local mode

    // Tier I..IV (index 0..3)
    internal static int[] TierHp = { 20000, 32000, 50000, 75000 };
    internal static int[] TierAttack = { 90, 130, 180, 240 };
    internal static int[] TierGold = { 100, 150, 200, 300 };
    internal static int[] TierXp = { 800, 1200, 1600, 2000 };
    internal static float[] TierUnitAoePct = { 0.60f, 0.75f, 0.90f, 1.00f };
    internal static float[] TierHeroAoePct = { 0.20f, 0.25f, 0.30f, 0.35f };
    internal const int BossFavorReward = 2;

    // Telegraphs (T2, B 7.2)
    internal const float StandardCircleRadius = 350f;
    internal const float StandardCircleDelay = 2.0f;
    internal const int MaxTelegraphsPerArena = 12;

    // Break Bar & Weak Point (Section 7)
    internal const float NonBrannStunIcdSec = 5f;
    internal const float WeakPointDurationSec = 4.0f;
    internal const float BarStunDurationSec = 4.0f;
    internal const float WeakPointBrannPct = 0.04f;   // 4% of boss max HP on Brann's next shot
    internal const float WeakPointAllyBonus = 1.25f;  // +25% ally damage while Weak Point open
    internal const float BrannDeathBossHealPct = 0.25f;

    // Phase gates (B 7.2 rule 5)
    internal const float PhaseGate1Pct = 0.66f;
    internal const float PhaseGate2Pct = 0.33f;

    // Rotating beam (B 7.2 rule 6)
    internal const float BeamWindupSec = 2.0f;
    internal const float BeamDegPerSec = 36f;         // 10 s for a full 360 deg circle
    internal const float BeamDurationSec = 10.0f;
    internal const float BeamLength = 700f;
    internal const float BeamShortLength = 480f;      // arenas with half-size < 400
    internal const float BeamWidth = 120f;
    internal const float BeamTickSec = 0.10f;         // own WC3 timer (period < 0.25 s, AGENTS rule 6)
    internal const float BeamUnitDmgPct = 0.40f;
    internal const float BeamHeroDmgPct = 0.12f;
    internal const float BeamHeroFlatDmg = 50f;
    internal const float BeamHitCooldownSec = 1.0f;

    // Leash, reset & credit (B 7.2 rules 8 & 9)
    internal const float LeashSeconds = 12f;
    internal const float LeashHealPerSec = 0.04f;
    internal const float CreditDamageShare = 0.20f;
    internal const int CreditBarsBroken = 2;
    internal const int HelperGoldPerUnit = 5;
    internal const int HelperGoldCap = 100;

    // Stop 2 arenas (B Appendix C)
    internal const float B1X = 18044f;
    internal const float B1Y = -11204f;
    internal const float B1Half = 388f;

    internal const float B2StartX = 10304f;
    internal const float B2StartY = -16512f;
    internal const float B2DarkshireX = 12448f;
    internal const float B2DarkshireY = -15200f;
    internal const float B2GoldshireX = 10720f;
    internal const float B2GoldshireY = -13664f;

    internal const float B3X = 7996f;
    internal const float B3Y = -5572f;
    internal const float B3Half = 324f;
  }
}

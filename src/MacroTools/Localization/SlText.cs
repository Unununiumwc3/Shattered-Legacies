namespace MacroTools.Localization;

/// <summary>
/// [SL] (0.75.0) Shattered Legacies' own player-facing texts. The English text is the lookup key of the translations
/// (<c>Translations/ChineseTranslation.ShatteredLegacies.cs</c>), so the code that shows a text and its translation
/// use the same constant and can never drift apart. Show them through <see cref="Loc.Get(string)"/>.
/// </summary>
public static class SlText
{
  // game start (DisplayIntroText)
  public const string Title = "Azeroth Coop: Shattered Legacies";
  public const string IntroNotice = "Unofficial map based on Warcraft Legacies. Not the official version.";
  public const string IntroTurningPoints =
    "Losing your capital is not the end. When a turning point appears, choose your path in the Hourglass of Fate (top right).";
  public const string IntroNewPlayer =
    "New player? Open the Quest log (F9) to see your objectives and how Azeroth Coop: Shattered Legacies works.";

  // F9: the guide quest (InfoQuests)
  public const string GuideTitle = "How Azeroth Coop: Shattered Legacies works";
  public const string GuideHistory = "History in Azeroth Coop: Shattered Legacies can change.";
  public const string GuideFallbacks =
    "Fallbacks: when a faction loses its capital, it can fall back and return as a new faction.";
  public const string GuideBetrayals = "Betrayals: some factions can turn on their allies or leave their team.";
  public const string GuideHourglass =
    "Hourglass of Fate: turning points appear in the Hourglass (top right). When one becomes available, research it to take that path. Bots decide on their own.";
  public const string GuideDefeat =
    "Defeat: you only lose if you hold no Control Point for more than 5 turns. Losing your heroes does not defeat you.";
  public const string GuideBots = "Bots: bots take over empty slots and players who leave.";
  public const string GuideChronicle =
    "World Chronicle & chat: full story events are archived in the F9 World Chronicle. Type -questtext off (or -text off) for short 1-line screen banners, or open F9 Commands for all chat commands.";
  public const string GuideInDevelopment = "Many turning points are still in development.";

  // F9: credits (InfoQuests)
  public const string CreditsTitle = "Credits";
  public const string CreditsNotice =
    "Azeroth Coop: Shattered Legacies is an unofficial exploration/prototype based on Warcraft Legacies. It is not the official version and is not affiliated with the Warcraft Legacies team. It experiments with a graph-based bot system built with the help of LLMs.";
  public const string CreditsThanks = "The Warcraft Legacies team sends an enormous thank you to...";

  // hints (HintSetup)
  public const string HintFallbacks =
    "Losing your capital is not the end. Many factions fall back and return as a new faction.";
  public const string HintHourglass =
    "Turning points appear in the Hourglass of Fate (top right). Once one is available, research it to choose that path.";
  public const string HintDefeat =
    "You are only defeated if you hold no Control Point for more than 5 turns. One Control Point is enough to survive.";
  public const string HintLeavers = "When a player leaves, a bot takes over their faction.";
  public const string HintBotChoices = "Bots choose their turning points at random, so you can't predict what they will do.";
  public const string HintFork = "This map is an unofficial fork of Warcraft Legacies. You can find the original at {url}";
  public const string HintPatreon = "You can support the original Warcraft Legacies team on Patreon at {url}";

  // Scourge: Lord Marrowgar quest & lore announcement (0.88.3)
  public const string MarrowgarQuestTitle = "Distillation of the Fallen";
  public const string MarrowgarQuestFlavour =
    "Every fallen soldier claimed by the Scourge feeds the necromantic forges of Icecrown. When the crowns of the north lie in ruins, the Lich King will bind their shattered bones into a colossal guardian: Lord Marrowgar.";
  public const string MarrowgarQuestRewardDesc =
    "Awaken Lord Marrowgar (level 5) beside Icecrown Citadel and unlock his revival at the Altar of Darkness";
  public const string MarrowgarQuestRewardFlavour =
    "Dalaran, Lordaeron and Quel'Thalas have fallen. From the shattered remains of their soldiers the Lich King raises Lord Marrowgar -- the living distillation of every life the Scourge has claimed.";
  public const string MarrowgarAnnounce =
    "|cff66ccffLord Marrowgar rises at Icecrown Citadel!|r Forged from the bones of three fallen kingdoms, the Scourge's colossal guardian marches to war.";
  public const string MarrowgarLichKing = "Arthas rules as the Lich King";
  public const string CapitalHasFallen = "{target} has fallen, or its people have fled";

  // Fel Horde: Demon Gates by quest (0.88.3, N93)
  public const string DemonGatesPortalReward =
    ". The three Demon Gates of Outland wake and summon demons. Holding Nethergarde Keep, holding Deadwind Pass and destroying Stormwind Keep each upgrade one of them for free";
  public const string DemonGatesStormwindReward = ". The last Demon Gate of Outland is upgraded";
  public const string DemonGateWakes = "the gate wakes and begins to summon demons.";
  public const string DemonGateGrows = "the gate has grown stronger. Its demon can be changed at your Hourglass of Fate.";
  public const string DemonGateChanges = "the gate answers to another demon now. The next change is possible in 3 minutes.";
}

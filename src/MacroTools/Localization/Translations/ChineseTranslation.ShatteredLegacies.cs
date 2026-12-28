namespace MacroTools.Localization.Translations;

/// <summary>
/// [SL] (0.75.0) Simplified Chinese for Shattered Legacies' own texts (<see cref="SlText"/>). WL's entries are in
/// ChineseTranslation.cs (from WL 5.0.4); this file only adds the fork's. Terms as in WL's table: 都城 (capital),
/// 控制点 (Control Point), 回合 (turn), 任务（F9）.
/// </summary>
internal sealed partial class ChineseTranslation
{
  private void AddShatteredLegacies()
  {
    Add(SlText.Title, "Azeroth Coop: Shattered Legacies：破碎的传承");
    Add(SlText.IntroNotice, "基于 Warcraft Legacies 的非官方地图，并非官方版本。");
    Add(SlText.IntroTurningPoints, "失去都城并不意味着终结。当转折点出现时，请在命运沙漏（Hourglass of Fate，右上角）中选择你的道路。");
    Add(SlText.IntroNewPlayer, "新玩家？打开任务日志（F9），查看你的目标以及 Azeroth Coop: Shattered Legacies 的玩法。");

    Add(SlText.GuideTitle, "Azeroth Coop: Shattered Legacies 玩法说明");
    Add(SlText.GuideHistory, "在 Azeroth Coop: Shattered Legacies 中，历史是可以改变的。");
    Add(SlText.GuideFallbacks, "退守：阵营失去都城后，可以退守并以新的阵营身份回归。");
    Add(SlText.GuideBetrayals, "背叛：部分阵营可以倒戈攻击盟友，或脱离所在的队伍。");
    Add(SlText.GuideHourglass, "命运沙漏：转折点会出现在命运沙漏中（右上角）。当某个转折点可用时，研究它即可走上这条道路。机器人会自行决定。");
    Add(SlText.GuideDefeat, "失败：只有当你超过 5 个回合未控制任何控制点时才会失败。失去英雄不会导致你失败。");
    Add(SlText.GuideBots, "机器人：机器人会接管空位以及离开游戏的玩家。");
    Add(SlText.GuideChronicle, "世界编年史与聊天：所有重大剧情均记录在 F9《World Chronicle》中。输入 -questtext off（或 -text off）可将屏幕横幅精简为单行提示，打开 F9《Commands》查看全部聊天指令。");
    Add(SlText.GuideInDevelopment, "许多转折点仍在开发中。");

    Add(SlText.CreditsTitle, "致谢");
    Add(SlText.CreditsNotice, "Azeroth Coop: Shattered Legacies 是基于 Warcraft Legacies 的非官方探索版／原型。它并非官方版本，也与 Warcraft Legacies 团队无关。本地图尝试借助大语言模型（LLM）构建一套基于图结构的机器人系统。");
    Add(SlText.CreditsThanks, "Warcraft Legacies 团队衷心感谢……");

    Add(SlText.HintFallbacks, "失去都城并不意味着终结。许多阵营会退守，并以新的阵营身份回归。");
    Add(SlText.HintHourglass, "转折点会出现在命运沙漏中（右上角）。一旦某个转折点可用，研究它即可选择这条道路。");
    Add(SlText.HintDefeat, "只有当你超过 5 个回合未控制任何控制点时才会被击败。只要拥有一个控制点就能存活。");
    Add(SlText.HintLeavers, "当有玩家离开时，机器人会接管其阵营。");
    Add(SlText.HintBotChoices, "机器人会随机选择转折点，所以你无法预测它们的行动。");
    Add(SlText.HintFork, "本地图是 Warcraft Legacies 的非官方分支。原版地图请访问 {url}");
    Add(SlText.HintPatreon, "你可以在 Patreon 上支持 Warcraft Legacies 原作团队：{url}");

    Add(SlText.MarrowgarQuestTitle, "亡者凝骨");
    Add(SlText.MarrowgarQuestFlavour, "天灾军团收割的每一名阵亡士兵都在滋养冰冠堡垒的通灵熔炉。当北方诸国的王冠尽成废墟，巫妖王便会将他们破碎的骸骨铸成巍峨的守护者：玛洛加尔领主。");
    Add(SlText.MarrowgarQuestRewardDesc, "在冰冠堡垒旁唤醒玛洛加尔领主（5 级），并解锁其在黑暗祭坛的复活");
    Add(SlText.MarrowgarQuestRewardFlavour, "达拉然、洛丹伦与奎尔萨拉斯均已陷落。巫妖王自其将士的残骸中唤起了玛洛加尔领主——天灾军团所收割的一切亡魂与白骨的化身。");
    Add(SlText.MarrowgarAnnounce, "|cff66ccff玛洛加尔领主在冰冠堡垒苏醒！|r由三个陷落王国的骸骨铸就，天灾军团的巨型守护者踏上战场。");
    Add(SlText.MarrowgarLichKing, "阿尔萨斯以巫妖王之身统治");
    Add(SlText.CapitalHasFallen, "{target} 已陷落，或其人民已逃亡");
    Add(SlText.DemonGatesPortalReward, "。外域的三座恶魔之门苏醒并开始召唤恶魔。控制守望堡、控制逆风小径、摧毁暴风城要塞，各会免费升级其中一座");
    Add(SlText.DemonGatesStormwindReward, "。外域最后一座恶魔之门获得升级");
    Add(SlText.DemonGateWakes, "传送门已苏醒，开始召唤恶魔。");
    Add(SlText.DemonGateGrows, "传送门变得更加强大。可在命运沙漏处更换其召唤的恶魔。");
    Add(SlText.DemonGateChanges, "传送门现在召唤另一种恶魔。3 分钟后可再次更换。");
  }
}

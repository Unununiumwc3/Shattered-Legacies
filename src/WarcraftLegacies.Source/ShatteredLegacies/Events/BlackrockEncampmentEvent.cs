using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.PreplacedWidgets;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Shared;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.83.0 (N23, 2026-12-12 decision): Alterac's Blackrock Encampment (o02H) keeps QuestCunningPlan's hiding untouched
  /// and becomes capturable ONLY once the Burning Legion has held it at least once.
  ///   - First Orcish Horde capture: unlocks and spawns Orgrim Doomhammer (OZd0, mountless Thrall model).
  ///   - First Fel Horde capture: grants Blackrock Unification (R03C) and spawns Rend if not already alive.
  /// </summary>
  internal static class BlackrockEncampmentEvent
  {
    private const float SpawnX = 11136f;
    private const float SpawnY = 6400f;

    private static Capital _encampment;
    private static bool _legionHeldOnce;
    private static bool _orcClaimed;
    private static bool _felClaimed;
    private static QuestData _orcQuest;
    private static QuestData _felQuest;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        PauseTimer(t);
        DestroyTimer(t);
        AiApi.Safe("blackrock encampment setup", Init);
      });
    }

    private static void Init()
    {
      if (!AllPreplacedWidgets.Units.TryGetAll(UNIT_O02H_BLACKROCK_ENCAMPMENT_LEGION_ALTERAC, out var all)
          || all.Count == 0)
      {
        return;
      }

      var camp = all[0];
      _encampment = new Capital
      {
        Unit = camp,
        Capturable = false, // 2026-12-12 decision: capturable only after Legion has held it
      };
      CapitalManager.Register(_encampment);
      _encampment.ChangedOwner += OnChangedOwner;

      if (FactionManager.TryGetFactionByName("Orcish Horde", out var orc))
      {
        _orcQuest = orc.AddQuest(new QuestEncampmentNotice("Warchief's Encampment",
          "Once the Burning Legion reveals the Blackrock Encampment in Alterac, capture it to rally Orgrim Doomhammer "
          + "to the Orcish Horde.",
          "Orgrim Doomhammer joins the Orcish Horde (revivable at the Altar of Storms)"));
      }

      if (FactionManager.TryGetFactionByName("Fel Horde", out var fel))
      {
        _felQuest = fel.AddQuest(new QuestEncampmentNotice("Reclaim Alterac's Blackrock",
          "Once the Burning Legion reveals the Blackrock Encampment in Alterac, capture it to claim Blackrock "
          + "Unification and rally Rend Blackhand to the Fel Horde.",
          "Unlocks Blackrock Unification (R03C) and rallies Rend Blackhand if he is not already alive"));
      }
    }

    private static void OnChangedOwner(LegendChangeOwnerEventArgs args)
    {
      var u = _encampment?.Unit;
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return;
      }

      var owner = GetOwningPlayer(u);
      var fac = owner.GetPlayerData().Faction;
      if (fac == null)
      {
        return;
      }

      // First time Legion takes it (via QuestCunningPlan): open for capture permanently!
      if (!_legionHeldOnce)
      {
        if (fac.Name == "Legion")
        {
          _legionHeldOnce = true;
          _encampment.Capturable = true;
          AiApi.LogPin("Blackrock Encampment: held by Legion -> now capturable by all factions");
        }

        return;
      }

      if (fac.Name == "Orcish Horde" && !_orcClaimed)
      {
        _orcClaimed = true;
        fac.ModObjectLimit(Objects0840.OrgrimDoomhammer, 1);
        var orgrim = CreateUnit(owner, Objects0840.OrgrimDoomhammer, SpawnX, SpawnY, 270f);
        SetHeroLevel(orgrim, 6, false);
        DestroyEffect(AddSpecialEffectTarget("Abilities\\Spells\\Orc\\FeralSpirit\\feralspiritdone.mdl", orgrim, "origin"));
        if (_orcQuest != null && _orcQuest.Progress == QuestProgress.Incomplete)
        {
          _orcQuest.Progress = QuestProgress.Complete;
        }

        for (var i = 0; i < 24; i++)
        {
          DisplayTimedTextToPlayer(Player(i), 0, 0, 18f,
            "|cffff6600Orgrim Doomhammer answers the Orcish Horde!|r With the Blackrock Encampment reclaimed in Alterac, the Warchief of the Old Horde returns to battle.");
        }

        AiApi.LogPin("Blackrock Encampment: Orcish Horde captured -> Orgrim Doomhammer spawned");
      }
      else if (fac.Name == "Fel Horde" && !_felClaimed)
      {
        _felClaimed = true;
        if (GetPlayerTechCount(owner, UPGRADE_R03C_QUEST_COMPLETED_BLACKROCK_UNIFICATION, true) == 0)
        {
          SetPlayerTechResearched(owner, UPGRADE_R03C_QUEST_COMPLETED_BLACKROCK_UNIFICATION, 1);
        }

        var rend = AllLegends.FelHorde.Rend;
        if (rend.Unit == null || !rend.Unit.Alive)
        {
          rend.ForceCreate(owner, new Point(SpawnX, SpawnY), 270f);
        }

        if (_felQuest != null && _felQuest.Progress == QuestProgress.Incomplete)
        {
          _felQuest.Progress = QuestProgress.Complete;
        }

        for (var i = 0; i < 24; i++)
        {
          DisplayTimedTextToPlayer(Player(i), 0, 0, 18f,
            "|cffff3300The Fel Horde seizes the Blackrock Encampment!|r Rend Blackhand's Blackrock clan rallies in Alterac.");
        }

        AiApi.LogPin("Blackrock Encampment: Fel Horde captured -> R03C & Rend granted");
      }
    }

    private sealed class QuestEncampmentNotice : QuestData
    {
      private readonly string _reward;

      internal QuestEncampmentNotice(string title, string flavour, string reward)
        : base(title, flavour, @"ReplaceableTextures\CommandButtons\BTNTheDoomhammer.blp")
      {
        _reward = reward;
        AddObjective(new ObjectiveEncampmentMarker());
      }

      protected override string RewardDescription => _reward;

      private sealed class ObjectiveEncampmentMarker : Objective
      {
        internal ObjectiveEncampmentMarker()
        {
          SetDescription("Capture the Blackrock Encampment in Alterac (after the Legion has claimed it)");
          Position = new Point(SpawnX, SpawnY);
          DisplaysPosition = true;
        }
      }
    }
  }
}

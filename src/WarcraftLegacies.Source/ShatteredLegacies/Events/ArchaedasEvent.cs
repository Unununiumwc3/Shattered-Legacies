using MacroTools.Factions;
using MacroTools.Legends;
using MacroTools.Quests;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.Objectives;
using WCSharp.Shared.Data;

namespace WarcraftLegacies.Source.ShatteredLegacies.Events
{
  /// <summary>
  /// 0.87.0 (N48 Archaedas): Ironforge quest "The Discs of Norgannon" at Uldaman (Northern Badlands, n02M).
  /// Places the Discs of Norgannon shrine (nZa9) at verified walkable (17400, -9216) beside n02M. Bringing an
  /// Ironforge hero to channel at the shrine for 5 seconds awakens Archaedas (HZa2) to fight for Ironforge.
  /// </summary>
  internal static class ArchaedasEvent
  {
    internal static readonly int ArchaedasId = FourCC("HZa2");
    internal static readonly int ShrineId = FourCC("nZa9");

    // Verified map_query.py area +-128 walkable=True, right beside Northern Badlands CP n02M (16960, -9216)
    internal const float ShrineX = 17400f;
    internal const float ShrineY = -9216f;

    private static unit? _shrine;

    internal static void Setup()
    {
      var t = CreateTimer();
      TimerStart(t, 1.5f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("archaedas setup", Start);
      });
    }

    private static void Start()
    {
      _shrine = CreateUnit(Player(PLAYER_NEUTRAL_PASSIVE), ShrineId, ShrineX, ShrineY, 270f);
      SetUnitInvulnerable(_shrine, true);

      if (FactionManager.TryGetFactionByName("Ironforge", out var ironforge))
      {
        ironforge.SetObjectLimit(ArchaedasId, 0);
        ironforge.AddQuest(new QuestDiscsOfNorgannon());
      }
    }

    private sealed class QuestDiscsOfNorgannon : QuestData
    {
      internal QuestDiscsOfNorgannon() : base("The Discs of Norgannon",
        "Deep beneath Uldaman in the Northern Badlands lie the Discs of Norgannon and the slumbering titan keeper "
        + "Archaedas. Bring an Ironforge hero to the Discs shrine east of Uldaman and awaken the Ancient Stone Watcher "
        + "to aid the dwarves against the Old Gods.",
        @"ReplaceableTextures\CommandButtons\BTNGolemStormBolt.blp")
      {
        AddObjective(new ObjectiveAwakenArchaedas());
      }

      public override string RewardFlavour =>
        "Stone groans and cracks across Uldaman as Archaedas rises, recognizing the dwarves as the earthen's true heirs.";

      protected override string RewardDescription =>
        "Awaken the titan hero Archaedas (level 5) at Uldaman and unlock his revival at the Altar of Fortitude";

      protected override void OnComplete(Faction completingFaction)
      {
        var p = completingFaction.Player;
        if (p == null)
        {
          return;
        }

        completingFaction.SetObjectLimit(ArchaedasId, 1);
        var arch = CreateUnit(p, ArchaedasId, ShrineX, ShrineY - 128f, 270f);
        SetHeroLevel(arch, 5, false);
        DestroyEffect(AddSpecialEffect("Abilities\\Spells\\Orc\\WarStomp\\WarStompCaster.mdl", ShrineX, ShrineY));
        PingMinimap(ShrineX, ShrineY, 5f);
        for (var i = 0; i < 24; i++)
        {
          DisplayTimedTextToPlayer(Player(i), 0, 0, 15f,
            "|cffffcc00Archaedas awakens at Uldaman!|r The Ancient Stone Watcher joins Ironforge against the Old Gods.");
        }

        AiApi.LogPin("Archaedas: awakened for Ironforge P" + I2S(GetPlayerId(p)));
      }
    }

    private sealed class ObjectiveAwakenArchaedas : Objective, IObjectiveVisit
    {
      private const int ChannelSeconds = 5;
      private readonly rect _rect;
      private int _held;
      private effect? _fx;
      private lightning? _beam;
      private texttag? _tag;
      private AiRepeat? _poll;

      public rect VisitRect => _rect;
      public Legend? VisitLegend => null;
      public int VisitUnitType => 0;
      public int VisitMinLevel => 0;
      public bool VisitHeroOnly => true;

      internal ObjectiveAwakenArchaedas()
      {
        _rect = Rect(ShrineX - 240f, ShrineY - 240f, ShrineX + 240f, ShrineY + 240f);
        SetDescription("Bring an Ironforge hero to the Discs of Norgannon shrine at Uldaman (0/5 s)");
        Position = new Point(ShrineX, ShrineY);
        DisplaysPosition = true;
      }

      public override void OnAdd(Faction faction)
      {
        _poll = AiApi.Every("archaedas shrine", 1f, () => Tick(faction));
      }

      private void ClearVisuals()
      {
        if (_fx != null)
        {
          DestroyEffect(_fx);
          _fx = null;
        }

        if (_beam != null)
        {
          DestroyLightning(_beam);
          _beam = null;
        }

        if (_tag != null)
        {
          DestroyTextTag(_tag);
          _tag = null;
        }
      }

      private void Tick(Faction faction)
      {
        var p = faction.Player;
        if (Progress == QuestProgress.Complete || p == null)
        {
          ClearVisuals();
          _poll?.Stop();
          _poll = null;
          return;
        }

        var hero = FindHeroNear(p);
        if (hero == null)
        {
          if (_held > 0)
          {
            _held = 0;
            SetDescription("Bring an Ironforge hero to the Discs of Norgannon shrine at Uldaman (0/5 s)");
          }

          ClearVisuals();
          return;
        }

        _held++;
        var ux = GetUnitX(hero);
        var uy = GetUnitY(hero);
        if (_fx == null)
        {
          _fx = AddSpecialEffectTarget("Abilities\\Spells\\Human\\MassTeleport\\MassTeleportTarget.mdl", hero, "origin");
          _beam = AddLightningEx("CLPB", true, ux, uy, 80f, ShrineX, ShrineY, 150f);
          SetUnitAnimation(hero, "channel");
        }
        else if (_beam != null)
        {
          MoveLightningEx(_beam, true, ux, uy, 80f, ShrineX, ShrineY, 150f);
        }

        if (_tag == null)
        {
          _tag = CreateTextTag();
          SetTextTagPermanent(_tag, true);
        }

        var rem = ChannelSeconds - _held;
        SetTextTagText(_tag, "|cffffcc00Awakening Archaedas: " + I2S(rem > 0 ? rem : 0) + "s|r", 0.024f);
        SetTextTagPos(_tag, ShrineX - 90f, ShrineY, 140f);
        SetDescription("Bring an Ironforge hero to the Discs of Norgannon shrine at Uldaman ({n}/5 s)", ("{n}", I2S(_held)));

        if (_held >= ChannelSeconds)
        {
          ClearVisuals();
          Progress = QuestProgress.Complete;
          _poll?.Stop();
          _poll = null;
        }
      }

      private static unit? FindHeroNear(player p)
      {
        var g = CreateGroup();
        GroupEnumUnitsInRange(g, ShrineX, ShrineY, 380f, null);
        unit? found = null;
        unit u;
        while ((u = FirstOfGroup(g)) != null)
        {
          GroupRemoveUnit(g, u);
          if (GetOwningPlayer(u) == p && IsUnitType(u, UNIT_TYPE_HERO) && !IsUnitIllusion(u)
              && GetUnitState(u, UNIT_STATE_LIFE) > 0.405f)
          {
            found = u;
            break;
          }
        }

        DestroyGroup(g);
        return found;
      }
    }
  }
}

using System;
using System.Collections.Generic;
using MacroTools.Factions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Forsaken;

namespace WarcraftLegacies.Source.ShatteredLegacies.Terrain
{
  /// <summary>
  /// 0.85.3 (maintainer N82): yellow labels on the ground for the dungeons and the passages of the layout -- at every
  /// way in ("Nazjatar", "Nerubian Tunnels", "Un'Goro Crater" ...) and at every way out inside a dungeon, named after
  /// where it leads ("Northrend" inside Azjol-Nerub). A way that is shut reads "Name" + a line "(Closed)", which goes
  /// when it opens. Text tags (fixed budget: about 25 of WC3's 100 per player); polled every 2 s, re-written only when
  /// the text changes. A gate that does not exist yet (Deepholm's rift before the ritual) gets its label when it does.
  /// </summary>
  internal static class AreaLabels
  {
    private const float Size = 0.028f;      // TextTagSize2Height(12)
    private const float Height = 40f;
    private const float Poll = 2f;

    // where a label stands: a fixed spot, a dungeon's entrance unit (once placed) or a dungeon's inner gate
    private const int AtSpot = 0;
    private const int AtEntrance = 1;
    private const int AtGate = 2;

    // (no Func<float> here: CSharp.lua mixes up delegates whose signature is a prefix of another -- LESSONS)
    private sealed class Label
    {
      internal readonly string Name;
      internal readonly int Where;
      internal readonly float SpotX;
      internal readonly float SpotY;
      internal readonly Func<Instance?>? Dungeon;
      internal readonly Func<bool> Open;
      internal readonly Func<bool>? Visible;
      internal texttag? Tag;
      internal string Shown = "";

      internal Label(string name, int where, float x, float y, Func<Instance?>? dungeon, Func<bool> open,
        Func<bool>? visible = null)
      {
        Name = name;
        Where = where;
        SpotX = x;
        SpotY = y;
        Dungeon = dungeon;
        Open = open;
        Visible = visible;
      }
    }

    private static readonly List<Label> Labels = new();
    private static bool _started;

    internal static void Setup()
    {
      if (_started)
      {
        return;
      }

      _started = true;
      // after the dungeons are built (VoidDungeons.Build runs at 1 s)
      var t = CreateTimer();
      TimerStart(t, 3f, false, () =>
      {
        DestroyTimer(t);
        AiApi.Safe("area labels", Build);
      });
    }

    private static void Fixed(string name, float x, float y, Func<bool> open, Func<bool>? visible = null) =>
      Labels.Add(new Label(name, AtSpot, x, y, null, open, visible));

    // a dungeon: its way in (the entrance unit, once placed) and its way out inside (the inner gate)
    private static void Dungeon(Func<Instance?> dungeon, string inside, string outside)
    {
      Func<bool> open = () => dungeon()?.IsOpen == true;
      Labels.Add(new Label(inside, AtEntrance, 0f, 0f, dungeon, open));
      Labels.Add(new Label(outside, AtGate, 0f, 0f, dungeon, open));
    }

    // false while the label has no place yet (a dungeon not built, an entrance not placed)
    private static bool Place(Label label, out float x, out float y)
    {
      x = label.SpotX;
      y = label.SpotY;
      if (label.Where == AtSpot)
      {
        return true;
      }

      var dungeon = label.Dungeon?.Invoke();
      if (dungeon == null)
      {
        return false;
      }

      if (label.Where == AtGate)
      {
        x = dungeon.GateX;
        y = dungeon.GateY + 140f;
        return true;
      }

      var entrance = dungeon.Entrance;
      if (entrance == null || GetUnitTypeId(entrance) == 0)
      {
        return false;
      }

      x = GetUnitX(entrance);
      y = GetUnitY(entrance) + 140f;
      return true;
    }

    private static void Build()
    {
      Dungeon(() => VoidDungeons.Nazjatar, "Nazjatar", "Zin-Azshari");
      Dungeon(() => VoidDungeons.Shadowforge, "Shadowforge City", "Ironforge");
      Dungeon(() => VoidDungeons.Deadmines, "The Deadmines", "Westfall");
      Dungeon(() => VoidDungeons.Timbermaw, "Timbermaw Hold", "Mount Hyjal");
      Dungeon(() => VoidDungeons.Deepholm, "Deepholm", "Twilight Highlands");
      Dungeon(() => VoidDungeons.AzjolNerub, "Azjol-Nerub", "Northrend");
      Dungeon(() => VoidDungeons.WailingCaverns, "Wailing Caverns", "Durotar");
      Fixed("Azjol-Nerub", -5547f, 23940f, () => true);   // AzjolNerubSeat: the Icecrown door
      Fixed("Icecrown", -19923f, -28830f, () => true);

      // the Nerubian Tunnels: open from Ahn'Qiraj (Kith'ix's Delve) since 0.85.2; sealed on to the Gilded Gate and
      // at their mouth into Azjol-Nerub until "The Sundered Tunnels" (Seals.cs)
      Fixed("Nerubian Tunnels", -24576f, -18100f, () => true);
      Fixed("The Gilded Gate", -25112f, -25850f, () => !Seals.IsClosed(Seals.NerubianTunnels));
      Fixed("Nerubian Tunnels", -23800f, -31264f, () => !Seals.IsClosed(Seals.NerubianTunnels));
      Fixed("Ny'alotha", -24064f, -3950f, () => !Seals.IsClosed(Seals.Nyalotha));

      // the layout's passages (0.85.1, 0.86.0 N85 west pass)
      Fixed("Un'Goro Crater", -13760f, -13200f, () => UngoroCrater.IsOpen);
      Fixed("Un'Goro West Pass", -14895f, -13580f, () => UngoroCrater.IsOpen);
      Fixed("Uldum", -12280f, -16470f, () => UldumVeil.IsOpen);
      Fixed("Aqir Tunnel", AqirTunnel.WestX, AqirTunnel.WestY + 200f, () => true);
      Fixed("Aqir Tunnel", AqirTunnel.EastX, AqirTunnel.EastY + 200f, () => true);

      // 0.89.2 (N87): Argus exit point and Legion Teleporter labels (hidden once summoned and teleporter removed)
      Func<bool> argusOpen = () =>
      {
        if (!FactionManager.TryGetFactionByName("Legion", out var leg))
        {
          return false;
        }

        var lp = leg.Player;
        return lp != null && GetPlayerTechCount(lp, UPGRADE_R055_QUEST_COMPLETED_ARGUS, true) > 0;
      };
      Func<bool> argusTeleporterExists = () => !AiApi.LegionSummoned();
      Fixed("Portal to Azeroth", 22952f, -29964f, argusOpen, argusTeleporterExists);
      Fixed("Legion Teleporter", 23072f, -29344f + 160f, argusOpen, argusTeleporterExists);

      // 0.89.5: Brann's Void Quest Arena & Undercity Sewer Vent labels (visible in every game)
      Fixed("Explorer's Vault", BrannArena.CenterX, BrannArena.CenterY, () => true);
      Fixed("Undercity Sewers", RatInfestationContract.SewerOuterX, RatInfestationContract.SewerOuterY + 140f,
        () => AdventurerState.IsHuman || (ForsakenUndercity.Square != null && ForsakenUndercity.Square.IsOpen));

      Refresh();
      AiApi.Every("area labels", Poll, Refresh);
    }

    private static void Refresh()
    {
      foreach (var label in Labels)
      {
        if (label.Visible != null && !label.Visible())
        {
          if (label.Tag != null)
          {
            SetTextTagVisibility(label.Tag, false);
          }

          continue;
        }

        if (!Place(label, out var x, out var y))
        {
          continue;
        }

        var text = label.Open() ? label.Name : label.Name + "\n(Closed)";
        var tag = label.Tag;
        if (tag == null)
        {
          tag = CreateTextTag();
          SetTextTagColor(tag, 255, 204, 0, 255);
          SetTextTagPermanent(tag, true);
          SetTextTagVisibility(tag, true);
          label.Tag = tag;
        }
        else
        {
          SetTextTagVisibility(tag, true);
        }

        SetTextTagPos(tag, x, y, Height); // an entrance can move (Instance.MoveEntrance)
        if (text != label.Shown)
        {
          SetTextTagText(tag, text, Size);
          label.Shown = text;
        }
      }
    }
  }
}

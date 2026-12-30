using System.Collections.Generic;
using MacroTools.Extensions;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core.Effects;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Core
{
  // 0.63, a building block (maintainer): a VASSAL faction belongs to the team of whoever holds its SEAT (a CP). First
  // user: the Ashtongue (seat: the Black Temple's CP). Later: evil factions that are conquered instead of defeated.
  // - whenever the seat passes to a player P (not the vassal itself, not a neutral) whose team is not the vassal's, the
  //   vassal joins P's WHOLE team; the old team's alliances are removed (WL's teams only add alliances --
  //   SplitFaction.UnallyOutsideTeam), the scoreboard follows the team;
  // - anti-abuse: the vassal taking its seat itself changes nothing (it stays with its team); a later conquest by
  //   another player switches it again;
  // - the start: Register(vassal, seat, overlord) -- the overlord's team (the Ashtongue: who destroyed the Black
  //   Temple), or a team of its own when there is none.
  // Checked every 2 s (a CP has no event of its own here).
  // 0.90.2: zero-CP elimination was removed; every fallback stays in play and switches sides when its seat is conquered.
  internal static class Conquest
  {
    internal static List<player> Vassals = new();
    internal static List<int> Seats = new();
    // 0.88.0: a seat that is not a CP -- who holds it, asked every check (Jaina's Sanctum, the Broodmother, the Claw of
    // Ursoc: Core/Effects/CaptureSeat); null for a CP seat
    // Include the vassal in the callback signature. CSharp.lua caches Func<player> at the same key prefix as Action<player>.
    internal static List<System.Func<player, player>> SeatHolders = new();
    internal static List<player> Holders = new(); // per vassal: who held the seat at the last check
    // 0.83.0 (N22): true while waiting for the first foreign capture (keepTeam=true); cleared once conquered so the
    // vassal subsequently follows its overlord whenever the overlord moves to a new team (e.g. Accords)
    internal static List<bool> WaitForCapture = new();
    // 0.87.0: a vassal's own line when its seat is taken (Gilneas' mercy text); none = the plain "now serve" line
    internal static Dictionary<player, string> ConquestTexts = new();
    // 0.84.0 (N66): track alignment per vassal so roster swaps fire ONLY when good <-> evil flips.
    internal static List<bool> LastEvil = new();
    internal sealed class AlignmentEvent
    {
      internal int Seq;
      internal player Vassal;
      internal bool Evil;
    }

    // 0.89.4: single payload class so CSharp.lua never collides with WCSharp's Func<int> delegate prefix.
    internal static Dictionary<player, System.Action<AlignmentEvent>> AlignmentHandlers = new();
    internal static int AlignmentSeq;
    internal static bool Running;

    // 0.84.0 (N67/N73): true when p is a registered vassal already conquered by a foreign master.
    internal static bool IsVassal(player p)
    {
      var i = Vassals.IndexOf(p);
      return i >= 0 && !WaitForCapture[i];
    }

    internal static bool HasRegistration(player p) => Vassals.IndexOf(p) >= 0;

    internal static int SeatOf(player p)
    {
      var i = Vassals.IndexOf(p);
      return i >= 0 ? Seats[i] : 0;
    }

    internal static void OnAlignmentChanged(player vassal, System.Action<AlignmentEvent> handler, bool fireIfEvilNow = true)
    {
      AlignmentHandlers[vassal] = handler;
      var i = Vassals.IndexOf(vassal);
      var evil = Alignment.IsEvil(vassal);
      if (i >= 0)
      {
        LastEvil[i] = evil;
      }

      if (fireIfEvilNow && evil)
      {
        AlignmentSeq++;
        handler(new AlignmentEvent { Seq = AlignmentSeq, Vassal = vassal, Evil = true });
      }
    }

    // 0.81.0: keepTeam -- the vassal stays in its team now; only a LATER conquest of its seat moves it (Kezan)
    internal static void Register(player vassal, int seatCp, player overlord,
      bool keepTeam = false, string conquestText = null)
    {
      if (Vassals.IndexOf(vassal) >= 0)
      {
        Release(vassal); // 0.88.0: replace previous standing/fallback seat cleanly so no player has duplicate seats
      }

      if (conquestText != null)
      {
        ConquestTexts[vassal] = conquestText;
      }

      Vassals.Add(vassal);
      Seats.Add(seatCp);
      SeatHolders.Add(null);
      var cp = AiApi.SafeCp(seatCp);
      Holders.Add(cp != null && cp.Unit != null ? GetOwningPlayer(cp.Unit) : null);
      WaitForCapture.Add(keepTeam);
      LastEvil.Add(Alignment.IsEvil(vassal));
      Start(vassal, overlord, keepTeam);
      SyncAlignment(Vassals.Count - 1);
    }

    // 0.88.0 / 0.88.1: the seat is whatever holder(vassal) says (a captured unit, an artifact's carrier); optional seatCpHint lets FactionSurvival know its CP
    internal static void Register(player vassal, System.Func<player, player> holder, player overlord,
      bool keepTeam = false, string conquestText = null, int seatCpHint = 0)
    {
      if (Vassals.IndexOf(vassal) >= 0)
      {
        Release(vassal);
      }

      if (conquestText != null)
      {
        ConquestTexts[vassal] = conquestText;
      }

      Vassals.Add(vassal);
      Seats.Add(seatCpHint);
      SeatHolders.Add(holder);
      Holders.Add(holder(vassal));
      WaitForCapture.Add(keepTeam);
      LastEvil.Add(Alignment.IsEvil(vassal));
      Start(vassal, overlord, keepTeam);
      SyncAlignment(Vassals.Count - 1);
    }

    // 0.88.0: a vassal that is its own master again (the Furbolgs while the Claw is theirs): no seat any more
    internal static void Release(player vassal)
    {
      var i = Vassals.IndexOf(vassal);
      if (i < 0)
      {
        return;
      }

      Vassals.RemoveAt(i);
      Seats.RemoveAt(i);
      SeatHolders.RemoveAt(i);
      Holders.RemoveAt(i);
      WaitForCapture.RemoveAt(i);
      LastEvil.RemoveAt(i);
      AlignmentHandlers.Remove(vassal);
    }

    private static void Start(player vassal, player overlord, bool keepTeam)
    {
      if (keepTeam)
      {
        // stays where it is
      }
      else if (overlord != null && GetPlayerId(overlord) < 24 && overlord != vassal)
      {
        Join(vassal, overlord);
      }
      else
      {
        vassal.GetPlayerData().Faction?.Unally(); // a team of its own
        SplitFaction.UnallyOutsideTeam(vassal);
      }

      if (!Running)
      {
        Running = true;
        AiApi.Every("conquest", 2f, Check);
      }
    }

    private static void Check()
    {
      for (var i = 0; i < Vassals.Count; i++)
      {
        player holder;
        if (SeatHolders[i] != null)
        {
          holder = SeatHolders[i](Vassals[i]);
        }
        else
        {
          var cp = AiApi.SafeCp(Seats[i]);
          holder = cp != null && cp.Unit != null ? GetOwningPlayer(cp.Unit) : null;
        }

        var vassal = Vassals[i];
        var changed = holder != Holders[i];
        if (changed)
        {
          Holders[i] = holder;
        }

        if (holder == null || holder == vassal || GetPlayerId(holder) >= 24)
        {
          continue; // its own conquest (anti-abuse), or a neutral: nothing changes
        }

        if (WaitForCapture[i])
        {
          if (!changed || holder.GetPlayerData().Team == vassal.GetPlayerData().Team)
          {
            continue; // keepTeam=true: stay on initial team until a FOREIGN team captures the seat
          }

          WaitForCapture[i] = false;
        }

        // 0.83.0 (N22): also follow an existing overlord when that overlord moves to a new team (e.g. Kaldorei Accord / Horde)
        if (holder.GetPlayerData().Team != vassal.GetPlayerData().Team)
        {
          var announced = false;
          if (changed && ConquestTexts.TryGetValue(vassal, out var text) && !string.IsNullOrEmpty(text))
          {
            Announcer.Story(text);
            announced = true;
          }

          Join(vassal, holder, announce: !announced);
        }

        // 0.84.0 (N66): also detect alignment flips caused by overlord team changes (Accords, Temptations, Great Alliance).
        SyncAlignment(i);
      }
    }

    private static void SyncAlignment(int i)
    {
      if (i < 0 || i >= Vassals.Count)
      {
        return;
      }

      var vassal = Vassals[i];
      var nowEvil = Alignment.IsEvil(vassal);
      if (nowEvil == LastEvil[i])
      {
        return;
      }

      LastEvil[i] = nowEvil;
      if (AlignmentHandlers.TryGetValue(vassal, out var handler))
      {
        AlignmentSeq++;
        handler(new AlignmentEvent { Seq = AlignmentSeq, Vassal = vassal, Evil = nowEvil });
      }
      else if (Alignment.IsOldGods(vassal))
      {
        // Default subtle void tint for vassals serving the Old Gods without a custom roster swap (DESIGN 16).
        RosterSwap.TintUnits(vassal, 175, 130, 225, 255);
      }
      else
      {
        RosterSwap.TintUnits(vassal, 255, 255, 255, 255);
      }
    }

    // the vassal joins the overlord's whole team, and only that
    internal static void Join(player vassal, player overlord, bool announce = true)
    {
      var team = overlord.GetPlayerData().Team;
      if (team == null)
      {
        return;
      }

      vassal.GetPlayerData().SetTeam(team);
      SplitFaction.UnallyOutsideTeam(vassal);
      var name = vassal.GetPlayerData().Faction?.Name ?? GetPlayerName(vassal);
      if (announce)
      {
        Announcer.Story("|cffffcc00" + name + "|r now serves " + team.Name + ".", null, 10f);
      }

      AiApi.LogPin("conquest: " + name + " -> " + team.Name);
    }
  }
}

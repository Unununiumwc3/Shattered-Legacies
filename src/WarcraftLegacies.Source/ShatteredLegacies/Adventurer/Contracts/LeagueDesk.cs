using System.Collections.Generic;
using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Digs;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.EndGame;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.2 (Section 2): shared controller & formatting for BOTH the new LeaguePanel and the legacy
  // ContractBoard / LeagueOffice buildings so switching with -panel never changes any game rule.
  internal static class LeagueDesk
  {
    private const float ConfirmSeconds = 6f;

    private static int _confirmGiveUpId;
    private static float _confirmGiveUpUntil;
    private static float _confirmOathUntil;

    internal static string ClientAndTeam(int pid)
    {
      var fac = AdventurerUtil.FactionName(pid);
      var t = pid >= 0 && pid < 24 ? Player(pid).GetPlayerData().Team : null;
      if (t == null)
      {
        return fac;
      }

      var shortTeam = ShortTeamName(t.Name);
      return fac + " (" + shortTeam + ")";
    }

    internal static string ShortTeamName(string name)
    {
      if (string.IsNullOrEmpty(name)) return "";
      if (name == "South Alliance") return "South";
      if (name == "North Alliance") return "North";
      if (name == "Great Alliance") return "Alliance";
      return name;
    }

    // Offers sorted: Cry for help (!) -> expiring next turn -> nearest to hero
    internal static List<ContractInstance> SortedOffers()
    {
      var list = new List<ContractInstance>();
      for (var i = 0; i < ContractEngine.Posted.Count; i++)
      {
        list.Add(ContractEngine.Posted[i]);
      }

      var hero = AdventurerUtil.ActiveUnit();
      var hx = AdventurerUtil.IsAlive(hero) ? GetUnitX(hero) : AdventurerConfig.IronforgeX;
      var hy = AdventurerUtil.IsAlive(hero) ? GetUnitY(hero) : AdventurerConfig.IronforgeY;

      for (var i = 1; i < list.Count; i++)
      {
        var key = list[i];
        var j = i - 1;
        while (j >= 0 && CompareOffer(key, list[j], hx, hy) < 0)
        {
          list[j + 1] = list[j];
          j--;
        }

        list[j + 1] = key;
      }

      return list;
    }

    private static int CompareOffer(ContractInstance a, ContractInstance b, float hx, float hy)
    {
      var aHelp = a.Def.Kind == ContractKind.Regional ? 0 : 1;
      var bHelp = b.Def.Kind == ContractKind.Regional ? 0 : 1;
      if (aHelp != bHelp) return aHelp < bHelp ? -1 : 1;

      var aExp = ContractBoard.TurnsOpen(a) <= 1 ? 0 : 1;
      var bExp = ContractBoard.TurnsOpen(b) <= 1 ? 0 : 1;
      if (aExp != bExp) return aExp < bExp ? -1 : 1;

      var da = AdventurerUtil.DistSq(hx, hy, a.TargetX, a.TargetY);
      var db = AdventurerUtil.DistSq(hx, hy, b.TargetX, b.TargetY);
      if (da != db) return da < db ? -1 : 1;
      return a.Id < b.Id ? -1 : 1;
    }

    // Section 2: distance * 1.3 at riding speed 400, rounded to half minutes, or "overseas"
    internal static string FormatRideWay(float x, float y)
    {
      var hero = AdventurerUtil.ActiveUnit();
      if (!AdventurerUtil.IsAlive(hero))
      {
        return "";
      }

      var hx = GetUnitX(hero);
      var hy = GetUnitY(hero);
      if (AiApi.Landmass(x, y) != AiApi.Landmass(hx, hy))
      {
        return "overseas";
      }

      var dist = SquareRoot(AdventurerUtil.DistSq(hx, hy, x, y));
      var secs = dist * 1.3f / AdventurerConfig.SaddleSpeed;
      var halves = R2I(secs / 30f + 0.5f);
      if (halves < 1) halves = 1;
      if (halves % 2 == 0)
      {
        return I2S(halves / 2) + " min ride";
      }

      return I2S(halves / 2) + ".5 min ride";
    }

    internal static bool NeedsBeaconUnlearned(ContractDef def)
    {
      if (def == null || (def.Code != "OP-6" && def.Code != "TH-4"))
      {
        return false;
      }

      var hero = AdventurerState.Hero;
      return hero != null && GetUnitAbilityLevel(hero, AdventurerConfig.BeaconAbilId) <= 0;
    }

    // <= 5 words for the panel offer row
    internal static string ShortTask(ContractInstance c)
    {
      var code = c.Def.Code;
      if (code == "OP-1") return "Dig near " + c.Site;
      if (code == "OP-2") return "Beat guards, free patrol";
      if (code == "OP-3") return "Touch 4 survey poles";
      if (code == "OP-4") return "Slay the camp leader";
      if (code == "OP-5") return "Bring a letter across";
      if (code == "OP-6") return "Light Beacon at ally";
      if (code == "OP-7") return "Read enemy war table";
      if (code == "DW-1" || code == "DW-2" || code == "DW-3" || code == "DW-6") return "Dig in " + (c.Site != "" ? c.Site : "site");
      if (code == "DW-4") return "Open vault, beat Ironaya";
      if (code == "DW-5") return "Beat Thermaplugg";
      if (code == "DW-7") return "Hold the Alterac perch";
      if (code == "TH-1") return "Shoot 2 signal fires";
      if (code == "TH-2") return "Destroy 3 supply wagons";
      if (code == "TH-3") return "Keep the ward burning";
      if (code == "TH-4") return "Beacon-reveal 2 boxes";
      if (code == "EV-1") return "Grab 3 plague ledgers";
      if (code == "EV-2") return "Hold Khadgar's seal";
      if (code == "EV-3") return "Shoot 3 Sulfuron runes";
      if (code == "EV-4") return "Escort tax convoy";
      if (code == "EV-5") return "Slay 3 matriarchs";
      if (code == "EV-6") return "Slay 3 titan constructs";
      if (code == "EV-7") return "Tap 3 volcano vents";
      if (code == "EV-8") return "Plant 3 cave charges";
      if (code == "IN-3") return "Stop Stitches threat";
      if (code == "IN-6") return "Stop Sivara threat";
      if (code == "IN-7") return "Stop Leper revolt";
      if (code == "SC-1") return "Fill 3 plague wells";
      if (code == "SC-2") return "Scout enemy outpost";
      if (code == "SC-3") return "Collect 10 corpses";
      if (code == "SC-4") return "Raid enemy archive";
      return c.Def.Title;
    }

    // Client Hourglass dialog reward description (Section 2: "Hold the Gate, 200g: buildings take 25% less damage")
    internal static string ClientRewardNote(ContractDef def)
    {
      if (def == null) return "";
      var code = def.Code;
      if (code == "OP-1") return "8 Knowledge";
      if (code == "OP-2") return "8 freed footmen";
      if (code == "OP-3") return "4 vision wards (3 min)";
      if (code == "OP-4") return "weaken nearby camp";
      if (code == "OP-5") return "6 Knowledge + capital vision";
      if (code == "OP-6") return "4 Knowledge + 80g to ally";
      if (code == "OP-7") return "10 Knowledge + enemy reveal";
      if (code == "DW-1") return "5 Knowledge + 5g/turn";
      if (code == "DW-2") return "30 Knowledge + 250g";
      if (code == "DW-3") return "5 Knowledge + artifact";
      if (code == "DW-4") return "Ironaya defeated + constructs";
      if (code == "DW-5") return "Gnomeregan freed";
      if (code == "DW-6") return "+0.5 CP level/turn (5 turns)";
      if (code == "DW-7") return "Wildhammer gryphon aid";
      if (code == "TH-1") return "tower silent 90 s, -5 lvl, 8 militia";
      if (code == "TH-2") return "enemy army slowed 3 min";
      if (code == "TH-3") return "buildings take 25% less damage";
      if (code == "TH-4") return "30 Knowledge + 200g";
      if (code == "EV-1") return "weaken the Plague";
      if (code == "EV-2") return "delay Dark Portal";
      if (code == "EV-3") return "weaken Ragnaros";
      if (code == "EV-4") return "protect tax convoy";
      if (code == "EV-5") return "weaken Razorfen boars";
      if (code == "EV-6") return "strengthen Uldum constructs";
      if (code == "EV-7") return "control Un'Goro volcano";
      if (code == "EV-8") return "seal Aqir tunnel 4 turns";
      if (code == "IN-3") return "stop Stitches + 60g";
      if (code == "IN-6") return "stop Sivara + 120g";
      if (code == "IN-7") return "stop Thermaplugg + 60g";
      if (code == "SC-1") return "starve enemy army";
      if (code == "SC-2") return "silence enemy tower 90 s";
      if (code == "SC-3") return "6 skeletons for 3 min";
      if (code == "SC-4") return "15 Knowledge";
      return "League assistance";
    }

    internal static bool AcceptOffer(int contractId)
    {
      if (ContractEngine.Accept(contractId))
      {
        ContractBoard.Refresh();
        LeagueOffice.Refresh();
        LeaguePanel.Refresh();
        MapIcons.Refresh();
        return true;
      }

      Cue.Play(Cue.Error, AdventurerState.Owner);
      return false;
    }

    // Section 2: [Show] pings AND moves camera there for 2 s, then back (timer synced across all clients!)
    internal static void ShowPlace(float x, float y)
    {
      AdventurerUtil.PingForBrann(x, y);
      var prevX = 0f;
      var prevY = 0f;
      if (GetLocalPlayer() == AdventurerState.Owner)
      {
        prevX = GetCameraTargetPositionX();
        prevY = GetCameraTargetPositionY();
        PanCameraToTimed(x, y, 0.25f);
      }

      AdventurerUtil.After(2.0f, "brann show cam back", () =>
      {
        if (GetLocalPlayer() == AdventurerState.Owner && !Routes.Busy)
        {
          PanCameraToTimed(prevX, prevY, 0.3f);
        }
      });
    }

    internal static void ShowJob(int slot)
    {
      if (slot < 0 || slot >= ContractEngine.Active.Count)
      {
        return;
      }

      var c = ContractEngine.Active[slot];
      ContractEngine.Where(c, out var x, out var y);
      ShowPlace(x, y);
    }

    internal static bool IsConfirmingGiveUp(int contractId) =>
      _confirmGiveUpId == contractId && AdventurerState.Clock < _confirmGiveUpUntil;

    internal static void ClickGiveUp(int slot)
    {
      if (slot < 0 || slot >= ContractEngine.Active.Count)
      {
        return;
      }

      var c = ContractEngine.Active[slot];
      if (IsConfirmingGiveUp(c.Id))
      {
        _confirmGiveUpId = 0;
        ContractEngine.Abandon(c.Id);
        ContractBoard.Refresh();
        LeagueOffice.Refresh();
        LeaguePanel.Refresh();
        MapIcons.Refresh();
        return;
      }

      _confirmGiveUpId = c.Id;
      _confirmGiveUpUntil = AdventurerState.Clock + ConfirmSeconds;
      LeagueOffice.Refresh();
      LeaguePanel.Refresh();
    }

    internal static void PickChoice(int optionIndex)
    {
      EventContracts.Choose(optionIndex);
      LeagueOffice.Refresh();
      LeaguePanel.Refresh();
      MapIcons.Refresh();
    }

    internal static void ShowDigOrWorkshop()
    {
      if (Dig.HasActive)
      {
        var x = Dig.SiteRevealed ? Dig.AnchorX : Dig.SearchX;
        var y = Dig.SiteRevealed ? Dig.AnchorY : Dig.SearchY;
        ShowPlace(x, y);
        return;
      }

      var hero = AdventurerUtil.ActiveUnit();
      var hx = AdventurerUtil.IsAlive(hero) ? GetUnitX(hero) : AdventurerConfig.IronforgeX;
      var hy = AdventurerUtil.IsAlive(hero) ? GetUnitY(hero) : AdventurerConfig.IronforgeY;
      if (Workshops.NearestOpen(hx, hy, out var wx, out var wy))
      {
        ShowPlace(wx, wy);
      }
    }

    internal static void GiveUpDig()
    {
      if (!Dig.HasActive)
      {
        return;
      }

      Dig.CancelActive();
      Tell.NoteBrann("Dig abandoned (free). Any workshop can start a new one.");
      LeagueOffice.Refresh();
      LeaguePanel.Refresh();
      MapIcons.Refresh();
    }

    internal static bool IsConfirmingOath() => AdventurerState.Clock < _confirmOathUntil;

    internal static void ClickSwearOath()
    {
      if (!Oath.CanSwearManual(out var why))
      {
        Cue.Play(Cue.Error, AdventurerState.Owner);
        if (!string.IsNullOrEmpty(why))
        {
          Tell.NoteBrann("Cannot swear yet: " + why + ".");
        }

        return;
      }

      if (IsConfirmingOath())
      {
        _confirmOathUntil = 0f;
        Oath.Swear();
        LeagueOffice.Refresh();
        LeaguePanel.Refresh();
        MapIcons.Refresh();
        return;
      }

      _confirmOathUntil = AdventurerState.Clock + ConfirmSeconds;
      LeagueOffice.Refresh();
      LeaguePanel.Refresh();
    }

    internal static void ToggleMount()
    {
      if (!AdventurerState.GryphonUnlocked)
      {
        return;
      }

      AdventurerState.UseGryphonMount = !AdventurerState.UseGryphonMount;
      SaddleUp.RefreshMountTooltip();
      LeagueOffice.Refresh();
      LeaguePanel.Refresh();
    }

    internal static void ResetForTest()
    {
      _confirmGiveUpId = 0;
      _confirmGiveUpUntil = 0f;
      _confirmOathUntil = 0f;
    }
  }
}

using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Dungeons;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;
using WarcraftLegacies.Source.ShatteredLegacies.Dungeons;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer
{
  // 0.89.5: Debug -testkit shortcuts for variable-choke Blunderbuss, Bird Hunts, Undercity Rats,
  // AQ Tunnel Sabotage, and Brann's dynamic Void Quest Arena + The Curator boss.
  internal static class BrannTests0895
  {
    internal static bool TryHandle(player p, string what, float x, float y)
    {
      if (what == "shop")
      {
        if (!AdventurerState.Active || !AdventurerState.IsHuman || !AdventurerUtil.IsAlive(AdventurerState.Hero))
        {
          DisplayTimedTextToPlayer(p, 0, 0, 10, "|cffff6600-testkit shop:|r requires living human Brann.");
          return true;
        }

        AdventurerUtil.AddGold(AdventurerState.Owner, 1000);
        Favor.Set(AdventurerConfig.FavorCap);
        SetUnitPosition(AdventurerState.Hero, AdventurerConfig.IronforgeX, AdventurerConfig.IronforgeY - 120f);
        if (GetLocalPlayer() == AdventurerState.Owner)
        {
          PanCameraToTimed(AdventurerConfig.IronforgeX, AdventurerConfig.IronforgeY - 100f, 0.25f);
        }

        DisplayTimedTextToPlayer(p, 0, 0, 14,
          "|cffffcc00-testkit shop:|r warped Brann to Ironforge Workshop + Smith with +1000g & +10 Favor. Buy any Workshop item (voucher -> real 3.0 item) or Smith Recipe!");
        return true;
      }

      if (what == "qline")
      {
        AdventurerConfig.EnsureIds();
        for (var i = 0; i < 4; i++)
        {
          CreateUnit(Player(PLAYER_NEUTRAL_AGGRESSIVE), FourCC("hfoo"), x + 220f + i * 180f, y, 180f);
        }

        DisplayTimedTextToPlayer(p, 0, 0, 12,
          "|cffffcc00-testkit qline:|r spawned 4 Footmen in a line. Click [Q] close (<=320 wide), mid (~480), and far (>620 thin 900-range slug)!");
        return true;
      }

      if (what == "flesh")
      {
        for (var i = 0; i < 5; i++)
        {
          BirdFleshItem.DropAt(x + (i - 2) * 60f, y);
        }

        DisplayTimedTextToPlayer(p, 0, 0, 10,
          "|cffffcc00-testkit flesh:|r dropped 5 Bird Flesh items (stackable to 10, +150 HP heal, 12g/charge when pawned).");
        return true;
      }

      if (what == "birds" || what == "birds ek" || what == "birds kalimdor")
      {
        var code = what == "birds ek" ? "OP-8b" : "OP-8a";
        PostAndAcceptTest(p, code, x, y);
        return true;
      }

      if (what == "rats")
      {
        PostAndAcceptTest(p, "OP-9", x, y);
        return true;
      }

      if (what == "mole")
      {
        PostAndAcceptTest(p, "OP-10", x, y);
        return true;
      }

      if (what == "aqtunnel")
      {
        DisplayTimedTextToPlayer(p, 0, 0, 12,
          "|cffffcc00-testkit aqtunnel:|r sealed=" + (AqTunnelExcavation.IsSealed ? "1" : "0")
          + " remaining=" + AqTunnelExcavation.FormatRemaining()
          + " broods=" + I2S(AqTunnelExcavation.BroodsDeployed) + "/3"
          + " brannDelta=" + I2S(R2I(AqTunnelExcavation.TotalBrannDelta)) + "s");
        return true;
      }

      if (what == "arena abort")
      {
        BrannArena.Abort(true);
        return true;
      }

      if (what.Length >= 6 && what.Substring(0, 6) == "arena ")
      {
        var arg = what.Substring(6).Trim().ToLower();
        var theme = arg == "fire" ? BrannArena.ThemeFire
          : arg == "nature" ? BrannArena.ThemeNature
          : arg == "sewer" ? BrannArena.ThemeSewer
          : arg == "desert" ? BrannArena.ThemeDesert
          : BrannArena.ThemeArcane;
        var ev = arg == "curator" ? "curator" : "preview_" + arg;
        BrannArena.Enter(ev, theme, x, y);
        return true;
      }

      return false;
    }

    private static void PostAndAcceptTest(player p, string code, float x, float y)
    {
      if (!AdventurerState.Active || !AdventurerState.IsHuman)
      {
        DisplayTimedTextToPlayer(p, 0, 0, 8, "|cffff6600-testkit " + code + ":|r requires human Brann (play P18 or run -testkit brann).");
        return;
      }

      var client = Player(4); // Ironforge fallback client
      for (var i = 0; i < 24; i++)
      {
        if (i != AdventurerConfig.BrannSlot && Slot.Diplomacy.MayHire(Player(i)))
        {
          client = Player(i);
          break;
        }
      }

      var inst = ContractEngine.Post(client, code, "none", true, out var why, true);
      if (inst == null)
      {
        DisplayTimedTextToPlayer(p, 0, 0, 10, "|cffff6600-testkit " + code + ":|r failed (" + why + ").");
        return;
      }

      ContractEngine.Accept(inst.Id);
      if (AdventurerUtil.IsAlive(AdventurerState.Hero))
      {
        SetUnitPosition(AdventurerState.Hero, inst.TargetX + 260f, inst.TargetY);
        if (GetLocalPlayer() == AdventurerState.Owner)
        {
          PanCameraToTimed(inst.TargetX, inst.TargetY, 0.3f);
        }
      }

      DisplayTimedTextToPlayer(p, 0, 0, 10, "|cffffcc00-testkit " + code + ":|r started & moved Brann to site.");
    }
  }
}

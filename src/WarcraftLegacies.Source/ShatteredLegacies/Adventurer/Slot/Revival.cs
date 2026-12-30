using MacroTools.Extensions;
using MacroTools.GameTime;
using WarcraftLegacies.Source.Ai;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Bosses;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Equipment;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Hunt;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Story;
using WarcraftLegacies.Source.ShatteredLegacies.Adventurer.World;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot
{
  // 0.89.0 / 0.89.2: Brann revives at his last visited workshop (default Ironforge) without an altar.
  // Delay: min(90, 20 + 4 * level) seconds. Cost: 5 * level gold (clamped to current gold so he can never soft-lock).
  // D14: killing Brann awards 100 gold to a hunting evil player once per 5 turns.
  internal static class Revival
  {
    internal const int EvilBountyGold = 100;
    internal const int EvilBountyCooldownTurns = 5;

    private static trigger _deathTrig;
    private static timer _reviveTimer;
    internal static int PendingReviveTimers;
    internal static int NextBountyTurn;

    internal static void Setup()
    {
      if (_deathTrig != null || AdventurerState.Owner == null)
      {
        return;
      }

      _deathTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_deathTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_DEATH, null);
      TriggerAddAction(_deathTrig, () =>
      {
        var dead = GetTriggerUnit();
        var killer = GetKillingUnit();
        if (dead == null || dead != AdventurerState.Hero)
        {
          return;
        }

        AdventurerUtil.Defer("brann death", () => OnBrannDied(dead, killer));
      });
    }

    internal static int SecondsLeft => _reviveTimer == null ? 0 : R2I(TimerGetRemaining(_reviveTimer)) + 1;

    internal static void CancelPending()
    {
      if (_reviveTimer != null)
      {
        PauseTimer(_reviveTimer);
        DestroyTimer(_reviveTimer);
        _reviveTimer = null;
        PendingReviveTimers = 0;
      }

      AdventurerState.Reviving = false;
    }

    internal static float ComputeDelay(int level)
    {
      var lvl = level < 1 ? 1 : level;
      var sec = AdventurerConfig.ReviveBaseSeconds + AdventurerConfig.RevivePerLevelSeconds * lvl;
      return sec > AdventurerConfig.ReviveMaxSeconds ? AdventurerConfig.ReviveMaxSeconds : sec;
    }

    internal static int ComputeCost(int level, int currentGold)
    {
      var lvl = level < 1 ? 1 : level;
      var cost = AdventurerConfig.ReviveGoldPerLevel * lvl;
      if (cost > currentGold)
      {
        cost = currentGold > 0 ? currentGold : 0;
      }

      return cost;
    }

    internal static void OnBrannDied(unit hero, unit killer)
    {
      if (AdventurerState.Reviving)
      {
        return;
      }

      AdventurerState.Reviving = true;
      AdventurerState.Deaths++;
      Brann.BrannAnim.StopAll();
      Brann.SaddleUp.Stop();
      AdventurerState.Mounted = false;
      BossFrame.OnBrannDied();

      // D14: evil bounty (100 gold, once per 5 turns) for any player hunting Brann
      if (killer != null && GetUnitTypeId(killer) != 0)
      {
        var kp = GetOwningPlayer(killer);
        var turn = GameTimeManager.Turn;
        if (kp != null && Diplomacy.Hunts(kp) && turn >= NextBountyTurn)
        {
          NextBountyTurn = turn + EvilBountyCooldownTurns;
          AdventurerUtil.AddGold(kp, EvilBountyGold);
          Tell.Note(kp, "Bounty claimed: +" + I2S(EvilBountyGold) + " gold for slaying Brann Bronzebeard!");
          Tell.NoteBrann(AdventurerUtil.FactionName(GetPlayerId(kp)) + " claimed a " + I2S(EvilBountyGold) + "g bounty on your head.");
        }
      }

      var capturedByScourge = HuntDirector.OnBrannKilled(hero, killer);
      // Snapshot AFTER HuntDirector so an item stolen by IllidanThief is not duplicated on revive
      Loadout.SnapshotItemsOnDeath(hero);
      if (capturedByScourge)
      {
        // Scourge Butcher holds Brann's body for 90 s rescue window instead of normal revival
        return;
      }

      var killerLabel = "unknown";
      if (killer != null && GetUnitTypeId(killer) != 0)
      {
        var kp = GetOwningPlayer(killer);
        var kpid = GetPlayerId(kp);
        var kfac = kpid < 24 ? kp.GetPlayerData().Faction?.Name : "Neutral";
        killerLabel = (kfac ?? ("P" + I2S(kpid + 1))) + ":" + GetUnitName(killer);
      }

      AdventurerState.Killers.Add(killerLabel);
      AiApi.LogPin("brann died #" + I2S(AdventurerState.Deaths) + " killer=" + killerLabel);

      var lvl = GetHeroLevel(hero);
      var delay = ComputeDelay(lvl);
      var owner = AdventurerState.Owner;
      var gold = GetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD);
      var cost = ComputeCost(lvl, gold);
      if (cost > 0)
      {
        SetPlayerState(owner, PLAYER_STATE_RESOURCE_GOLD, gold - cost);
      }

      if (AdventurerState.IsHuman)
      {
        DisplayTimedTextToPlayer(owner, 0, 0, 12,
          "|cffffcc00Brann Bronzebeard|r fell and will revive at " + AdventurerState.LastWorkshopName
          + " in " + I2S(R2I(delay)) + " s (" + I2S(cost) + " gold).");
      }

      CancelPending();
      AdventurerState.Reviving = true;
      var t = CreateTimer();
      _reviveTimer = t;
      PendingReviveTimers = 1;
      TimerStart(t, delay, false, () =>
      {
        CancelPending();
        AiApi.Safe("brann revive", () => CompleteRevive(hero));
      });
    }

    internal static void CompleteRevive(unit hero)
    {
      AdventurerState.Reviving = false;
      if (!AdventurerState.Active || hero == null || GetUnitTypeId(hero) == 0)
      {
        return;
      }

      var rx = AdventurerState.LastWorkshopX;
      var ry = AdventurerState.LastWorkshopY;
      var place = AdventurerState.LastWorkshopName;
      Workshops.FindHearth(ref rx, ref ry, ref place);
      AdventurerState.InTransit = false;
      AdventurerUtil.Show(hero);
      ReviveHero(hero, rx, ry, true);
      BlzSetUnitWeaponBooleanField(hero, UNIT_WEAPON_BF_ATTACKS_ENABLED, 0, true);
      BlzSetUnitSkin(hero, Brann.SaddleUp.FootSkinId()); // restore foot look (or undead look) if he fell in the saddle
      Brann.BrannAnim.ApplyDefaultStance(hero);
      SetUnitMoveSpeed(hero, Brann.SaddleUp.FootMoveSpeed(hero)); // includes Troll collection speed bonus
      Digs.Relics.EnsureHeroBonuses(hero); // applies Highborne +150 max mana even if Brann was dead on unlock
      SetUnitState(hero, UNIT_STATE_LIFE, GetUnitState(hero, UNIT_STATE_MAX_LIFE));
      SetUnitState(hero, UNIT_STATE_MANA, GetUnitState(hero, UNIT_STATE_MAX_MANA));
      Loadout.VerifyItemsAfterRevive(hero);
      AdventurerState.LastPosX = rx;
      AdventurerState.LastPosY = ry;
      AdventurerState.HasLastPos = true;

      if (AdventurerState.IsHuman)
      {
        DisplayTimedTextToPlayer(AdventurerState.Owner, 0, 0, 10,
          "|cffffcc00Brann Bronzebeard|r has revived at " + place + ".");
      }
    }
  }
}

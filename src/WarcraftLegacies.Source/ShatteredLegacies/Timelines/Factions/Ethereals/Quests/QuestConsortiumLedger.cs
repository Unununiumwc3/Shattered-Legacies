using MacroTools.Factions;
using MacroTools.Quests;

namespace WarcraftLegacies.Source.ShatteredLegacies.Timelines.Factions.Ethereals.Quests
{
  /// <summary>0.83.0 (N13): Complete 12 crystal caravan deliveries to upgrade trade & Soul-Trader payouts.</summary>
  internal sealed class QuestConsortiumLedger : QuestData
  {
    private const int Needed = 12;
    private static ObjectiveLedger _active;

    internal QuestConsortiumLedger() : base("The Consortium's Ledger",
      "The Ethereal Consortium thrives on open trade lanes. Protect your crystal caravans running from Aeris Landing "
      + "to Halaa and Shattrath until twelve shipments clear the books.",
      @"ReplaceableTextures\CommandButtons\BTNTransmute.blp")
    {
      _active = new ObjectiveLedger();
      AddObjective(_active);
    }

    protected override string RewardDescription =>
      "Crystal caravan payouts rise (80g -> 140g base, 140g -> 200g when Oshu'gun is purified) and Ethereal "
      + "Soul-Traders harvest 20% more gold from fallen enemies";

    internal static void RecordDelivery()
    {
      _active?.AddDelivery();
    }

    protected override void OnComplete(Faction completingFaction)
    {
      EtherealFallback.LedgerUpgraded = true;
      EtherealSoulTrader.LedgerCompleted = true;
      var p = completingFaction.Player;
      if (p != null)
      {
        DisplayTimedTextToPlayer(p, 0, 0, 15f,
          "|cffaa88ffThe Consortium's Ledger is balanced!|r Caravan shipments and Soul-Traders now yield richer profits.");
      }
    }

    private sealed class ObjectiveLedger : Objective
    {
      private int _done;

      internal ObjectiveLedger()
      {
        SetDescription("Complete 12 crystal caravan deliveries to Halaa or Shattrath (0/12)");
      }

      internal void AddDelivery()
      {
        if (Progress == QuestProgress.Complete)
        {
          return;
        }

        _done++;
        var clamped = _done > Needed ? Needed : _done;
        SetDescription("Complete 12 crystal caravan deliveries to Halaa or Shattrath ({n}/12)",
          ("{n}", I2S(clamped)));
        if (_done >= Needed)
        {
          Progress = QuestProgress.Complete;
        }
      }
    }
  }
}

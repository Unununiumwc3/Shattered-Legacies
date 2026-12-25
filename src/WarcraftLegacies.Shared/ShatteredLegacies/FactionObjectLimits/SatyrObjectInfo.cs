using System.Collections.Generic;
using MacroTools.Shared;
using static MacroTools.Shared.UnitCategory;

namespace WarcraftLegacies.Shared.ShatteredLegacies.FactionObjectLimits
{
  // 0.84.0 (N61): Sentinels -> Satyrs of Satyrnaar.
  public static class SatyrObjectInfo
  {
    private const int Unlimited = 200;

    public static IEnumerable<ObjectInfo> GetAllObjectLimits()
    {
      // Buildings (zero-lumber ?Za? copies of stock corrupted NE buildings + indestructible Satyrnaar oZs0 as Altar)
      yield return new(1700425520, Unlimited, TownHall); // eZo0 Corrupted Tree of Life
      yield return new(1700425521, Unlimited, Keep); // eZo1 Corrupted Tree of Ages
      yield return new(1700421938, Unlimited, Castle); // eZa2 Corrupted Tree of Eternity
      yield return new(1700421939, Unlimited, Farm); // eZa3 Corrupted Moon Well
      yield return new(1700421940, Unlimited, Barracks); // eZa4 Corrupted Ancient of War
      yield return new(1700421941, Unlimited, Tower); // eZa5 Corrupted Ancient Protector
      yield return new(1868198704, 1, Altar); // oZs0 Satyrnaar (hero altar)

      // Worker & Units
      yield return new(1851416881, Unlimited, Builder); // nZa1 Corrupted Wisp
      yield return new(1851421488, Unlimited, Fighter); // nZs0 Satyr Trickster
      yield return new(1851421489, Unlimited, Assassin); // nZs1 Satyr Shadowdancer
      yield return new(1851421490, 12, AntiMage); // nZs2 Satyr Soulstealer
      yield return new(1851421491, 8, Support); // nZs3 Satyr Hellcaller
      yield return new(1851421492, 8, Marksman); // nZs4 Satyr Shadowmancer
      yield return new(1851416882, 8, Tank); // nZa2 Corrupted Ent (QuestShaladrassil reward)

      // Heroes: Xavius (HZn0) + Dire Maul East satyr lords Alzzin (OZa1) & Zevrim (UZa6)
      yield return new(1213886000, 1, Destroyer); // HZn0 Xavius
      yield return new(1331323249, 1, Support); // OZa1 Alzzin the Wildshaper
      yield return new(1431986486, 1, Support); // UZa6 Zevrim Thornhoof

      // Researches
      yield return new(1382575461, Unlimited); // Rhme
      yield return new(1382572402, Unlimited); // Rhar
      yield return new(1381654837, 1); // RZa5 Quest Completed: Shaladrassil Corrupted
    }
  }
}

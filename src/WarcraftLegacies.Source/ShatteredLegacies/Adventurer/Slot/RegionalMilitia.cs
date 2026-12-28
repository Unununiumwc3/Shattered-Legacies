namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Slot
{
  // 0.89.2: the people of a freed region take up arms (Liberation, contract TH-1). They are fighters of their own (nZjv: they
  // cannot build or harvest and are no idle workers) with the LOOK of the faction's own workers, so that every faction --
  // also a fallback or a later one -- gets militia that fits. A wisp cannot swing an axe: the Night Elves get archers (nZ50).
  internal static class RegionalMilitia
  {
    internal static void Raise(player owner, float x, float y, int count, float seconds)
    {
      var look = GetPlayerId(owner) < 24 ? WorkerOf(owner) : 0;
      var type = look == FourCC("ewsp") || IsNightElf(owner) ? AdventurerConfig.MilitiaArcherId : AdventurerConfig.MilitiaUnitId;
      for (var i = 0; i < count; i++)
      {
        var a = i * 6.283185f / count;
        var u = CreateUnit(owner, type, x + 160f * Cos(a), y + 160f * Sin(a), 270f);
        if (type == AdventurerConfig.MilitiaUnitId && look != 0)
        {
          BlzSetUnitSkin(u, look);
        }

        UnitApplyTimedLife(u, AdventurerConfig.TimedLifeBuffId, seconds);
      }
    }

    private static bool IsNightElf(player p)
    {
      var name = GetPlayerId(p) < 24 ? AdventurerUtil.FactionName(GetPlayerId(p)) : "";
      return name == "Druids" || name == "Sentinels";
    }

    // the type of a worker that is alive now and can fight; 0 = none
    private static int WorkerOf(player p)
    {
      var type = 0;
      var g = CreateGroup();
      GroupEnumUnitsOfPlayer(g, p, null);
      unit u;
      while ((u = FirstOfGroup(g)) != null)
      {
        GroupRemoveUnit(g, u);
        if (type == 0 && IsUnitType(u, UNIT_TYPE_PEON) && !IsUnitType(u, UNIT_TYPE_STRUCTURE) && AdventurerUtil.IsAlive(u)
            && GetUnitDefaultMoveSpeed(u) > 0f)
        {
          type = GetUnitTypeId(u);
        }
      }

      DestroyGroup(g);
      return type;
    }
  }
}

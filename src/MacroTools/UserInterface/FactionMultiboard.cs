using System; // [SL] (0.58) extra lines
using System.Collections.Generic;
using MacroTools.ControlPoints;
using MacroTools.Exceptions;
using MacroTools.Extensions;
using MacroTools.Factions;
using MacroTools.Localization;
using WCSharp.Shared;

namespace MacroTools.UserInterface;

/// <summary>
///   Displays the name, color, <see cref="Team" />, <see cref="ControlPoint" /> count, and income of all
///   <see cref="Faction" />s in the game.
/// </summary>
public sealed class FactionMultiboard
{
  private const int ColumnCount = 4; // [SL] (0.80.5): + the food cap column
  private static string Title => Loc.Get("Scoreboard");

  private const int ColumnFaction = 0;
  private const int ColumnCp = 1;
  private const int ColumnIncome = 2;
  private const int ColumnFood = 3; // [SL] (0.80.5)
  private const int ColumnTeam = 0;

  private const float WidthFaction = 0.09f;
  private const float WidthCp = 0.02f;
  private const float WidthIncome = 0.022f;
  private const float WidthFood = 0.022f; // [SL] (0.80.5)
  private const float WidthTeam = WidthFaction + WidthCp + WidthIncome + WidthFood; // [SL] (0.80.5): + food

  private static bool _initialized;

  /// <summary>[SL] (0.58): extra lines under the teams (a fork's end goals, e.g. the Kezan Enterprise's gold) -- each
  /// provider returns its line, or "" for none. <see cref="RefreshExtraLines"/> updates them.</summary>
  public static List<Func<string>> ExtraLines { get; } = new();

  /// <summary>[SL] (0.58): updates the extra lines (a line that appears or vanishes re-renders the board).</summary>
  public static void RefreshExtraLines() => Instance?.UpdateExtraRows();

  /// <summary>[SL] (0.80.5): a player's food cap for the food column (a fork's food rule sets it; null = empty).</summary>
  public static Func<player, int>? FoodCap { get; set; }

  /// <summary>[SL] (0.89.5): factions where CP / Income / Food columns are hidden so the faction name spans WidthTeam.</summary>
  public static Func<Faction, bool>? HideResourceColumns { get; set; }

  /// <summary>[SL] (0.80.5): rewrites every faction row (the food column follows the control points).</summary>
  public static void RefreshFactionRows()
  {
    if (Instance == null)
    {
      return;
    }

    foreach (var faction in new List<Faction>(Instance._rowsByFaction.Keys))
    {
      Instance.UpdateFactionRow(faction);
    }
  }

  private int _extraRow; // [SL] (0.58)
  private int _extraCount; // [SL] (0.58)
  private readonly List<string> _lastExtraTexts = new(); // [BOT] Diff-cache extra rows
  private readonly List<string> _extraScratch = new(); // [BOT] Reused scratch list

  private readonly Dictionary<Faction, int> _rowsByFaction = new();
  private readonly Dictionary<Team, int> _rowsByTeam = new();
  private multiboard _multiboard;

  private FactionMultiboard(int columnCount, int rowCount, string title)
  {
    _multiboard = multiboard.Create();
    _multiboard.Rows = rowCount;
    _multiboard.Columns = columnCount;
    _multiboard.Title = title;
    _multiboard.IsDisplayed = true;
    Render();
  }

  private static FactionMultiboard? Instance { get; set; }

  /// <summary>
  /// Sets up the globally visible <see cref="FactionMultiboard"/>.
  /// </summary>
  public static void Setup()
  {
    if (_initialized)
    {
      throw new SystemAlreadyInitializedException(nameof(FactionMultiboard));
    }

    timer timer = timer.Create();
    timer.Start(2, false, () =>
    {
      Instance = new FactionMultiboard(ColumnCount, 3, Title);
      @event.ExpiredTimer.Dispose();
    });

    PlayerData.FactionChange += _ => Instance?.Render();
    FactionManager.AnyFactionNameChanged += OnFactionAnyFactionNameChanged;
    FactionManager.FactionRegistered += RegisterFaction;

    foreach (var player in Util.EnumeratePlayers())
    {
      var playerData = player.GetPlayerData();
      playerData.IncomeChanged += OnPlayerIncomeChanged;
      playerData.PlayerJoinedTeam += _ => Instance?.Render();
      playerData.PlayerLeftTeam += _ => Instance?.Render();
    }

    _initialized = true;
  }

  private void UpdateFactionRow(Faction faction)
  {
    if (!_rowsByFaction.TryGetValue(faction, out var row))
    {
      return;
    }

    var factionMbi = _multiboard.GetItem(row, ColumnFaction);
    var cpMbi = _multiboard.GetItem(row, ColumnCp);
    var incomeMbi = _multiboard.GetItem(row, ColumnIncome);
    var foodMbi = _multiboard.GetItem(row, ColumnFood); // [SL] (0.80.5)
    factionMbi.SetText(faction.ColoredName);
    factionMbi.SetIcon(faction.Icon);

    var hideResources = HideResourceColumns != null && HideResourceColumns(faction); // [SL] (0.89.5)
    var player = faction.Player;
    if (player != null && !hideResources)
    {
      var playerData = player.GetPlayerData();

      cpMbi.SetText(playerData.ControlPoints.Count.ToString());

      var income = R2I(playerData.TotalIncome);
      var hasBonus = playerData.BonusIncome > 0;
      var incomePrefix = hasBonus ? "|cffffcc00" : "";
      // WL 5.0.4: "BIG" stands in for a figure the column has no room for, so it is looked up
      var incomeText = income <= 999 ? $"{incomePrefix}{income}" : incomePrefix + Loc.Get("BIG");

      incomeMbi.SetText(incomeText);
      foodMbi.SetText(FoodCap != null ? FoodCap(player).ToString() : ""); // [SL] (0.80.5)
    }
    else
    {
      cpMbi.SetText("");
      incomeMbi.SetText("");
      foodMbi.SetText(""); // [SL] (0.80.5)
    }

    if (hideResources)
    {
      factionMbi.SetWidth(WidthTeam);
      cpMbi.SetWidth(0f);
      incomeMbi.SetWidth(0f);
      foodMbi.SetWidth(0f);
      factionMbi.SetVisibility(true, true);
      cpMbi.SetVisibility(false, false);
      incomeMbi.SetVisibility(false, false);
      foodMbi.SetVisibility(false, false);
    }
    else
    {
      factionMbi.SetWidth(WidthFaction);
      cpMbi.SetWidth(WidthCp);
      incomeMbi.SetWidth(WidthIncome);
      foodMbi.SetWidth(WidthFood); // [SL] (0.80.5)
      factionMbi.SetVisibility(true, true);
      cpMbi.SetVisibility(true, false);
      incomeMbi.SetVisibility(true, false);
      foodMbi.SetVisibility(true, false); // [SL] (0.80.5)
    }
    // [BOT] Release multiboarditem handles to prevent handle leak.
    factionMbi.Dispose();
    cpMbi.Dispose();
    incomeMbi.Dispose();
    foodMbi.Dispose(); // [SL] (0.80.5)
  }

  private void UpdateTeamRow(Team team)
  {
    var row = _rowsByTeam[team];
    var mbi = _multiboard.GetItem(row, ColumnTeam);
    var cpMbi = _multiboard.GetItem(row, ColumnCp);
    var incMbi = _multiboard.GetItem(row, ColumnIncome);
    var foodMbi = _multiboard.GetItem(row, ColumnFood); // [SL] (0.80.5)
    mbi.SetText($"---{team.LocalizedName}{SubString("-----------------------------------------", 0, Math.Max(0, 19 - StringLength(team.LocalizedName)))}");
    mbi.SetWidth(WidthTeam);
    mbi.SetVisibility(true, false);
    cpMbi.SetVisibility(false, false);
    incMbi.SetVisibility(false, false);
    foodMbi.SetVisibility(false, false); // [SL] (0.80.5)
    // [BOT] Release multiboarditem handles.
    mbi.Dispose();
    cpMbi.Dispose();
    incMbi.Dispose();
    foodMbi.Dispose(); // [SL] (0.80.5)
  }

  private void UpdateHeaderRow()
  {
    var factionMbi = _multiboard.GetItem(0, ColumnFaction);
    var cpMbi = _multiboard.GetItem(0, ColumnCp);
    var incomeMbi = _multiboard.GetItem(0, ColumnIncome);
    var foodMbi = _multiboard.GetItem(0, ColumnFood); // [SL] (0.80.5)
    factionMbi.SetVisibility(false, false);
    cpMbi.SetVisibility(false, true);
    incomeMbi.SetVisibility(false, true);
    foodMbi.SetVisibility(false, true); // [SL] (0.80.5)
    cpMbi.SetIcon("ReplaceableTextures\\CommandButtons\\BTNCOP.blp");
    incomeMbi.SetIcon("ReplaceableTextures\\CommandButtons\\BTNMGexchange.blp");
    foodMbi.SetIcon("ReplaceableTextures\\CommandButtons\\BTNFarm.blp"); // [SL] (0.80.5)
    factionMbi.SetWidth(WidthFaction);
    cpMbi.SetWidth(WidthCp);
    incomeMbi.SetWidth(WidthIncome);
    foodMbi.SetWidth(WidthFood); // [SL] (0.80.5)
    // [BOT] Release multiboarditem handles.
    factionMbi.Dispose();
    cpMbi.Dispose();
    incomeMbi.Dispose();
    foodMbi.Dispose(); // [SL] (0.80.5)
  }

  //Run when the number of Teams or Factions have changed, or a Faction has changed its Team
  private void Render()
  {
    _rowsByFaction.Clear();
    _rowsByTeam.Clear();
    // [BOT] Pre-compute exact row count so >30 rows never crash with a nil multiboarditem.
    var neededRows = 1;
    foreach (var team in FactionManager.GetAllTeams())
    {
      if (team.UndefeatedPlayerCount <= 0)
      {
        continue;
      }

      neededRows += 1;
      foreach (var faction in team.GetAllFactions())
      {
        if (faction.Player != null && faction.ScoreStatus != ScoreStatus.Defeated)
        {
          neededRows += 1;
        }
      }
    }

    neededRows += ExtraLines.Count;
    if (neededRows < 3)
    {
      neededRows = 3;
    }

    var row = 0;
    _multiboard.Dispose();
    _multiboard = multiboard.Create();
    _multiboard.Columns = ColumnCount;
    _multiboard.Rows = neededRows;
    _multiboard.Title = Title;
    _multiboard.IsDisplayed = true;
    UpdateHeaderRow();
    row += 1;
    foreach (var team in FactionManager.GetAllTeams())
    {
      if (team.UndefeatedPlayerCount <= 0)
      {
        continue;
      }

      _rowsByTeam[team] = row;
      UpdateTeamRow(team);
      row += 1;
      foreach (var faction in team.GetAllFactions())
      {
        if (faction.Player != null && faction.ScoreStatus != ScoreStatus.Defeated)
        {
          _rowsByFaction[faction] = row;
          UpdateFactionRow(faction);
          row += 1;
        }
      }
    }
    row += AddExtraRows(row); // [SL] (0.58)
    _multiboard.Rows = row;
  }

  // [SL] (0.58): the extra lines, styled like a team row; returns how many
  private int AddExtraRows(int row)
  {
    _extraRow = row;
    _extraCount = 0;
    _lastExtraTexts.Clear();
    foreach (var line in ExtraLines)
    {
      var text = line.Invoke();
      if (string.IsNullOrEmpty(text))
      {
        continue;
      }

      SetExtraRow(row + _extraCount, text);
      _lastExtraTexts.Add(text);
      _extraCount++;
    }

    return _extraCount;
  }

  // [SL] (0.58)
  private void UpdateExtraRows()
  {
    _extraScratch.Clear();
    foreach (var line in ExtraLines)
    {
      var text = line.Invoke();
      if (!string.IsNullOrEmpty(text))
      {
        _extraScratch.Add(text);
      }
    }

    if (_extraScratch.Count != _extraCount)
    {
      Render();
      return;
    }

    for (var i = 0; i < _extraScratch.Count; i++)
    {
      var text = _extraScratch[i];
      if (i < _lastExtraTexts.Count && _lastExtraTexts[i] == text)
      {
        continue; // [BOT] Skip unchanged rows (zero handle churn when text is identical).
      }

      SetExtraRow(_extraRow + i, text);
      if (i < _lastExtraTexts.Count)
      {
        _lastExtraTexts[i] = text;
      }
    }
  }

  // [SL] (0.58)
  private void SetExtraRow(int row, string text)
  {
    var mbi = _multiboard.GetItem(row, ColumnTeam);
    var cpMbi = _multiboard.GetItem(row, ColumnCp);
    var incMbi = _multiboard.GetItem(row, ColumnIncome);
    var foodMbi = _multiboard.GetItem(row, ColumnFood); // [SL] (0.80.5)
    mbi.SetText(text);
    mbi.SetWidth(WidthTeam);
    mbi.SetVisibility(true, false);
    cpMbi.SetVisibility(false, false);
    incMbi.SetVisibility(false, false);
    foodMbi.SetVisibility(false, false); // [SL] (0.80.5)
    // [BOT] Release multiboarditem handles (fixes 16,200 leaked handles/hr).
    mbi.Dispose();
    cpMbi.Dispose();
    incMbi.Dispose();
    foodMbi.Dispose(); // [SL] (0.80.5)
  }

  private static void RegisterFaction(Faction faction)
  {
    faction.StatusChanged += _ => Instance?.Render();
    faction.IconChanged += OnFactionIconChanged;
  }

  private static void OnFactionAnyFactionNameChanged(Faction faction)
  {
    Instance?.UpdateFactionRow(faction);
  }

  private static void OnPlayerIncomeChanged(PlayerData player)
  {
    var faction = player.Faction;
    if (faction != null)
    {
      Instance?.UpdateFactionRow(faction);
    }
  }

  private static void OnFactionIconChanged(Faction args)
  {
    Instance?.UpdateFactionRow(args);
  }
}

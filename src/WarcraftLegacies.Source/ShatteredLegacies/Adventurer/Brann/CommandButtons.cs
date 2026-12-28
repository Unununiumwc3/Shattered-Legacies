using System;
using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Brann
{
  // 0.89.2: the buttons of Brann's buildings (Contract Board, League Office, workshops, smiths, travel masters, people).
  // One button = one instant ability (tools/.../adventurer.py, button()); name, text and picture are set here at runtime,
  // the same on every client. Only Brann's player owns these buildings, so one text per ability is enough: buildings that
  // share abilities (docks, smiths, people) write their texts when they are selected.
  internal sealed class ButtonClick
  {
    internal unit Building;
    internal int Index;
  }

  // The callbacks take a ButtonClick and not (unit, int): CSharp.lua mixes delegate types up when the arguments of one are
  // the beginning of another's (LESSONS "Delegate types", ai/delegate_check.py).
  internal static class CommandButtons
  {
    private static string[] _keys = { "Q", "W", "E", "R", "A", "S", "D", "F", "Z", "X", "C", "V" };
    private static Dictionary<int, Action<ButtonClick>> _click = new();
    private static Dictionary<int, int> _index = new();
    private static Dictionary<int, string> _title = new();
    private static Dictionary<int, string> _text = new();
    private static Dictionary<int, string> _icon = new();
    private static trigger _castTrig;
    private static trigger _selectTrig;
    private static List<Action<ButtonClick>> _onSelect = new();

    internal static void Setup()
    {
      if (_castTrig != null || AdventurerState.Owner == null)
      {
        return;
      }

      _castTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_castTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_SPELL_EFFECT, null);
      TriggerAddAction(_castTrig, () => AiApi.Safe("brann button", OnCast));
      _selectTrig = CreateTrigger();
      TriggerRegisterPlayerUnitEvent(_selectTrig, AdventurerState.Owner, EVENT_PLAYER_UNIT_SELECTED, null);
      TriggerAddAction(_selectTrig, () => AiApi.Safe("brann select", OnSelect));
    }

    // what a click does: run(click); several abilities of one kind share one callback and differ by the index
    internal static void OnClick(int abilId, int index, Action<ButtonClick> run)
    {
      _click[abilId] = run;
      _index[abilId] = index;
    }

    // called with every building of Brann's player he selects: write its texts now
    internal static void OnSelected(Action<ButtonClick> run) => _onSelect.Add(run);

    internal static void Show(unit u, int abilId, bool shown)
    {
      if (u == null || GetUnitTypeId(u) == 0)
      {
        return;
      }

      var has = GetUnitAbilityLevel(u, abilId) > 0;
      if (shown && !has)
      {
        UnitAddAbility(u, abilId);
      }
      else if (!shown && has)
      {
        UnitRemoveAbility(u, abilId);
      }
    }

    // place 0-11: the button's place on the card, from the top left; it gives the hotkey. icon: "" = the ability's own
    internal static void Text(int abilId, int place, string title, string text, string icon)
    {
      if (!_title.TryGetValue(abilId, out var oldTitle) || oldTitle != title)
      {
        _title[abilId] = title;
        BlzSetAbilityTooltip(abilId, title + (place >= 0 ? " [|cffffcc00" + _keys[place] + "|r]" : ""), 0);
      }

      if (!_text.TryGetValue(abilId, out var oldText) || oldText != text)
      {
        _text[abilId] = text;
        BlzSetAbilityExtendedTooltip(abilId, text, 0);
      }

      if (icon != "" && (!_icon.TryGetValue(abilId, out var oldIcon) || oldIcon != icon))
      {
        _icon[abilId] = icon;
        BlzSetAbilityIcon(abilId, icon);
      }
    }

    // opens a building's buttons for its player without moving his camera
    internal static void OpenCard(unit u)
    {
      if (u != null && GetUnitTypeId(u) != 0 && GetLocalPlayer() == AdventurerState.Owner)
      {
        ClearSelection();
        SelectUnit(u, true);
      }
    }

    private static void OnCast()
    {
      var id = GetSpellAbilityId();
      if (AdventurerState.IsHuman && _click.TryGetValue(id, out var run))
      {
        run(new ButtonClick { Building = GetTriggerUnit(), Index = _index[id] });
      }
    }

    private static void OnSelect()
    {
      if (!AdventurerState.IsHuman)
      {
        return;
      }

      var selected = new ButtonClick { Building = GetTriggerUnit() };
      for (var i = 0; i < _onSelect.Count; i++)
      {
        _onSelect[i](selected);
      }
    }
  }
}

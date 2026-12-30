using System;
using System.Collections.Generic;
using WarcraftLegacies.Source.Ai;

namespace WarcraftLegacies.Source.ShatteredLegacies.Adventurer.Contracts
{
  // 0.89.0: Lightweight per-player modal dialog helper.
  // For the clients of contracts (Brann has buttons on his buildings since 0.89.2): creates one dialog per player,
  // destroys dialog and trigger cleanly on click or close so no handles leak.
  internal static class MenuDialog
  {
    private static Dictionary<int, dialog> _dialogs = new();
    private static Dictionary<int, trigger> _triggers = new();

    private const int PerPage = 9; // a dialog shows about twelve buttons; the rest is there but nobody can reach it

    internal static void Show(player p, string title, List<string> labels, Action<int> onPick) => ShowFrom(p, title, labels, onPick, 0);

    private static void ShowFrom(player p, string title, List<string> labels, Action<int> onPick, int from)
    {
      if (p == null || labels == null)
      {
        return;
      }

      var pid = GetPlayerId(p);
      Close(p);

      var d = DialogCreate();
      DialogSetMessage(d, title);
      var buttons = new List<button>();
      for (var i = from; i < labels.Count && i < from + PerPage; i++)
      {
        buttons.Add(DialogAddButton(d, labels[i], 0));
      }

      var more = labels.Count > PerPage ? DialogAddButton(d, "More ...", 0) : null;
      var cancel = DialogAddButton(d, "Close", 27);
      var trig = CreateTrigger();
      _dialogs[pid] = d;
      _triggers[pid] = trig;

      TriggerRegisterDialogEvent(trig, d);
      TriggerAddAction(trig, () => AiApi.Safe("brann menu dialog", () =>
      {
        var clicked = GetClickedButton();
        var picked = -1;
        if (clicked != cancel)
        {
          for (var i = 0; i < buttons.Count; i++)
          {
            if (buttons[i] == clicked)
            {
              picked = from + i;
              break;
            }
          }
        }

        Close(p);
        if (more != null && clicked == more)
        {
          ShowFrom(p, title, labels, onPick, from + PerPage < labels.Count ? from + PerPage : 0);
          return;
        }

        if (picked >= 0 && onPick != null)
        {
          onPick(picked);
        }
      }));

      DialogDisplay(p, d, true);
    }

    internal static void Close(player p)
    {
      if (p == null)
      {
        return;
      }

      var pid = GetPlayerId(p);
      if (_dialogs.TryGetValue(pid, out var d) && d != null)
      {
        DialogDisplay(p, d, false);
        DialogClear(d);
        DialogDestroy(d);
      }

      _dialogs.Remove(pid);

      if (_triggers.TryGetValue(pid, out var t) && t != null)
      {
        DisableTrigger(t);
        AdventurerUtil.Defer("brann menu trig rm", () => DestroyTrigger(t));
      }

      _triggers.Remove(pid);
    }

    internal static void CloseAll()
    {
      var pids = new List<int>(_dialogs.Keys);
      for (var i = 0; i < pids.Count; i++)
      {
        Close(Player(pids[i]));
      }
    }
  }
}

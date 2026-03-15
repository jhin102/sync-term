using System.Collections.Generic;

namespace SyncTerm;

public class InputRouter
{
    private readonly List<TerminalPaneControl> _panes = new();

    public bool BroadcastEnabled { get; set; }

    public TerminalPaneControl? ActivePane { get; private set; }

    public void RegisterPane(TerminalPaneControl pane)
    {
        if (!_panes.Contains(pane))
            _panes.Add(pane);
    }

    public void UnregisterPane(TerminalPaneControl pane)
    {
        _panes.Remove(pane);
        if (ReferenceEquals(ActivePane, pane))
            ActivePane = null;
    }

    public void SetActivePane(TerminalPaneControl pane)
    {
        ActivePane = pane;
    }

    public void SendInput(string text)
    {
        if (BroadcastEnabled)
        {
            foreach (var pane in _panes)
            {
                pane.ReceiveBroadcastInput(text);
            }
        }
        else
        {
            ActivePane?.ReceiveBroadcastInput(text);
        }
    }
}

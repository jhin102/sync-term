using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SyncTerm;

/// <summary>
/// MainWindow — Pane 트리 관리 담당 (partial).
/// Pane 생성·등록·분할·닫기, 트리 순회 로직을 포함합니다.
/// </summary>
public partial class MainWindow
{
    private int _paneCounter;

    // ── Pane 생성 / 등록 ──

    private TerminalPaneControl CreatePane()
    {
        _paneCounter++;
        var pane = new TerminalPaneControl { Title = $"PowerShell {_paneCounter}" };
        pane.PaneActivated += OnPaneActivated;
        pane.CommandSubmitted += OnCommandSubmitted;
        pane.PaneCloseRequested += OnPaneCloseRequested;
        _inputRouter.RegisterPane(pane);
        pane.IsBroadcasting = _inputRouter.BroadcastEnabled;
        return pane;
    }

    private void UnregisterPane(TerminalPaneControl pane)
    {
        pane.PaneActivated -= OnPaneActivated;
        pane.CommandSubmitted -= OnCommandSubmitted;
        pane.PaneCloseRequested -= OnPaneCloseRequested;
        _inputRouter.UnregisterPane(pane);
    }

    // ── 분할 버튼 클릭 ──

    private void OnVerticalSplitClick(object sender, RoutedEventArgs e)
        => SplitActive(Orientation.Horizontal);

    private void OnHorizontalSplitClick(object sender, RoutedEventArgs e)
        => SplitActive(Orientation.Vertical);

    // ── 분할 ──

    internal void SplitActive(Orientation orientation)
    {
        if (_activePane == null) return;

        var pane = _activePane;
        var parent = VisualTreeHelper.GetParent(pane);
        int savedRow = 0, savedCol = 0;

        // WPF는 요소의 부모가 하나만 허용 → 기존 부모에서 먼저 분리
        if (parent is Border border)
        {
            border.Child = null;
        }
        else if (parent is Grid grid)
        {
            savedRow = Grid.GetRow(pane);
            savedCol = Grid.GetColumn(pane);
            grid.Children.Remove(pane);
        }
        else
        {
            return;
        }

        var newPane = CreatePane();
        var splitGrid = CreateSplitGrid(pane, newPane, orientation);

        if (parent is Border b)
        {
            b.Child = splitGrid;
        }
        else if (parent is Grid g)
        {
            Grid.SetRow(splitGrid, savedRow);
            Grid.SetColumn(splitGrid, savedCol);
            g.Children.Add(splitGrid);
        }

        newPane.StartSession();
        SetActivePane(newPane);
        Dispatcher.BeginInvoke(
            new Action(() => newPane.FocusTerminal()),
            System.Windows.Threading.DispatcherPriority.Input);
    }

    private static Grid CreateSplitGrid(UIElement first, UIElement second, Orientation orientation)
    {
        var grid = new Grid();
        var splitter = new GridSplitter
        {
            Background = new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44)),
            ShowsPreview = false,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        if (orientation == Orientation.Horizontal)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(first, 0);
            Grid.SetColumn(splitter, 1);
            Grid.SetColumn(second, 2);
            splitter.Width = 4;
        }
        else
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(4) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Grid.SetRow(first, 0);
            Grid.SetRow(splitter, 1);
            Grid.SetRow(second, 2);
            splitter.Height = 4;
        }

        grid.Children.Add(first);
        grid.Children.Add(splitter);
        grid.Children.Add(second);
        return grid;
    }

    private void ReplaceInParent(UIElement oldElement, UIElement newElement)
    {
        var parent = VisualTreeHelper.GetParent(oldElement);

        if (parent is Border border)
        {
            border.Child = newElement;
        }
        else if (parent is Grid grid)
        {
            var row = Grid.GetRow(oldElement);
            var col = Grid.GetColumn(oldElement);
            grid.Children.Remove(oldElement);
            Grid.SetRow(newElement, row);
            Grid.SetColumn(newElement, col);
            grid.Children.Add(newElement);
        }
    }

    // ── Pane 닫기 ──

    private void OnPaneCloseRequested(object? sender, EventArgs e)
    {
        if (sender is TerminalPaneControl pane) ClosePane(pane);
    }

    private void ClosePane(TerminalPaneControl pane)
    {
        var parent = VisualTreeHelper.GetParent(pane);
        if (parent is Border) return; // 마지막 남은 Pane은 닫지 않음

        if (parent is not Grid splitGrid) return;

        UIElement? sibling = null;
        foreach (UIElement child in splitGrid.Children)
        {
            if (!ReferenceEquals(child, pane) && child is not GridSplitter)
            {
                sibling = child;
                break;
            }
        }

        if (sibling == null) return;

        UnregisterPane(pane);
        _ = pane.StopSessionAsync();

        splitGrid.Children.Remove(sibling);
        ReplaceInParent(splitGrid, sibling);

        var nextPane = FindFirstPane(sibling) ?? GetAllPanes().FirstOrDefault();
        if (nextPane != null)
        {
            SetActivePane(nextPane);
            Dispatcher.BeginInvoke(
                new Action(() => nextPane.FocusTerminal()),
                System.Windows.Threading.DispatcherPriority.Input);
        }
    }

    // ── Pane 수집 (비주얼 트리 순회) ──

    internal IEnumerable<TerminalPaneControl> GetAllPanes()
    {
        if (PaneRoot.Child is UIElement root)
            return CollectPanes(root);
        return [];
    }

    private static IEnumerable<TerminalPaneControl> CollectPanes(UIElement element)
    {
        if (element is TerminalPaneControl p) return [p];

        if (element is Grid g)
        {
            var result = new List<TerminalPaneControl>();
            foreach (UIElement child in g.Children)
                result.AddRange(CollectPanes(child));
            return result;
        }

        return [];
    }

    private static TerminalPaneControl? FindFirstPane(UIElement element)
    {
        if (element is TerminalPaneControl p) return p;
        if (element is Grid g)
        {
            foreach (UIElement child in g.Children)
            {
                var found = FindFirstPane(child);
                if (found != null) return found;
            }
        }
        return null;
    }
}

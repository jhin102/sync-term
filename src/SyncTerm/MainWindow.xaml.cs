using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SyncTerm;

/// <summary>
/// MainWindow — 코어 담당 (partial).
/// 초기화·Pane 활성화·브로드캐스트 조율·윈도우 컨트롤·전역 단축키를 포함합니다.
/// Pane 트리 관리는 MainWindow.PaneManager.cs 를 참고하세요.
/// </summary>
public partial class MainWindow : Window
{
    private readonly InputRouter _inputRouter;
    private TerminalPaneControl? _activePane;

    public MainWindow()
    {
        InitializeComponent();
        _inputRouter = new InputRouter();

        var firstPane = CreatePane();
        PaneRoot.Child = firstPane;
        firstPane.StartSession();
        SetActivePane(firstPane);
    }

    // ── Pane 이벤트 ──

    private void OnPaneActivated(object? sender, EventArgs e)
    {
        if (sender is TerminalPaneControl pane) SetActivePane(pane);
    }

    private void OnCommandSubmitted(string command) => _inputRouter.SendInput(command);

    private void SetActivePane(TerminalPaneControl pane)
    {
        // 이전 활성 pane의 브로드캐스트 이벤트 구독 해제
        if (_activePane != null)
        {
            _activePane.UserTextInput -= OnUserTextInput;
            _activePane.UserBackspace -= OnUserBackspace;
            _activePane.UserInputCleared -= OnUserInputCleared;
        }

        _activePane = pane;
        _inputRouter.SetActivePane(pane);

        pane.UserTextInput += OnUserTextInput;
        pane.UserBackspace += OnUserBackspace;
        pane.UserInputCleared += OnUserInputCleared;

        foreach (var p in GetAllPanes())
            p.IsActive = ReferenceEquals(p, pane);
    }

    // ── 실시간 브로드캐스트 핸들러 ──

    private void OnUserTextInput(string text)
    {
        if (!_inputRouter.BroadcastEnabled) return;
        foreach (var p in GetAllPanes())
            if (!ReferenceEquals(p, _activePane))
                p.MirrorTypeText(text);
    }

    private void OnUserBackspace()
    {
        if (!_inputRouter.BroadcastEnabled) return;
        foreach (var p in GetAllPanes())
            if (!ReferenceEquals(p, _activePane))
                p.MirrorDeleteChar();
    }

    private void OnUserInputCleared()
    {
        if (!_inputRouter.BroadcastEnabled) return;
        foreach (var p in GetAllPanes())
            if (!ReferenceEquals(p, _activePane))
                p.MirrorClearInput();
    }

    // ── 브로드캐스트 토글 ──

    private void OnBroadcastToggled(object sender, RoutedEventArgs e)
    {
        var enabled = BroadcastToggle.IsChecked == true;
        _inputRouter.BroadcastEnabled = enabled;
        BroadcastLabel.Text = enabled ? "Broadcast ON" : "Broadcast OFF";
        foreach (var p in GetAllPanes())
            p.IsBroadcasting = enabled;
    }

    // ── 윈도우 컨트롤 ──

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
        => WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        var isMax = WindowState == WindowState.Maximized;
        MaximizeIcon.Text = isMax ? "\uE923" : "\uE922";
        MaximizeButton.ToolTip = isMax ? "복원" : "최대화";
    }

    // ── 전역 단축키 ──

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var mods = Keyboard.Modifiers;
        var isAlt = (mods & ModifierKeys.Alt) != 0;
        var isShift = (mods & ModifierKeys.Shift) != 0;
        var isCtrl = (mods & ModifierKeys.Control) != 0;

        if ((isAlt || isCtrl) && isShift && key is Key.OemPlus or Key.Add)
        {
            SplitActive(Orientation.Horizontal);
            e.Handled = true;
            return;
        }

        if ((isAlt || isCtrl) && isShift && key is Key.OemMinus or Key.Subtract)
        {
            SplitActive(Orientation.Vertical);
            e.Handled = true;
            return;
        }

        if (isCtrl && isShift && key == Key.B)
        {
            BroadcastToggle.IsChecked = !BroadcastToggle.IsChecked;
            e.Handled = true;
            return;
        }

        if (isAlt && !isShift && key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            MoveFocusToAdjacentPane(key);
            e.Handled = true;
        }
    }

    private void MoveFocusToAdjacentPane(Key direction)
    {
        var all = GetAllPanes().ToList();
        if (all.Count == 0) return;

        var index = _activePane is null ? 0 : all.IndexOf(_activePane);
        if (index < 0) index = 0;

        var next = direction is Key.Right or Key.Down
            ? (index + 1) % all.Count
            : (index - 1 + all.Count) % all.Count;

        var target = all[next];
        SetActivePane(target);
        Dispatcher.BeginInvoke(
            new Action(() => target.FocusTerminal()),
            System.Windows.Threading.DispatcherPriority.Input);
    }
}

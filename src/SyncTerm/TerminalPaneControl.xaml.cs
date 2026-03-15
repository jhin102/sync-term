using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using SyncTerm.Rendering;
using SyncTerm.Terminal;

namespace SyncTerm;

/// <summary>
/// 단일 터미널 창(Pane)을 나타내는 UserControl.
/// 세션 생명주기·이벤트·UI 상태를 관리하며,
/// 입력(Input.cs)과 출력(Output.cs)은 partial 파일로 분리됩니다.
/// </summary>
public partial class TerminalPaneControl : UserControl
{
    private ITerminalSession? _session;
    private bool _documentInitialized;

    // 사용자가 타이핑 중인 Run — TextPointer 버그 없이 직접 편집
    private readonly Run _inputRun = new()
    {
        Foreground = new SolidColorBrush(TerminalTheme.InputFg)
    };

    // 상태 유지 ANSI 파서 (Output.cs에서 사용)
    private readonly AnsiParser _ansiParser = new();

    // ── DependencyProperties ──

    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(TerminalPaneControl),
            new PropertyMetadata(false, (d, _) => (d as TerminalPaneControl)?.UpdateBorderStyle()));

    public static readonly DependencyProperty IsBroadcastingProperty =
        DependencyProperty.Register(nameof(IsBroadcasting), typeof(bool), typeof(TerminalPaneControl),
            new PropertyMetadata(false, (d, _) => (d as TerminalPaneControl)?.UpdateBorderStyle()));

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public bool IsBroadcasting
    {
        get => (bool)GetValue(IsBroadcastingProperty);
        set => SetValue(IsBroadcastingProperty, value);
    }

    public string Title
    {
        get => PaneTitle.Text;
        set => PaneTitle.Text = value;
    }

    // ── 이벤트 ──

    public event EventHandler? PaneActivated;
    public event Action<string>? CommandSubmitted;
    public event EventHandler? PaneCloseRequested;

    // 활성 pane → MainWindow → 비활성 pane으로 실시간 브로드캐스트
    public event Action<string>? UserTextInput;
    public event Action? UserBackspace;
    public event Action? UserInputCleared;

    // ── 생성자 ──

    public TerminalPaneControl()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => EnsureDocumentReady();

    // ── 세션 관리 (MainWindow에서 명시적 호출) ──

    /// <summary>PowerShell 세션을 시작합니다. 비주얼 트리에 추가된 후 호출하세요.</summary>
    public void StartSession()
    {
        if (_session is not null) return;
        EnsureDocumentReady();
        _session = new ConptyTerminalSession();
        _session.OutputReceived += OnOutputReceived;
        _ = _session.StartAsync("powershell.exe");
    }

    /// <summary>세션을 종료합니다. Pane 닫기 시 명시적으로 호출하세요.</summary>
    public async Task StopSessionAsync()
    {
        var s = _session;
        _session = null; // 먼저 null → 이후 OnOutputReceived에서 안전하게 무시됨
        if (s is not null)
            await s.DisposeAsync();
    }

    internal void EnsureDocumentReady()
    {
        if (_documentInitialized) return;
        _documentInitialized = true;

        TerminalRichBox.Document.Blocks.Clear();
        var para = new Paragraph { Margin = new Thickness(0) };
        para.Inlines.Add(_inputRun);
        TerminalRichBox.Document.Blocks.Add(para);
    }

    // ── 포커스 ──

    /// <summary>터미널 입력 영역(RichTextBox)에 키보드 포커스를 부여합니다.</summary>
    public void FocusTerminal() => TerminalRichBox.Focus();

    // ── 브로드캐스트 수신 (비활성 pane에 적용) ──

    public void MirrorTypeText(string text)
    {
        _inputRun.Text += text;
        TerminalRichBox.ScrollToEnd();
    }

    public void MirrorDeleteChar()
    {
        if (_inputRun.Text.Length > 0)
            _inputRun.Text = _inputRun.Text[..^1];
    }

    public void MirrorClearInput() => _inputRun.Text = string.Empty;

    public void ReceiveBroadcastInput(string text) => _ = _session?.WriteAsync(text);

    // ── UI 상태 ──

    private void UpdateBorderStyle()
    {
        if (IsBroadcasting)
        {
            PaneBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(0xE7, 0x48, 0x56));
            PaneBorder.BorderThickness = new Thickness(2);
            PaneHeader.Background = new SolidColorBrush(Color.FromRgb(0x4B, 0x10, 0x10));
        }
        else if (IsActive)
        {
            PaneBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(0x00, 0x7A, 0xCC));
            PaneBorder.BorderThickness = new Thickness(2);
            PaneHeader.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x3A, 0x5F));
        }
        else
        {
            PaneBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(0x3C, 0x3C, 0x3C));
            PaneBorder.BorderThickness = new Thickness(1);
            PaneHeader.Background = new SolidColorBrush(Color.FromRgb(0x25, 0x25, 0x26));
        }
    }

    // ── 마우스 / 닫기 ──

    private void OnPaneMouseDown(object sender, MouseButtonEventArgs e)
    {
        PaneActivated?.Invoke(this, EventArgs.Empty);
        TerminalRichBox.Focus();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
        => PaneCloseRequested?.Invoke(this, EventArgs.Empty);
}

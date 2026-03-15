using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using SyncTerm.Input;
using SyncTerm.Rendering;

namespace SyncTerm;

/// <summary>
/// TerminalPaneControl — 키보드 입력 처리 담당 (partial).
/// 사용자의 키 입력을 받아 _inputRun 편집 및 명령어 제출을 처리합니다.
/// </summary>
public partial class TerminalPaneControl
{
    private readonly CommandHistory _commandHistory = new();

    // ── 키 입력 이벤트 ──

    private void OnTerminalKeyDown(object sender, KeyEventArgs e)
    {
        if (_session is null) return;

        var mods = Keyboard.Modifiers;
        var isCtrl = (mods & ModifierKeys.Control) != 0;
        var isShift = (mods & ModifierKeys.Shift) != 0;

        if (isCtrl)
        {
            switch (e.Key)
            {
                case Key.C:
                    var selected = new TextRange(
                        TerminalRichBox.Selection.Start,
                        TerminalRichBox.Selection.End).Text;
                    if (string.IsNullOrEmpty(selected))
                    {
                        _ = _session.WriteAsync("\x03");
                        e.Handled = true;
                    }
                    return;

                case Key.L:
                    _ = _session.WriteAsync("\x0C");
                    ClearDocument();
                    e.Handled = true;
                    return;

                case Key.D:
                    _ = _session.WriteAsync("\x04");
                    e.Handled = true;
                    return;

                case Key.V:
                    if (Clipboard.ContainsText())
                    {
                        TypeText(Clipboard.GetText());
                        e.Handled = true;
                    }
                    return;
            }
        }

        switch (e.Key)
        {
            case Key.Enter:
                e.Handled = true;
                SubmitCurrentInput();
                return;

            case Key.Space:
                e.Handled = true;
                TypeText(" ");
                return;

            case Key.Tab:
                e.Handled = true;
                _ = _session.WriteAsync(isShift ? "\x1B[Z" : "\t");
                return;

            case Key.Up:
                e.Handled = true;
                var older = _commandHistory.NavigateBack();
                if (older != null)
                {
                    _inputRun.Text = older;
                    TerminalRichBox.CaretPosition = TerminalRichBox.Document.ContentEnd;
                }
                return;

            case Key.Down:
                e.Handled = true;
                _inputRun.Text = _commandHistory.NavigateForward();
                TerminalRichBox.CaretPosition = TerminalRichBox.Document.ContentEnd;
                return;

            case Key.Back:
                e.Handled = true;
                DeleteLastChar();
                return;

            case Key.Home:
                e.Handled = true;
                TerminalRichBox.CaretPosition =
                    _inputRun.ContentStart ?? TerminalRichBox.Document.ContentEnd;
                return;

            case Key.End:
                e.Handled = true;
                TerminalRichBox.CaretPosition = TerminalRichBox.Document.ContentEnd;
                return;

            case Key.Escape:
                e.Handled = true;
                _inputRun.Text = string.Empty;
                _commandHistory.Reset();
                return;
        }
    }

    private void OnTerminalTextInput(object sender, TextCompositionEventArgs e)
    {
        if (_session is null || string.IsNullOrEmpty(e.Text)) return;
        e.Handled = true;
        TypeText(e.Text);
        _commandHistory.Reset();
    }

    // ── 입력 핵심 메서드 ──

    private void TypeText(string text)
    {
        _inputRun.Text += text;
        TerminalRichBox.ScrollToEnd();
        TerminalRichBox.CaretPosition = TerminalRichBox.Document.ContentEnd;
        UserTextInput?.Invoke(text);
    }

    private void DeleteLastChar()
    {
        if (_inputRun.Text.Length == 0) return;
        _inputRun.Text = _inputRun.Text[..^1];
        TerminalRichBox.ScrollToEnd();
        UserBackspace?.Invoke();
    }

    private void SubmitCurrentInput()
    {
        var command = _inputRun.Text;

        _commandHistory.Add(command);

        // 프롬프트 줄에 명령어를 고정(freeze) — Enter 후에도 화면에 남음
        if (_inputRun.Parent is Paragraph inputPara && !string.IsNullOrEmpty(command))
        {
            var frozen = new Run(command)
            {
                Foreground = new SolidColorBrush(TerminalTheme.InputFg)
            };
            inputPara.Inlines.InsertBefore(_inputRun, frozen);
        }

        _inputRun.Text = string.Empty;
        _lastSubmittedCommand = string.IsNullOrWhiteSpace(command) ? null : command.Trim();

        _commandHistory.Reset();
        UserInputCleared?.Invoke();

        // clear / cls: 클라이언트에서 즉시 화면 클리어
        var cmd = command.Trim();
        if (cmd.Equals("clear", System.StringComparison.OrdinalIgnoreCase) ||
            cmd.Equals("cls", System.StringComparison.OrdinalIgnoreCase))
        {
            ClearDocument();
        }

        CommandSubmitted?.Invoke(command + "\r\n");
    }
}

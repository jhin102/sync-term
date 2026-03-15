using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using SyncTerm.Rendering;

namespace SyncTerm;

/// <summary>
/// TerminalPaneControl — 출력 렌더링 담당 (partial).
/// ConPTY 출력을 받아 ANSI 파싱 후 RichTextBox에 표시합니다.
/// </summary>
public partial class TerminalPaneControl
{
    // PSReadLine이 에코로 붙이는 ">> " 접두사 라인 제거 (공백 없는 ">>"도 처리)
    private static readonly Regex PsReadLinePromptRegex = new(
        @"^>> ?[^\n]*",
        RegexOptions.Compiled | RegexOptions.Multiline);

    // ESC[row;1H (열 1 커서 이동) → \n 변환; 다른 위치는 AnsiParser가 제거
    private static readonly Regex CursorPosRegex = new(
        @"\x1B\[\d+;1H",
        RegexOptions.Compiled);

    // C0 제어 문자(\r\n\t 제외) 제거
    private static readonly Regex ControlCharRegex = new(
        @"[\u0000-\u0008\u000B\u000C\u000E-\u001F\u007F]",
        RegexOptions.Compiled);

    // SubmitCurrentInput(Input.cs)에서 설정 → AppendStyledChunk에서 echo 억제에 사용
    private string? _lastSubmittedCommand;

    // ── 출력 수신 ──

    private void OnOutputReceived(string raw)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => OnOutputReceived(raw));
            return;
        }

        if (raw.Contains("\x1B[2J"))
        {
            ClearDocument();
            return;
        }

        DetachInputRun();
        AppendColoredText(raw);
        AttachInputRun();

        TerminalRichBox.ScrollToEnd();
        TerminalRichBox.CaretPosition = TerminalRichBox.Document.ContentEnd;
    }

    // ── _inputRun 분리 / 재부착 ──

    private void DetachInputRun()
    {
        if (_inputRun.Parent is Paragraph p)
            p.Inlines.Remove(_inputRun);
    }

    private void AttachInputRun()
    {
        var doc = TerminalRichBox.Document;

        // 마지막 빈 단락 + 바로 앞 단락이 "> " 로 끝나면
        // 빈 단락을 제거하고 프롬프트 줄에 _inputRun을 붙임 (커서가 한 줄 내려가는 문제 방지)
        if (doc.Blocks.LastBlock is Paragraph emptyPara
            && emptyPara.Inlines.Count == 0
            && emptyPara.PreviousBlock is Paragraph promptPara)
        {
            var text = new TextRange(promptPara.ContentStart, promptPara.ContentEnd).Text;
            if (text.TrimEnd().EndsWith(">"))
            {
                doc.Blocks.Remove(emptyPara);
                promptPara.Inlines.Add(_inputRun);
                return;
            }
        }

        if (doc.Blocks.LastBlock is not Paragraph para)
        {
            para = new Paragraph { Margin = new Thickness(0) };
            doc.Blocks.Add(para);
        }

        para.Inlines.Add(_inputRun);
    }

    // ── 문서 클리어 ──

    internal void ClearDocument()
    {
        DetachInputRun();
        TerminalRichBox.Document.Blocks.Clear();

        var para = new Paragraph { Margin = new Thickness(0) };
        para.Inlines.Add(_inputRun);
        TerminalRichBox.Document.Blocks.Add(para);

        _inputRun.Text = string.Empty;
        _ansiParser.Reset();
    }

    // ── ANSI 파싱 → RichTextBox 삽입 ──

    private void AppendColoredText(string raw)
    {
        // VT 커서 위치 시퀀스를 줄바꿈으로 변환 후 BOM 제거
        raw = CursorPosRegex.Replace(raw, "\n");
        raw = raw.Replace("\uFEFF", string.Empty);

        var doc = TerminalRichBox.Document;

        Paragraph GetOrCreateLast()
        {
            if (doc.Blocks.LastBlock is Paragraph p) return p;
            var np = new Paragraph { Margin = new Thickness(0) };
            doc.Blocks.Add(np);
            return np;
        }

        var para = GetOrCreateLast();

        foreach (var chunk in _ansiParser.Parse(raw))
            para = AppendStyledChunk(para, chunk);
    }

    private Paragraph AppendStyledChunk(Paragraph para, StyledChunk chunk)
    {
        var text = chunk.Text
            .Replace("\r\n", "\n")
            .Replace("\r", "\n");

        text = ControlCharRegex.Replace(text, string.Empty);
        text = PsReadLinePromptRegex.Replace(text, string.Empty);

        if (string.IsNullOrEmpty(text)) return para;

        var lines = text.Split('\n');

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];

            // echo 억제: 방금 제출한 명령어와 동일한 줄 건너뜀
            if (_lastSubmittedCommand != null && line.TrimEnd() == _lastSubmittedCommand)
            {
                _lastSubmittedCommand = null;
                continue;
            }

            if (i > 0)
            {
                var currentEmpty = para.Inlines.Count == 0;
                var lineEmpty = string.IsNullOrEmpty(line);

                // 연속된 빈 줄 합치기
                if (currentEmpty && lineEmpty) continue;

                if (!currentEmpty)
                {
                    para = new Paragraph { Margin = new Thickness(0) };
                    TerminalRichBox.Document.Blocks.Add(para);
                }
            }

            if (string.IsNullOrEmpty(line)) continue;

            var run = new Run(line)
            {
                Foreground = new SolidColorBrush(chunk.Foreground),
                FontWeight = chunk.Bold ? FontWeights.Bold : FontWeights.Normal
            };

            if (chunk.Background.HasValue)
                run.Background = new SolidColorBrush(chunk.Background.Value);

            para.Inlines.Add(run);
        }

        return para;
    }
}

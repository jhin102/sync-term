using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace SyncTerm.Rendering;

/// <summary>파싱된 텍스트 청크 — 텍스트와 스타일 정보를 함께 담습니다.</summary>
public readonly record struct StyledChunk(
    string Text,
    Color Foreground,
    Color? Background,
    bool Bold);

/// <summary>
/// 상태를 유지하는 ANSI/VT 시퀀스 파서.
/// 연속 호출 간 SGR(색상·스타일) 상태를 보존합니다.
/// </summary>
public sealed class AnsiParser
{
    private static readonly Regex AnsiRegex = new(
        @"\x1B\[([0-9;?]*)([A-Za-z])" +
        @"|\x1B\]([^\a]*)\a" +
        @"|\x1B([A-Za-z\[\]()])",
        RegexOptions.Compiled);

    private Color _fg = TerminalTheme.DefaultFg;
    private Color? _bg;
    private bool _bold;

    /// <summary>현재 색상 상태를 기본값으로 초기화합니다.</summary>
    public void Reset()
    {
        _fg = TerminalTheme.DefaultFg;
        _bg = null;
        _bold = false;
    }

    /// <summary>
    /// 입력 문자열을 파싱해 <see cref="StyledChunk"/> 목록을 반환합니다.
    /// ANSI 시퀀스는 상태를 갱신하고 출력에서 제거됩니다.
    /// </summary>
    public IReadOnlyList<StyledChunk> Parse(string text)
    {
        var chunks = new List<StyledChunk>();
        var pos = 0;

        foreach (Match m in AnsiRegex.Matches(text))
        {
            if (m.Index > pos)
                TryAddChunk(chunks, text[pos..m.Index]);

            if (!string.IsNullOrEmpty(m.Groups[2].Value))
                ApplySgr(m.Groups[1].Value, m.Groups[2].Value[0]);

            pos = m.Index + m.Length;
        }

        if (pos < text.Length)
            TryAddChunk(chunks, text[pos..]);

        return chunks;
    }

    private void TryAddChunk(List<StyledChunk> list, string text)
    {
        if (!string.IsNullOrEmpty(text))
            list.Add(new StyledChunk(text, _fg, _bg, _bold));
    }

    // ── SGR (Select Graphic Rendition) 처리 ──

    private void ApplySgr(string paramStr, char command)
    {
        if (command != 'm') return;

        var parts = paramStr.Split(';');
        var i = 0;

        while (i < parts.Length)
        {
            if (!int.TryParse(parts[i], out var code)) code = 0;

            switch (code)
            {
                case 0:
                    _fg = TerminalTheme.DefaultFg;
                    _bg = null;
                    _bold = false;
                    break;
                case 1: _bold = true; break;
                case 22: _bold = false; break;

                case >= 30 and <= 37: _fg = TerminalTheme.Ansi16[code - 30]; break;
                case 39: _fg = TerminalTheme.DefaultFg; break;

                case >= 40 and <= 47: _bg = TerminalTheme.Ansi16[code - 40]; break;
                case 49: _bg = null; break;

                case >= 90 and <= 97: _fg = TerminalTheme.Ansi16[code - 90 + 8]; break;
                case >= 100 and <= 107: _bg = TerminalTheme.Ansi16[code - 100 + 8]; break;

                // 256색 전경 (ESC[38;5;Nm)
                case 38 when i + 2 < parts.Length && parts[i + 1] == "5":
                    if (int.TryParse(parts[i + 2], out var fg256))
                        _fg = TerminalTheme.Get256Color(fg256);
                    i += 2;
                    break;

                // 256색 배경 (ESC[48;5;Nm)
                case 48 when i + 2 < parts.Length && parts[i + 1] == "5":
                    if (int.TryParse(parts[i + 2], out var bg256))
                        _bg = TerminalTheme.Get256Color(bg256);
                    i += 2;
                    break;
            }

            i++;
        }
    }
}

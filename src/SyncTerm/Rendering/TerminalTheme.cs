using System.Windows.Media;

namespace SyncTerm.Rendering;

/// <summary>터미널 색상 테마 상수 및 유틸리티 (Windows Terminal 기본 팔레트)</summary>
public static class TerminalTheme
{
    /// <summary>ANSI 16색 팔레트</summary>
    public static readonly Color[] Ansi16 =
    [
        Color.FromRgb(0x0C, 0x0C, 0x0C),  //  0 Black
        Color.FromRgb(0xC5, 0x0F, 0x1F),  //  1 Red
        Color.FromRgb(0x13, 0xA1, 0x0E),  //  2 Green
        Color.FromRgb(0xC1, 0x9C, 0x00),  //  3 Yellow
        Color.FromRgb(0x00, 0x37, 0xDA),  //  4 Blue
        Color.FromRgb(0x88, 0x17, 0x98),  //  5 Magenta
        Color.FromRgb(0x3A, 0x96, 0xDD),  //  6 Cyan
        Color.FromRgb(0xCC, 0xCC, 0xCC),  //  7 White
        Color.FromRgb(0x76, 0x76, 0x76),  //  8 Bright Black
        Color.FromRgb(0xE7, 0x48, 0x56),  //  9 Bright Red
        Color.FromRgb(0x16, 0xC6, 0x0C),  // 10 Bright Green
        Color.FromRgb(0xF9, 0xF1, 0xA5),  // 11 Bright Yellow
        Color.FromRgb(0x3B, 0x78, 0xFF),  // 12 Bright Blue
        Color.FromRgb(0xB4, 0x00, 0x9E),  // 13 Bright Magenta
        Color.FromRgb(0x61, 0xD6, 0xD6),  // 14 Bright Cyan
        Color.FromRgb(0xF2, 0xF2, 0xF2),  // 15 Bright White
    ];

    /// <summary>기본 전경색 (출력 텍스트)</summary>
    public static readonly Color DefaultFg = Color.FromRgb(0xCC, 0xCC, 0xCC);

    /// <summary>입력 텍스트 색 (사용자 타이핑 중인 글자)</summary>
    public static readonly Color InputFg = Color.FromRgb(0xF2, 0xF2, 0xF2);

    /// <summary>xterm 256색 팔레트에서 색상을 반환합니다.</summary>
    public static Color Get256Color(int idx)
    {
        if (idx < 16) return Ansi16[idx];

        if (idx < 232)
        {
            idx -= 16;
            var b = idx % 6; idx /= 6;
            var g = idx % 6; idx /= 6;
            var r = idx % 6;
            return Color.FromRgb((byte)(r * 51), (byte)(g * 51), (byte)(b * 51));
        }

        var gray = (byte)(8 + (idx - 232) * 10);
        return Color.FromRgb(gray, gray, gray);
    }
}

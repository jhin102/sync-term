using System;
using System.Collections.Generic;

namespace SyncTerm.Input;

/// <summary>
/// 터미널 명령어 히스토리를 관리합니다.
/// ↑/↓ 키를 통한 이전/다음 명령어 탐색을 지원합니다.
/// </summary>
public sealed class CommandHistory
{
    private const int MaxCapacity = 100;
    private readonly List<string> _entries = new();
    private int _index = -1;  // -1 = 현재 입력 중

    public int Count => _entries.Count;

    /// <summary>
    /// 명령어를 히스토리 최상단에 추가합니다.
    /// 빈 문자열이거나 직전 항목과 동일하면 무시합니다.
    /// </summary>
    public void Add(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return;
        if (_entries.Count > 0 && _entries[0] == command) return;

        _entries.Insert(0, command);
        if (_entries.Count > MaxCapacity)
            _entries.RemoveAt(MaxCapacity);
    }

    /// <summary>탐색 인덱스를 현재 입력 위치(-1)로 초기화합니다.</summary>
    public void Reset() => _index = -1;

    /// <summary>↑ 키: 더 오래된 명령어를 반환합니다. 히스토리가 없으면 null.</summary>
    public string? NavigateBack()
    {
        if (_entries.Count == 0) return null;
        _index = Math.Min(_index + 1, _entries.Count - 1);
        return _entries[_index];
    }

    /// <summary>↓ 키: 더 최근 명령어를 반환합니다. 현재 입력 위치이면 빈 문자열.</summary>
    public string NavigateForward()
    {
        _index = Math.Max(_index - 1, -1);
        return _index >= 0 ? _entries[_index] : string.Empty;
    }
}

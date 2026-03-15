# SyncTerm

Windows Terminal 스타일의 멀티 패널 터미널 에뮬레이터.  
**브로드캐스트 모드**를 통해 여러 패널에 동시에 명령어를 전송할 수 있습니다.

## 주요 기능

- **무제한 패널 분할** — 수직/수평 분할을 자유롭게 중첩
- **브로드캐스트 모드** — 모든 패널에 실시간으로 입력 동기화
- **ConPTY 기반 터미널** — Windows 네이티브 Pseudo Console API 사용
- **ANSI 색상 지원** — 16색 / 256색 / SGR 시퀀스 파싱
- **커스텀 타이틀바** — 기본 OS 타이틀바 제거, 네이티브 리사이즈·드래그·스냅 유지
- **명령어 히스토리** — ↑/↓ 키로 이전 명령어 탐색 (최대 100개)

## 요구 사항

- Windows 10 버전 1903 이상 (ConPTY 지원)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## 빌드 및 실행

```bash
cd src/SyncTerm
dotnet run
```

릴리즈 빌드:

```bash
dotnet publish -c Release -r win-x64 --self-contained
```

## 단축키

| 단축키 | 동작 |
|--------|------|
| `Alt+Shift+=` | 현재 패널을 **수직** 분할 |
| `Alt+Shift+-` | 현재 패널을 **수평** 분할 |
| `Alt+←/→/↑/↓` | 인접 패널로 포커스 이동 |
| `Ctrl+Shift+B` | 브로드캐스트 모드 토글 |
| `Ctrl+C` | 인터럽트 신호 전송 (선택 텍스트 있으면 복사) |
| `Ctrl+L` | 화면 클리어 |
| `Ctrl+D` | EOF 전송 |
| `Ctrl+V` | 클립보드 붙여넣기 |
| `Tab / Shift+Tab` | 자동완성 / 역방향 자동완성 |
| `↑ / ↓` | 명령어 히스토리 탐색 |
| `Escape` | 현재 입력 지우기 |
| `clear` / `cls` | 터미널 화면 클리어 |

## 프로젝트 구조

```
src/SyncTerm/
├── App.xaml / App.xaml.cs
├── MainWindow.xaml                  # UI 레이아웃, 커스텀 타이틀바
├── MainWindow.xaml.cs               # 초기화, 브로드캐스트 조율, 단축키
├── MainWindow.PaneManager.cs        # 패널 분할·닫기·트리 순회
├── InputRouter.cs                   # 입력 라우팅 (활성/브로드캐스트)
│
├── TerminalPaneControl.xaml         # 단일 패널 UI
├── TerminalPaneControl.xaml.cs      # 세션 생명주기, 이벤트, UI 상태
├── TerminalPaneControl.Input.cs     # 키보드 입력, 명령어 제출
├── TerminalPaneControl.Output.cs    # 출력 수신, ANSI → RichTextBox 렌더링
│
├── Rendering/
│   ├── TerminalTheme.cs             # ANSI 색상 팔레트, 256색 계산
│   └── AnsiParser.cs                # 상태 유지 ANSI/VT 파서 → StyledChunk
│
├── Input/
│   └── CommandHistory.cs            # 명령어 히스토리 (↑/↓ 탐색)
│
├── Terminal/
│   ├── ITerminalSession.cs          # 터미널 세션 추상화 인터페이스
│   └── ConptyTerminalSession.cs     # ConPTY 기반 구현체
│
└── Native/
    ├── PseudoConsoleApi.cs          # kernel32 P/Invoke 선언
    ├── PseudoConsole.cs             # ConPTY 래퍼
    ├── PseudoConsolePipe.cs         # 익명 파이프 래퍼
    └── ProcessInterop.cs            # 프로세스 생성 (CreateProcessW)
```

## 기술 스택

- **C# / WPF (.NET 8)**
- **Windows ConPTY** — `CreatePseudoConsole` / `ResizePseudoConsole`
- **WindowChrome** — 네이티브 창 동작 유지하면서 타이틀바 커스터마이징
- **Segoe MDL2 Assets** — 최소화·최대화·닫기 아이콘

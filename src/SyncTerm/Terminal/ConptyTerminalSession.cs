using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;
using SyncTerm.Native;

namespace SyncTerm.Terminal;

public sealed class ConptyTerminalSession : ITerminalSession
{
    private readonly int _cols;
    private readonly int _rows;

    private PseudoConsole? _pseudoConsole;
    private PseudoConsolePipe? _inputPipe;
    private PseudoConsolePipe? _outputPipe;
    private StreamWriter? _inputWriter;
    private Task? _readTask;
    private CancellationTokenSource? _cts;
    private Process? _process;

    public event Action<string>? OutputReceived;

    public ConptyTerminalSession(int cols = 120, int rows = 30)
    {
        _cols = cols;
        _rows = rows;
    }

    public async Task StartAsync(string shellExe)
    {
        if (_pseudoConsole is not null)
            return;

        _inputPipe = new PseudoConsolePipe();
        _outputPipe = new PseudoConsolePipe();

        _pseudoConsole = PseudoConsole.Create(
            _inputPipe.ReadSide,
            _outputPipe.WriteSide,
            _cols,
            _rows);

        var commandLine = $"{shellExe}";
        _process = ProcessInterop.StartAttachedToPseudoConsole(
            commandLine,
            _pseudoConsole.Handle);

        _cts = new CancellationTokenSource();

        _inputWriter = new StreamWriter(
            new FileStream(_inputPipe.WriteSide, FileAccess.Write, 4096, false),
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
        {
            AutoFlush = true
        };

        _readTask = Task.Run(() => ReadOutputLoopAsync(_cts.Token));

        await Task.CompletedTask;
    }

    private async Task ReadOutputLoopAsync(CancellationToken token)
    {
        if (_outputPipe is null)
            return;

        try
        {
            using var outputStream = new FileStream(
                _outputPipe.ReadSide,
                FileAccess.Read,
                4096,
                false);

            using var reader = new StreamReader(outputStream, Encoding.UTF8);

            var buffer = new char[4096];
            while (!token.IsCancellationRequested)
            {
                var read = await reader.ReadAsync(buffer, 0, buffer.Length);
                if (read <= 0)
                    break;

                var text = new string(buffer, 0, read);
                OutputReceived?.Invoke(text);
            }
        }
        catch (ObjectDisposedException)
        {
            // 세션이 종료되면서 스트림이 닫힌 경우 무시
        }
        catch (IOException)
        {
            // 파이프가 끊기는 등 I/O 오류는 세션 종료로 간주
        }
    }

    public async Task WriteAsync(string text)
    {
        if (_inputWriter is null)
            return;

        await _inputWriter.WriteAsync(text);
        await _inputWriter.FlushAsync();
    }

    public Task ResizeAsync(int cols, int rows)
    {
        _pseudoConsole?.Resize(cols, rows);
        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        _cts?.Cancel();

        if (_readTask is not null)
        {
            try
            {
                await _readTask.ConfigureAwait(false);
            }
            catch
            {
                // 무시
            }
        }

        try
        {
            if (_process is { HasExited: false })
            {
                _process.Kill(true);
            }
        }
        catch
        {
            // 무시
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();

        _inputWriter?.Dispose();
        _outputPipe?.Dispose();
        _inputPipe?.Dispose();
        _pseudoConsole?.Dispose();
        _process?.Dispose();

        _cts?.Dispose();
    }
}

using System;
using System.Threading.Tasks;

namespace SyncTerm.Terminal;

public interface ITerminalSession : IAsyncDisposable
{
    event Action<string>? OutputReceived;

    Task StartAsync(string shellExe);

    Task WriteAsync(string text);

    Task ResizeAsync(int cols, int rows);

    Task StopAsync();
}

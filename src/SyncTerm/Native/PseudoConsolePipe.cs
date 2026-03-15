using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace SyncTerm.Native;

internal sealed class PseudoConsolePipe : IDisposable
{
    public SafeFileHandle ReadSide { get; }
    public SafeFileHandle WriteSide { get; }

    public PseudoConsolePipe()
    {
        if (!PseudoConsoleApi.CreatePipe(out var readSide, out var writeSide, IntPtr.Zero, 0))
        {
            throw new InvalidOperationException("Could not create pipe");
        }

        ReadSide = readSide;
        WriteSide = writeSide;
    }

    public void Dispose()
    {
        ReadSide?.Dispose();
        WriteSide?.Dispose();
        GC.SuppressFinalize(this);
    }
}

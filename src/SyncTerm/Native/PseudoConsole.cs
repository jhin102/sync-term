using System;
using Microsoft.Win32.SafeHandles;

namespace SyncTerm.Native;

internal sealed class PseudoConsole : IDisposable
{
    public static readonly IntPtr PseudoConsoleThreadAttribute =
        (IntPtr)PseudoConsoleApi.PROC_THREAD_ATTRIBUTE_PSEUDOCONSOLE;

    public IntPtr Handle { get; }

    private PseudoConsole(IntPtr handle)
    {
        Handle = handle;
    }

    public static PseudoConsole Create(
        SafeFileHandle inputReadSide,
        SafeFileHandle outputWriteSide,
        int width,
        int height)
    {
        var size = new PseudoConsoleApi.COORD
        {
            X = (short)width,
            Y = (short)height
        };

        var result = PseudoConsoleApi.CreatePseudoConsole(
            size,
            inputReadSide,
            outputWriteSide,
            0,
            out var handle);

        if (result != 0)
        {
            throw new InvalidOperationException(
                "Could not create pseudo console. Error code: " + result);
        }

        return new PseudoConsole(handle);
    }

    public void Resize(int width, int height)
    {
        var size = new PseudoConsoleApi.COORD
        {
            X = (short)width,
            Y = (short)height
        };

        var result = PseudoConsoleApi.ResizePseudoConsole(Handle, size);
        if (result != 0)
        {
            throw new InvalidOperationException(
                "Could not resize pseudo console. Error code: " + result);
        }
    }

    public void Dispose()
    {
        if (Handle != IntPtr.Zero)
        {
            PseudoConsoleApi.ClosePseudoConsole(Handle);
        }
        GC.SuppressFinalize(this);
    }
}

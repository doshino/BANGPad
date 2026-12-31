using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace StickLab;

public sealed class HidControllerInput : IControllerInput
{
    readonly FileStream stream;

    public HidControllerInput(string path, int reportLength)
    {
        var handle = Devices.Open(path);
        if (handle.IsInvalid)
        {
            int error = Marshal.GetLastWin32Error();
            handle.Dispose();
            throw new IOException($"Physical controller error: {error}");
        }
        try { stream = new FileStream(handle, FileAccess.Read, reportLength, true); }
        catch { handle.Dispose(); throw; }
    }

    public ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken)
        => stream.ReadAsync(buffer, cancellationToken);

    public void Dispose() => stream.Dispose();
}
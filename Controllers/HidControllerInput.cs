using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace StickLab;

public sealed class HidControllerInput : IControllerInput
{
    readonly FileStream stream;
    public int ReportLength { get; }

    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    static extern bool HidD_GetPreparsedData(SafeFileHandle handle, out IntPtr data);

    [DllImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.U1)]
    static extern bool HidD_FreePreparsedData(IntPtr data);

    // HIDP_CAPS contains 32 USHORT fields (64 bytes).
    [DllImport("hid.dll")]
    static extern int HidP_GetCaps(IntPtr data, IntPtr caps);

    static int GetReportLength(SafeFileHandle handle)
    {
        if (!HidD_GetPreparsedData(handle, out var data))
            throw new IOException($"HidD_GetPreparsedData failed: {Marshal.GetLastWin32Error()}");
        try
        {
            IntPtr caps = Marshal.AllocHGlobal(64);
            try
            {
                int status = HidP_GetCaps(data, caps);
                if (status != 0x00110000)
                    throw new IOException($"HidP_GetCaps failed: 0x{status:X8}");
                int length = (ushort)Marshal.ReadInt16(caps, 4);
                if (length == 0) throw new IOException("HID input report length is zero.");
                return length;
            }
            finally { Marshal.FreeHGlobal(caps); }
        }
        finally { HidD_FreePreparsedData(data); }
    }

    public HidControllerInput(string path, int reportLength)
    {
        var handle = Devices.Open(path);
        if (handle.IsInvalid)
        {
            int error = Marshal.GetLastWin32Error();
            handle.Dispose();
            throw new IOException($"Physical controller error: {error}");
        }
        try
        {
            ReportLength = GetReportLength(handle);
            // Disable FileStream buffering: one read per HID report.
            stream = new FileStream(handle, FileAccess.Read, 1, true);
        }
        catch { handle.Dispose(); throw; }
    }

    public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        try { return await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false); }
        catch (IOException ex)
        {
            throw new IOException($"HID read failed (buffer={buffer.Length}, descriptor={ReportLength}, HRESULT=0x{ex.HResult:X8}): {ex.Message}", ex);
        }
    }

    public void Dispose() => stream.Dispose();
}
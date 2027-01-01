using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Buffers.Binary;
using System.Threading;
using System.Threading.Tasks;

namespace StickLab;

public sealed class XInputAdapter : IControllerAdapter
{
    public string Model => "Xbox 360 compatible";
    public string Profile => "xbox-360-wired";
    public string Connection => "XInput / USB";
    public int ReportLength => 12;
    public int PayloadLength => 18;
    public bool Matches(string path) => path.Contains("vid_045e&pid_028e&ig_", StringComparison.OrdinalIgnoreCase);
    public IControllerInput OpenInput(string path) => new XInputReader(path);
    public bool IsValidReport(byte[] report, int count) => count == 12;
    static double Axis(short v) => v < 0 ? v / 32768.0 : v / 32767.0;
    public ControllerState DecodeReport(byte[] r) => new(
        Axis(BinaryPrimitives.ReadInt16LittleEndian(r.AsSpan(4))),
        -Axis(BinaryPrimitives.ReadInt16LittleEndian(r.AsSpan(6))),
        Axis(BinaryPrimitives.ReadInt16LittleEndian(r.AsSpan(8))),
        -Axis(BinaryPrimitives.ReadInt16LittleEndian(r.AsSpan(10))));
    public void WritePayload(byte[] report, byte[] payload, ControllerState output) =>
        throw new NotSupportedException("XInput virtual output is not enabled in this diagnostic build.");
}

public sealed class XInputReader : IControllerInput
{
    [StructLayout(LayoutKind.Sequential)]
    struct State { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
    [DllImport("xinput1_4.dll", ExactSpelling = true)]
    static extern uint XInputGetState(uint index, out State state);
    readonly uint slot;
    readonly PeriodicTimer timer = new(TimeSpan.FromMilliseconds(4));
    public int ReportLength => 12;
    public XInputReader(string path)
    {
        try {
            var physical = HidHideManager.PhysicalDevices();
            if (!physical.ContainsKey(path)) throw new IOException("Physical device not verified.");
            int candidates = 0;
            foreach (var key in physical.Keys)
                if (key.Contains("&ig_", StringComparison.OrdinalIgnoreCase)) candidates++;
            if (candidates != 1) throw new IOException("Connect only one physical XInput controller.");
            int count = 0;
            for (uint i = 0; i < 4; i++) if (XInputGetState(i, out _) == 0) { slot = i; count++; }
            if (count != 1) throw new IOException("Exactly one active XInput slot is required. Close other virtual controller software.");
        } catch { timer.Dispose(); throw; }
    }
    public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct)
    {
        if (!await timer.WaitForNextTickAsync(ct).ConfigureAwait(false)) return 0;
        ct.ThrowIfCancellationRequested();
        if (XInputGetState(slot, out var s) != 0) throw new IOException("XInput controller disconnected.");
        Encode(buffer, s);
        return 12;
    }
    static void Encode(Memory<byte> buffer, State s)
    {
        var b = buffer.Span;
        BinaryPrimitives.WriteUInt16LittleEndian(b, s.Buttons);
        b[2] = s.LT; b[3] = s.RT;
        BinaryPrimitives.WriteInt16LittleEndian(b[4..], s.LX);
        BinaryPrimitives.WriteInt16LittleEndian(b[6..], s.LY);
        BinaryPrimitives.WriteInt16LittleEndian(b[8..], s.RX);
        BinaryPrimitives.WriteInt16LittleEndian(b[10..], s.RY);
    }
    public void Dispose() => timer.Dispose();
}
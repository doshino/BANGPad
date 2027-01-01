using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Buffers.Binary;
using System.Threading;
using System.Threading.Tasks;

namespace StickLab;

public sealed class XInputAdapter : IControllerAdapter
{
    readonly string? productId;
    readonly string model;
    public XInputAdapter(string? productId = null, string model = "Xbox 360 compatible")
    {
        this.productId = productId ?? "028e";
        this.model = model;
    }
    public string Model => model;
    public string Profile => "xbox-360-wired";
    public string Connection => "XInput / USB";
    public int ReportLength => 12;
    public int PayloadLength => 18;
    public bool Matches(string path) => path.Contains($"vid_045e&pid_{productId}&ig_", StringComparison.OrdinalIgnoreCase);
    public IControllerInput OpenInput(string path) => new XInputReader(path);
    public bool IsValidReport(byte[] report, int count) => count == 12;
    static double Axis(short v) => v < 0 ? v / 32768.0 : v / 32767.0;
    public ControllerState DecodeReport(byte[] r) => new(
        Axis(BinaryPrimitives.ReadInt16LittleEndian(r.AsSpan(4))),
        -Axis(BinaryPrimitives.ReadInt16LittleEndian(r.AsSpan(6))),
        Axis(BinaryPrimitives.ReadInt16LittleEndian(r.AsSpan(8))),
        -Axis(BinaryPrimitives.ReadInt16LittleEndian(r.AsSpan(10))));
    // HIDMaestro xbox-360-wired descriptor: X,Y,Rx,Ry,Z,Vx,Vy,
    // ten buttons, four-bit hat, two padding bits and two padding bytes.
    static ushort UnsignedAxis(double v) => (ushort)Math.Clamp(
        Math.Round(32768 + Math.Clamp(v, -1, 1) * (v < 0 ? 32768 : 32767)), 0, 65535);
    public void WritePayload(byte[] report, byte[] payload, ControllerState output)
    {
        Array.Clear(payload);
        var b = payload.AsSpan();
        BinaryPrimitives.WriteUInt16LittleEndian(b, UnsignedAxis(output.X));
        BinaryPrimitives.WriteUInt16LittleEndian(b[2..], UnsignedAxis(output.Y));
        BinaryPrimitives.WriteUInt16LittleEndian(b[4..], UnsignedAxis(output.RX));
        BinaryPrimitives.WriteUInt16LittleEndian(b[6..], UnsignedAxis(output.RY));
        int lt = report[2], rt = report[3];
        BinaryPrimitives.WriteUInt16LittleEndian(b[8..], UnsignedAxis((rt-lt)/255.0));
        BinaryPrimitives.WriteUInt16LittleEndian(b[10..], (ushort)(lt*257));
        BinaryPrimitives.WriteUInt16LittleEndian(b[12..], (ushort)(rt*257));
        ushort keys = BinaryPrimitives.ReadUInt16LittleEndian(report);
        int buttons = ((keys >> 12) & 15) | ((keys & 0x0300) >> 4)
            | ((keys & 0x0020) << 1) | ((keys & 0x0010) << 3)
            | ((keys & 0x0040) << 2) | ((keys & 0x0080) << 2);
        int hat = (keys & 15) switch { 1=>1, 9=>2, 8=>3, 10=>4, 2=>5, 6=>6, 4=>7, 5=>8, _=>0 };
        BinaryPrimitives.WriteUInt16LittleEndian(b[14..], (ushort)(buttons | (hat << 10)));
    }
}

public sealed class XInputReader : IControllerInput
{
    [StructLayout(LayoutKind.Sequential)]
    struct State { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
    [DllImport("xinput1_4.dll", ExactSpelling = true)]
    static extern uint XInputGetState(uint index, out State state);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Locate_DevNodeW")]
    static extern uint Locate(out uint node, string id, uint flags);
    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_DevNode_Status")]
    static extern uint NodeStatus(out uint status, out uint problem, uint node, uint flags);
    readonly string physicalId;
    readonly uint slot;
    readonly PeriodicTimer timer = new(TimeSpan.FromMilliseconds(4));
    public int ReportLength => 12;
    public XInputReader(string path)
    {
        try {
            var physical = HidHideManager.PhysicalDevices();
            if (!physical.TryGetValue(path, out var id)) throw new IOException("Physical device not verified.");
            physicalId = id;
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
        if (Locate(out uint node, physicalId, 0) != 0 ||
            NodeStatus(out uint status, out _, node, 0) != 0 || (status & 8) == 0)
            throw new IOException("Physical XInput device removed or stopped.");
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
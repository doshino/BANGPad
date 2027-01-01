using System;
using System.Collections.Generic;
using System.IO;
using System.Buffers.Binary;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace StickLab;

// Experimental generic adapter for standard HID gamepad collections.
public sealed class GenericHidAdapter : IControllerAdapter
{
    const int Success = 0x00110000;
    readonly string path;
    GenericHidMapping mapping = new();
    Axis[] available = Array.Empty<Axis>();
    readonly ushort[] pressed = new ushort[256];
    readonly byte[] xboxReport = new byte[12];
    readonly XInputAdapter xbox = new();
    [DllImport("hid.dll")] static extern int HidP_GetUsages(int type, ushort page, ushort link, [Out] ushort[] usages, ref uint count, IntPtr data, byte[] report, uint length);
    public static string MappingPath(string path) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BANGPad", "HidMappings", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path.ToUpperInvariant())))[..24] + ".json");
    void LoadMapping() {
        string file = MappingPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        if (!File.Exists(file)) {
            mapping = new GenericHidMapping { X=axes[0].Usage, Y=axes[1].Usage, RX=axes[2].Usage, RY=axes[3].Usage };
            File.WriteAllText(file, JsonSerializer.Serialize(mapping, new JsonSerializerOptions { WriteIndented=true }));
        } else mapping = JsonSerializer.Deserialize<GenericHidMapping>(File.ReadAllText(file)) ?? throw new IOException("Invalid HID mapping.");
        Axis Find(int usage) => available.FirstOrDefault(a => a.Usage == usage && a.ReportId == axes[0].ReportId);
        var selected = new[] { Find(mapping.X), Find(mapping.Y), Find(mapping.RX), Find(mapping.RY) };
        if (selected.Any(a => a.Bits == 0) || selected.Select(a => a.Usage).Distinct().Count()!=4) throw new IOException("Invalid mapped stick axes.");
        axes = selected;
    }
    IntPtr preparsed;
    Axis[] axes = Array.Empty<Axis>();
    int length;
    readonly record struct Axis(ushort Usage, ushort Link, byte ReportId, int Bits, int Min, int Max);
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)]
    static extern bool HidD_GetPreparsedData(SafeFileHandle handle, out IntPtr data);
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)]
    static extern bool HidD_FreePreparsedData(IntPtr data);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data, IntPtr caps);
    [DllImport("hid.dll")] static extern int HidP_GetValueCaps(int type, IntPtr caps, ref ushort count, IntPtr data);
    [DllImport("hid.dll")] static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage, out uint value, IntPtr data, byte[] report, uint length);

    GenericHidAdapter(string path) { this.path = path; }
    public string Model => "Generic HID Gamepad";
    public string Connection => path.Contains("bth", StringComparison.OrdinalIgnoreCase) || path.Contains("00001124", StringComparison.OrdinalIgnoreCase) ? "Bluetooth" : "HID";
    public string Profile => "xbox-360-wired";
    public int ReportLength => length;
    public int PayloadLength => 18;
    public bool Matches(string candidate) => string.Equals(path, candidate, StringComparison.OrdinalIgnoreCase);

    static (int Length, Axis[] Axes, Axis[] Available) Inspect(IntPtr data)
    {
        IntPtr caps = Marshal.AllocHGlobal(64);
        try {
            if (HidP_GetCaps(data, caps) != Success) throw new IOException("HID caps unavailable.");
            int usage = (ushort)Marshal.ReadInt16(caps, 0), page = (ushort)Marshal.ReadInt16(caps, 2);
            if (page != 1 || (usage != 4 && usage != 5)) throw new NotSupportedException("Not a HID joystick/gamepad.");
            int len = (ushort)Marshal.ReadInt16(caps, 4);
            ushort count = (ushort)Marshal.ReadInt16(caps, 48);
            if (len == 0 || count == 0 || count > 1024) throw new NotSupportedException("Unsupported HID descriptor.");
            IntPtr values = Marshal.AllocHGlobal(count * 72);
            try {
                if (HidP_GetValueCaps(0, values, ref count, data) != Success) throw new IOException("HID value caps unavailable.");
                var found = new List<Axis>();
                for (int i = 0; i < count; i++) {
                    IntPtr p = IntPtr.Add(values, i * 72);
                    if ((ushort)Marshal.ReadInt16(p, 0) != 1 || Marshal.ReadByte(p, 15) == 0) continue;
                    int bits = (ushort)Marshal.ReadInt16(p, 18), min = Marshal.ReadInt32(p, 40), max = Marshal.ReadInt32(p, 44);
                    if (bits < 2 || bits > 32 || max <= min) continue;
                    ushort first = (ushort)Marshal.ReadInt16(p, 56);
                    ushort last = Marshal.ReadByte(p, 12) != 0 ? (ushort)Marshal.ReadInt16(p, 58) : first;
                    for (int u = Math.Max((int)first, 0x30); u <= Math.Min((int)last, 0x39); u++)
                        found.Add(new Axis((ushort)u, (ushort)Marshal.ReadInt16(p, 6), Marshal.ReadByte(p, 2), bits, min, max));
                }
                Axis Get(int usage) => found.Find(a => a.Usage == usage);
                var x = Get(0x30); var y = Get(0x31); var rx = Get(0x33); var ry = Get(0x34);
                if (rx.Bits == 0 || ry.Bits == 0) { rx = Get(0x32); ry = Get(0x35); }
                if (x.Bits == 0 || y.Bits == 0 || rx.Bits == 0 || ry.Bits == 0 || x.ReportId != y.ReportId || x.ReportId != rx.ReportId || x.ReportId != ry.ReportId)
                    throw new NotSupportedException("Four standard axes in one report required.");
                return (len, new[] { x, y, rx, ry }, found.ToArray());
            } finally { Marshal.FreeHGlobal(values); }
        } finally { Marshal.FreeHGlobal(caps); }
    }
    public static GenericHidAdapter? TryCreate(string path)
    {
        try {
            using var handle = Devices.Open(path);
            if (handle.IsInvalid || !HidD_GetPreparsedData(handle, out var data)) return null;
            try { var info = Inspect(data); return new GenericHidAdapter(path) { length = info.Length, axes = info.Axes }; }
            finally { HidD_FreePreparsedData(data); }
        } catch { return null; }
    }
    public IControllerInput OpenInput(string candidate)
    {
        using var handle = Devices.Open(candidate);
        if (handle.IsInvalid || !HidD_GetPreparsedData(handle, out preparsed)) throw new IOException("Generic HID descriptor unavailable.");
        try { var info = Inspect(preparsed); length = info.Length; axes = info.Axes; available = info.Available; LoadMapping(); return new Input(this, new HidControllerInput(candidate, length)); }
        catch { Release(); throw; }
    }
    void Release() { if (preparsed != IntPtr.Zero) { HidD_FreePreparsedData(preparsed); preparsed = IntPtr.Zero; } }
    sealed class Input(GenericHidAdapter owner, IControllerInput inner) : IControllerInput
    {
        public int ReportLength => inner.ReportLength;
        public ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct) => inner.ReadAsync(buffer, ct);
        public void Dispose() { try { inner.Dispose(); } finally { owner.Release(); } }
    }
    public bool IsValidReport(byte[] report, int count) => count == length && report[0] == axes[0].ReportId;
    double Read(Axis a, byte[] report)
    {
        if (HidP_GetUsageValue(0, 1, a.Link, a.Usage, out uint raw, preparsed, report, (uint)report.Length) != Success)
            throw new IOException($"HID axis 0x{a.Usage:X} unavailable.");
        long value = raw;
        if (a.Min < 0 && (raw & (1u << (a.Bits - 1))) != 0) value -= 1L << a.Bits;
        return Math.Clamp(2.0 * (value - a.Min) / ((double)a.Max - a.Min) - 1.0, -1, 1);
    }
    public ControllerState DecodeReport(byte[] report) => new(Read(axes[0], report)*(mapping.InvertX?-1:1), Read(axes[1], report)*(mapping.InvertY?-1:1), Read(axes[2], report)*(mapping.InvertRX?-1:1), Read(axes[3], report)*(mapping.InvertRY?-1:1));
    Axis FindAxis(int usage, byte reportId) {
        foreach (var axis in available)
            if (axis.Usage == usage && axis.ReportId == reportId) return axis;
        return default;
    }
    byte Trigger(int usage, bool invert, byte[] report) {
        if (usage == 0) return 0;
        var a = FindAxis(usage, report[0]);
        if (a.Bits == 0) return 0;
        double v = Read(a, report); return (byte)Math.Round(127.5*(1+(invert?-v:v)));
    }
    int Hat(byte[] report) {
        var a = FindAxis(mapping.Hat, report[0]);
        if (a.Bits == 0 || HidP_GetUsageValue(0,1,a.Link,a.Usage,out uint raw,preparsed,report,(uint)report.Length)!=Success) return 0;
        long n = (long)raw-a.Min;
        return n switch {0=>1,1=>9,2=>8,3=>10,4=>2,5=>6,6=>4,7=>5,_=>0};
    }
    public void WritePayload(byte[] report, byte[] payload, ControllerState output) {
        uint count = (uint)pressed.Length;
        if (HidP_GetUsages(0,9,0,pressed,ref count,preparsed,report,(uint)report.Length)!=Success) count=0;
        bool Has(int usage) { if(usage<=0) return false; for(int i=0;i<count;i++) if(pressed[i]==usage) return true; return false; }
        int keys = Hat(report);
        if(Has(mapping.A)) keys|=0x1000; if(Has(mapping.B)) keys|=0x2000;
        if(Has(mapping.XButton)) keys|=0x4000; if(Has(mapping.YButton)) keys|=0x8000;
        if(Has(mapping.LB)) keys|=0x100; if(Has(mapping.RB)) keys|=0x200;
        if(Has(mapping.Back)) keys|=0x20; if(Has(mapping.Start)) keys|=0x10;
        if(Has(mapping.L3)) keys|=0x40; if(Has(mapping.R3)) keys|=0x80;
        BinaryPrimitives.WriteUInt16LittleEndian(xboxReport,(ushort)keys);
        xboxReport[2]=Has(mapping.LTButton)?(byte)255:Trigger(mapping.LT,mapping.InvertLT,report);
        xboxReport[3]=Has(mapping.RTButton)?(byte)255:Trigger(mapping.RT,mapping.InvertRT,report);
        xbox.WritePayload(xboxReport,payload,output);
    }
}
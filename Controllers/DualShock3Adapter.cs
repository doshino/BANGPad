using System;
using System.Buffers.Binary;

namespace StickLab;

// DsHidMini 3.28 SDF: captured 39-byte input report, ID 1.
public sealed class DualShock3Adapter : IControllerAdapter
{
    public string Model => "DualShock 3";
    public string Profile => "xbox-360-wired";
    readonly bool bluetooth;
    public DualShock3Adapter(bool bluetooth = false) => this.bluetooth = bluetooth;
    public string Connection => bluetooth ? "Bluetooth / SDF" : "USB / SDF";
    public int ReportLength => 39;
    public int PayloadLength => 18;
    public bool Matches(string path) => path.Contains("vid_054c&pid_0268", StringComparison.OrdinalIgnoreCase)
        && (bluetooth ? path.Contains("{53f88889-1aaf-4353-a047-556b69ec6da6}&dev&", StringComparison.OrdinalIgnoreCase)
            : path.StartsWith(@"\\?\hid#vid_054c&pid_0268#", StringComparison.OrdinalIgnoreCase));
    public bool IsValidReport(byte[] report, int count) => count == 39 && report.Length >= count && report[0] == 1;
    static double Axis(byte v) => v < 128 ? (v - 128) / 128.0 : (v - 128) / 127.0;
    public ControllerState DecodeReport(byte[] r) => new(Axis(r[1]), Axis(r[2]), Axis(r[3]), Axis(r[4]));
    static ushort Encode(double v) => (ushort)Math.Clamp(Math.Round(32768 + Math.Clamp(v,-1,1)*(v<0?32768:32767)),0,65535);
    public void WritePayload(byte[] report, byte[] payload, ControllerState output)
    {
        Array.Clear(payload);
        var b = payload.AsSpan();
        BinaryPrimitives.WriteUInt16LittleEndian(b, Encode(output.X));
        BinaryPrimitives.WriteUInt16LittleEndian(b[2..], Encode(output.Y));
        BinaryPrimitives.WriteUInt16LittleEndian(b[4..], Encode(output.RX));
        BinaryPrimitives.WriteUInt16LittleEndian(b[6..], Encode(output.RY));
        int lt=report[8], rt=report[9];
        BinaryPrimitives.WriteUInt16LittleEndian(b[8..], Encode((rt-lt)/255.0));
        BinaryPrimitives.WriteUInt16LittleEndian(b[10..], (ushort)(lt*257));
        BinaryPrimitives.WriteUInt16LittleEndian(b[12..], (ushort)(rt*257));
        int face=report[5], keys=report[6];
        int buttons=((face&0x40)>>6) | ((face&0x20)>>4) | ((face&0x80)>>5) | ((face&0x10)>>1)
            | ((keys&0xC0)>>2) | ((keys&1)<<6) | ((keys&8)<<4) | ((keys&2)<<7) | ((keys&4)<<7);
        int hat=face&15;
        // The existing Xbox profile has ten buttons; PS/Guide is not exposed.
        BinaryPrimitives.WriteUInt16LittleEndian(b[14..], (ushort)(buttons | ((hat<8?hat+1:0)<<10)));
    }
}
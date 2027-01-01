using System;

namespace StickLab;

public sealed class DualShock4BluetoothAdapter : IControllerAdapter
{
    readonly bool v2;
    public DualShock4BluetoothAdapter(bool v2) => this.v2 = v2;
    public string Model => v2 ? "DualShock 4 V2" : "DualShock 4 V1";
    public string Profile => v2 ? "dualshock-4-v2" : "dualshock-4-v1-full";
    public string Connection => "Bluetooth";
    public int ReportLength => 78;
    public int PayloadLength => 63;
    public bool Matches(string path) =>
        path.Contains("vid&0002054c", StringComparison.OrdinalIgnoreCase) &&
        path.Contains(v2 ? "pid&09cc" : "pid&05c4", StringComparison.OrdinalIgnoreCase);
    public bool IsValidReport(byte[] report, int count) =>
        (count >= 10 && report[0] == 0x01) ||
        (count >= 78 && report[0] == 0x11);
    static int Offset(byte[] report) => report[0] == 0x11 ? 3 : 1;
    public ControllerState DecodeReport(byte[] report)
    {
        int i = Offset(report);
        return new(Decode(report[i]), Decode(report[i+1]), Decode(report[i+2]), Decode(report[i+3]));
    }
    public void WritePayload(byte[] report, byte[] payload, ControllerState output)
    {
        Array.Clear(payload);
        int i = Offset(report);
        // Extended Bluetooth reports contain the USB-compatible common state.
        // Basic reports carry only sticks, buttons and triggers.
        Buffer.BlockCopy(report, i, payload, 0, report[0] == 0x11 ? 63 : 9);
        if (report[0] == 0x01)
        {
            // Mark absent touch contacts inactive in the first USB touch packet.
            payload[35] = 0x80;
            payload[39] = 0x80;
        }
        payload[0] = Encode(output.X);
        payload[1] = Encode(output.Y);
        payload[2] = Encode(output.RX);
        payload[3] = Encode(output.RY);
    }
    static double Decode(byte value) => value >= 128 ? (value - 128) / 127.0 : (value - 128) / 128.0;
    static byte Encode(double value)
    {
        value = Math.Clamp(value, -1, 1);
        return (byte)Math.Clamp(Math.Round(128 + value * (value >= 0 ? 127 : 128)), 0, 255);
    }
}
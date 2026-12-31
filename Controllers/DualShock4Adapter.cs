using System;

namespace StickLab;

public sealed class DualShock4Adapter : IControllerAdapter
{
    readonly bool v2;
    public DualShock4Adapter(bool v2) => this.v2 = v2;
    public string Model => v2 ? "DualShock 4 V2" : "DualShock 4 V1";
    public string Profile => v2 ? "dualshock-4-v2" : "dualshock-4-v1-full";
    public string Connection => "USB";
    public int ReportLength => 64;
    public int PayloadLength => 63;
    public bool Matches(string path) =>
        path.Contains("vid_054c", StringComparison.OrdinalIgnoreCase) &&
        path.Contains(v2 ? "pid_09cc" : "pid_05c4", StringComparison.OrdinalIgnoreCase) &&
        !path.Contains("bth", StringComparison.OrdinalIgnoreCase);
    public bool IsValidReport(byte[] report, int count) =>
        count == ReportLength && report[0] == 0x01;
    public ControllerState DecodeReport(byte[] report) => new(
        Decode(report[1]), Decode(report[2]), Decode(report[3]), Decode(report[4]));
    public void WritePayload(byte[] report, byte[] payload, ControllerState output)
    {
        Buffer.BlockCopy(report, 1, payload, 0, PayloadLength);
        payload[0] = Encode(output.X);
        payload[1] = Encode(output.Y);
        payload[2] = Encode(output.RX);
        payload[3] = Encode(output.RY);
    }

    static double Decode(byte value)
    {
        return value >= 128
            ? (value - 128) / 127.0
            : (value - 128) / 128.0;
    }

    static byte Encode(double value)
    {
        value = Math.Clamp(value, -1, 1);

        return (byte)Math.Clamp(
            Math.Round(
                128 + value * (value >= 0 ? 127 : 128)
            ),
            0,
            255
        );
    }

}

using System;

namespace StickLab;

public sealed class DualSenseAdapter : IControllerAdapter
{
    readonly bool edge;
    readonly bool bluetooth;

    public DualSenseAdapter(bool edge, bool bluetooth)
    {
        this.edge = edge;
        this.bluetooth = bluetooth;
    }

    public string Model => edge ? "DualSense Edge" : "DualSense";
    // Both physical transports are normalized to the corresponding USB profile.
    public string Profile => edge ? "dualsense-edge" : "dualsense";
    public string Connection => bluetooth ? "Bluetooth" : "USB";
    public int ReportLength => bluetooth ? 78 : 64;
    public int PayloadLength => 63;

    public bool Matches(string path)
    {
        string pid = edge ? "0df2" : "0ce6";
        return bluetooth
            ? path.Contains("vid&0002054c_pid&" + pid, StringComparison.OrdinalIgnoreCase)
            : path.Contains("vid_054c&pid_" + pid, StringComparison.OrdinalIgnoreCase);
    }

    public bool IsValidReport(byte[] report, int count)
    {
        if (count <= 0 || count > report.Length) return false;
        if (!bluetooth) return count >= 64 && report[0] == 0x01;
        return (report[0] == 0x01 && count >= 10)
            || (report[0] == 0x31 && count >= 78);
    }

    static double Decode(byte value) => value >= 128
        ? (value - 128) / 127.0 : (value - 128) / 128.0;

    static byte Encode(double value)
    {
        value = Math.Clamp(value, -1, 1);
        return (byte)Math.Clamp(Math.Round(128 + value * (value >= 0 ? 127 : 128)), 0, 255);
    }

    public ControllerState DecodeReport(byte[] report)
    {
        int i = bluetooth && report[0] == 0x31 ? 2 : 1;
        return new(Decode(report[i]), Decode(report[i + 1]),
            Decode(report[i + 2]), Decode(report[i + 3]));
    }

    public void WritePayload(byte[] report, byte[] payload, ControllerState output)
    {
        if (!bluetooth || report[0] == 0x31)
        {
            // USB common state starts at byte 1; BT extended at byte 2.
            Buffer.BlockCopy(report, bluetooth ? 2 : 1, payload, 0, 63);
        }
        else
        {
            // BT basic report: axes, hat/buttons, then independent triggers.
            Array.Clear(payload);
            payload[4] = report[8];
            payload[5] = report[9];
            payload[7] = report[5];
            payload[8] = report[6];
            payload[9] = (byte)(report[7] & 0x3f);
            // No touch or motion data in basic reports.
            payload[32] = 0x80;
            payload[36] = 0x80;
            payload[41] = 9;
            payload[42] = 9;
            if (edge) payload[48] = 0x80;
        }
        payload[0] = Encode(output.X);
        payload[1] = Encode(output.Y);
        payload[2] = Encode(output.RX);
        payload[3] = Encode(output.RY);
    }
}
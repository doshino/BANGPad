using System;
namespace StickLab;

// Raw analog trigger readings, independent of virtual output.
public readonly record struct TriggerSample(bool Available, byte Left, byte Right)
{
    public double LeftOutput => Left / 255.0;
    public double RightOutput => Right / 255.0;
}

public static class TriggerInput
{
    public static TriggerSample Read(IControllerAdapter adapter, byte[] report, int count)
    {
        if (count <= 0 || count > report.Length) return default;
        int offset = adapter switch
        {
            DualShock3Adapter => 8,
            DualShock4BluetoothAdapter => report[0] == 0x11 ? 10 : 8,
            DualShock4Adapter => 8,
            DualSenseAdapter => report[0] == 0x31 ? 6 : adapter.Connection == "Bluetooth" ? 8 : 5,
            XInputAdapter => 2,
            _ => -1
        };
        if (offset < 0 || count <= offset + 1) return default;
        return new TriggerSample(true, report[offset], report[offset + 1]);
    }
}

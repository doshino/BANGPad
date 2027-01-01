using System;

namespace StickLab;

public static class ControllerRegistry
{
    static readonly IControllerAdapter[] adapters =
    {
        new XInputAdapter(),
        new XInputAdapter("02d1", "Xbox One (experimental)"),
        new XInputAdapter("02dd", "Xbox One (2015) (experimental)"),
        new XInputAdapter("02ea", "Xbox One S (experimental)"),
        new XInputAdapter("02e3", "Xbox Elite (experimental)"),
        new XInputAdapter("0b00", "Xbox Elite Series 2 (experimental)"),
        new XInputAdapter("0b12", "Xbox Series X/S (experimental)"),
        new DualShock3Adapter(true),
        new DualShock3Adapter(),
        new DualSenseAdapter(false, false),
        new DualSenseAdapter(true, false),
        new DualSenseAdapter(false, true),
        new DualSenseAdapter(true, true),
        new DualShock4BluetoothAdapter(true),
        new DualShock4BluetoothAdapter(false),
        new DualShock4Adapter(true),
        new DualShock4Adapter(false)
    };

    public static IControllerAdapter? Find(string path)
    {
        foreach (var adapter in adapters)
            if (adapter.Matches(path)) return adapter;
        return GenericHidAdapter.TryCreate(path);
    }

    public static IControllerAdapter Resolve(string path) => Find(path)
        ?? throw new NotSupportedException("Unsupported physical controller.");
}
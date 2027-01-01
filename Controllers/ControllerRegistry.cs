using System;

namespace StickLab;

public static class ControllerRegistry
{
    static readonly IControllerAdapter[] adapters =
    {
        new XInputAdapter(),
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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace StickLab;

// Dispatcher-owned registry. No registry operations in the HID report loop.
public sealed class ControllerSessionManager
{
    public const int Capacity = 4;
    readonly Dictionary<string, ControllerSession> sessions = new(StringComparer.OrdinalIgnoreCase);
    public ControllerSession[] Sessions => sessions.Values.ToArray();
    public ControllerSession? Selected { get; private set; }
    public ControllerSession Add(string path, StickPair tuning, CalibrationSettings calibration)
    {
        if (sessions.TryGetValue(path, out var existing)) return existing;
        if (sessions.Count >= Capacity) throw new InvalidOperationException("Controller session limit reached.");
        // XInput slot identity is not yet mapped to a physical device.
        if (ControllerRegistry.Resolve(path) is XInputAdapter && sessions.Count != 0 ||
            sessions.Values.Any(s => ControllerRegistry.Resolve(s.Path) is XInputAdapter))
            throw new InvalidOperationException("XInput multi-controller routing is not yet supported.");
        var session = new ControllerSession(path, tuning, calibration);
        sessions.Add(path, session);
        Selected ??= session;
        return session;
    }
    public void Select(string path) => Selected = sessions[path];
    public async Task RemoveAsync(string path)
    {
        if (!sessions.TryGetValue(path, out var session)) return;
        await session.DisposeAsync();
        sessions.Remove(path);
        if (Selected == session) Selected = sessions.Values.FirstOrDefault();
    }
    public async Task StopAllAsync()
    {
        foreach (var session in Sessions) await RemoveAsync(session.Path);
    }
}
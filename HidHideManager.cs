using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace StickLab;

public sealed class HidHideManager
{
    const string Cli = @"C:\Program Files\Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe";
    string? ownedDevice;
    static bool ownedCloak;
    static readonly object Gate = new();
    static readonly HashSet<string> Active = new(StringComparer.OrdinalIgnoreCase);
    string? leasedDevice;

    static string Run(params string[] args)
    {
        var info = new ProcessStartInfo(Cli) {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new IOException("HidHide CLI unavailable.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(5000)) {
            process.Kill();
            throw new IOException("HidHide CLI timeout.");
        }
        string result = output.GetAwaiter().GetResult();
        string err = error.GetAwaiter().GetResult();
        if (process.ExitCode != 0 || !string.IsNullOrWhiteSpace(err))
            throw new IOException($"HidHide: {result} {err} (exit {process.ExitCode})");
        return result;
    }

    public static void Authorize()
    {
        if (!Run("--inv-state").Contains("--inv-off", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Disable inverse application mode in HidHide first.");
        string exe = Environment.ProcessPath ?? throw new IOException("Executable path unavailable.");
        if (Path.GetFileNameWithoutExtension(exe).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Launch BANGPad.exe directly, not dotnet.exe.");
        if (!Run("--app-list").Contains("\"" + exe + "\"", StringComparison.OrdinalIgnoreCase))
            Run("--app-reg", exe);
        if (!Run("--app-list").Contains("\"" + exe + "\"", StringComparison.OrdinalIgnoreCase))
            throw new IOException("HidHide application registration could not be verified.");
    }

    public static Dictionary<string,string> PhysicalDevices()
    {
        var result = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        using var json = JsonDocument.Parse(Run("--dev-gaming"));
        foreach (var group in json.RootElement.EnumerateArray())
        foreach (var device in group.GetProperty("devices").EnumerateArray()) {
            if (!device.GetProperty("present").GetBoolean()) continue;
            string parent = device.GetProperty("baseContainerDeviceInstancePath").GetString() ?? "";
            if (!parent.StartsWith(@"USB\", StringComparison.OrdinalIgnoreCase) &&
                !parent.StartsWith(@"BTHENUM\", StringComparison.OrdinalIgnoreCase) &&
                !parent.StartsWith(@"BTHPS3BUS\", StringComparison.OrdinalIgnoreCase)) continue;
            string path = device.GetProperty("symbolicLink").GetString() ?? "";
            string id = device.GetProperty("deviceInstancePath").GetString() ?? "";
            if (path.Length > 0 && id.Length > 0) result[path] = id;
        }
        return result;
    }

    static bool Hidden(string id) => Run("--dev-list").Contains("\"" + id + "\"", StringComparison.OrdinalIgnoreCase);

    public void Hide(string path)
    {
        lock (Gate) HideCore(path);
    }

    void HideCore(string path)
    {
        if (leasedDevice != null) throw new InvalidOperationException("Already hiding a device.");
        Authorize();
        if (!PhysicalDevices().TryGetValue(path, out var id))
            throw new IOException("Physical USB/Bluetooth device could not be verified.");
        if (Active.Contains(id)) throw new InvalidOperationException("Device already leased.");
        string state = Run("--cloak-state");
        bool on = state.Contains("--cloak-on", StringComparison.OrdinalIgnoreCase);
        if (!on && !state.Contains("--cloak-off", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Unknown HidHide cloak state.");
        if (!on && !string.IsNullOrWhiteSpace(Run("--dev-list")))
            throw new IOException("HidHide is off with existing hidden devices. Enable it manually first.");
        leasedDevice = id; Active.Add(id);
        try {
            if (!Hidden(id)) {
                ownedDevice = id;
                Run("--dev-hide", id);
                if (!Hidden(id)) throw new IOException("Device hiding not verified.");
            }
            if (!on) {
                ownedCloak = true;
                Run("--cloak-on");
                if (!Run("--cloak-state").Contains("--cloak-on")) throw new IOException("Cloaking not verified.");
            }
        } catch { Restore(); throw; }
    }

    public void Restore()
    {
        lock (Gate) RestoreCore();
    }

    void RestoreCore()
    {
        if (ownedDevice != null) {
            Run("--dev-unhide", ownedDevice);
            if (Hidden(ownedDevice)) throw new IOException("Device still hidden.");
            ownedDevice = null;
        }
        if (leasedDevice != null) { Active.Remove(leasedDevice); leasedDevice = null; }
        if (ownedCloak && Active.Count == 0) {
            // Do not disable hiding if another device was added in the meantime.
            if (string.IsNullOrWhiteSpace(Run("--dev-list"))) Run("--cloak-off");
            ownedCloak = false;
        }
    }
}
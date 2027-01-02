using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace StickLab;

internal static class DependencyManager
{
    internal sealed record Driver(string Name, string Description, string Url, string[] Tokens);
    internal static readonly Driver[] Drivers = {
        new("HIDMaestro", "Virtual controller output", "https://github.com/hifihedgehog/HIDMaestro/releases", new[]{"hidmaestro"}),
        new("HidHide", "Hide physical controllers to prevent double input", "https://docs.nefarius.at/Downloads/", new[]{"hidhide"}),
        new("DsHidMini", "DualShock 3 USB support", "https://github.com/nefarius/DsHidMini/releases", new[]{"dshidmini", "dshidmini2", "dshidmini3"}),
        new("BthPS3", "DualShock 3 Bluetooth support", "https://docs.nefarius.at/projects/BthPS3/How-to-Install/", new[]{"bthps3"})
    };

    internal static Task<string[]> CheckAsync() => Task.Run(() =>
    {
        try
        {
            using var services = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services");
            if (services == null) return Drivers.Select(_ => "Unable to verify").ToArray();
            var names = services.GetSubKeyNames();
            // INF names are invariant across Windows display languages.
            var packages = Directory.GetDirectories(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "DriverStore", "FileRepository")).Select(p => Path.GetFileName(p)).ToArray();
            return Drivers.Select(d => {
                if (d.Name == "HIDMaestro" && File.Exists(Path.Combine(AppContext.BaseDirectory, "HIDMaestro.Core.dll"))) return "Installed — bundled SDK; runtime not tested";
                bool registered = names.Any(n => d.Tokens.Any(t => n.Contains(t, StringComparison.OrdinalIgnoreCase)));
                bool staged = packages.Any(n => d.Tokens.Any(t => n.Contains(t, StringComparison.OrdinalIgnoreCase)));
                if (d.Name == "HidHide") {
                    var cli = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe");
                    if (File.Exists(cli) && registered) return "Installed — runtime not tested";
                    if (registered || staged || File.Exists(cli)) return "Partial installation — check driver";
                }
                if (registered) return "Registered — runtime not tested";
                if (staged && d.Name == "DsHidMini") return "Installed — driver package present; runtime not tested";
                if (staged) return "Driver package staged";
                return "Not detected";
            }).ToArray();
        }
        catch { return Drivers.Select(_ => "Unable to verify").ToArray(); }
    });

    internal static void Open(Driver driver) => Process.Start(new ProcessStartInfo(driver.Url) { UseShellExecute = true });
}

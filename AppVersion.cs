using System;
using System.Reflection;
namespace StickLab;
internal static class AppVersion
{
    internal static string Package { get; } = typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
    internal static string Core => Package.Split('-')[0];
    internal static string Display => Package.Replace("-alpha.", " Alpha ").Replace("-beta", " Beta");
    internal static Version Numeric => Version.Parse(Core);
    internal static bool TryReleaseVersion(string tag, out Version core, out int channel, out int build)
    {
        core = new Version(0, 0, 0); channel = 0; build = 0;
        var match = System.Text.RegularExpressions.Regex.Match(tag.Trim(), @"^v?(\d+\.\d+\.\d+)(?:-(alpha|beta|rc)(?:\.(\d+))?)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!match.Success || !Version.TryParse(match.Groups[1].Value, out var parsed) || parsed == null) return false;
        core = parsed;
        channel = match.Groups[2].Value.ToLowerInvariant() switch { "alpha" => 0, "beta" => 1, "rc" => 2, _ => 3 };
        return !match.Groups[3].Success || int.TryParse(match.Groups[3].Value, out build);
    }
    internal static bool IsNewerRelease(string tag)
    {
        if (!TryReleaseVersion(tag, out var remote, out int rc, out int rb) ||
            !TryReleaseVersion(Package, out var local, out int lc, out int lb)) return false;
        // Public beta users should not receive development alpha or RC notifications.
        if (rc == 0 || rc == 2) return false;
        int comparison = remote.CompareTo(local);
        return comparison > 0 || (comparison == 0 && (rc > lc || (rc == lc && rb > lb)));
    }
}

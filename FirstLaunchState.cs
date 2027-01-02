using System;
using System.IO;
using System.Text.Json;

namespace StickLab;

internal static class FirstLaunchState
{
    static string Local => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static string Folder => AppStorage.Folder;
    static string StatePath => Path.Combine(Folder, "setup-state.json");
    internal sealed record State(int SchemaVersion, bool Completed);

    // Called before MainWindow creates default profiles or settings.
    public static bool ShouldShow()
    {
        if (File.Exists(StatePath))
        {
            try { return JsonSerializer.Deserialize<State>(File.ReadAllText(StatePath)) is not { SchemaVersion: 1, Completed: true }; }
            catch { return true; }
        }
        bool existing = HasUserData(Folder) || (!AppStorage.IsPortable && HasUserData(Path.Combine(Local, "StickLab X")));
        Save(existing);
        return !existing;
    }

    static bool HasUserData(string folder) =>
        File.Exists(Path.Combine(folder, "settings.json")) ||
        File.Exists(Path.Combine(folder, "profiles.json")) ||
        File.Exists(Path.Combine(folder, "calibration.json")) ||
        File.Exists(Path.Combine(folder, "controller.json")) ||
        Directory.Exists(Path.Combine(folder, "Controllers"));

    public static void Complete() => Save(true);

    static void Save(bool completed)
    {
        Directory.CreateDirectory(Folder);
        string temporary = StatePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(new State(1, completed), new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, StatePath, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}

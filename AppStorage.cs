using System;
using System.IO;
namespace StickLab;
internal static class AppStorage
{
    static string Local => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static bool IsPortable { get; } = File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag"));
    public static string Edition => IsPortable ? "Portable" : "Standard";
    public static string Folder => IsPortable ? Path.Combine(AppContext.BaseDirectory, "Data") : Path.Combine(Local, "BANGPad");
    public static void Migrate(string name)
    {
        if (IsPortable) return;
        string source = Path.Combine(Local, "StickLab X", name);
        string destination = Path.Combine(Folder, name);
        if (File.Exists(destination) || !File.Exists(source)) return;
        Directory.CreateDirectory(Folder);
        File.Copy(source, destination, false);
    }
}
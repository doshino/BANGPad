using System;
using System.IO;
namespace StickLab;
internal static class AppStorage
{
    static string Local => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static string Folder => Path.Combine(Local, "BANGPad");
    public static void Migrate(string name)
    {
        string source = Path.Combine(Local, "StickLab X", name);
        string destination = Path.Combine(Folder, name);
        if (File.Exists(destination) || !File.Exists(source)) return;
        Directory.CreateDirectory(Folder);
        File.Copy(source, destination, false);
    }
}
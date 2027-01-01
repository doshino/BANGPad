using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.Collections.Generic;
namespace StickLab;

// One persistent configuration per normalized physical HID path.
public sealed class ControllerConfiguration
{
    public ProfileManager Profiles { get; }
    public CalibrationSettings Calibration { get; private set; }
    public List<StickPair> Undo { get; } = new();
    public List<StickPair> Redo { get; } = new();
    readonly string calibrationPath;
    readonly string outputPath;
    public string OutputChoice { get; private set; } = VirtualOutputRegistry.Auto;
    public void SaveOutputChoice(string choice)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        File.WriteAllText(outputPath + ".tmp", JsonSerializer.Serialize(choice));
        File.Move(outputPath + ".tmp", outputPath, true);
        OutputChoice = choice;
    }
    public ControllerConfiguration(string path, ProfileManager baseline, CalibrationSettings legacy)
    {
        var root = Path.Combine(AppStorage.Folder, "Controllers");
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path.ToUpperInvariant())));
        var folder = Path.Combine(root, key);
        bool first = !Directory.Exists(root) || !Directory.EnumerateFiles(root, "calibration.json", SearchOption.AllDirectories).Any();
        Profiles = new ProfileManager(folder, baseline.Data);
        calibrationPath = Path.Combine(folder, "calibration.json");
        outputPath = Path.Combine(folder, "output.json");
        try { if (File.Exists(outputPath)) OutputChoice = JsonSerializer.Deserialize<string>(File.ReadAllText(outputPath)) ?? VirtualOutputRegistry.Auto; } catch { OutputChoice = VirtualOutputRegistry.Auto; }
        if (File.Exists(calibrationPath))
            Calibration = JsonSerializer.Deserialize<CalibrationSettings>(File.ReadAllText(calibrationPath)) ?? throw new IOException("Invalid device calibration.");
        else { Calibration = first ? legacy : new CalibrationSettings(); SaveCalibration(Calibration); }
    }
    public void SaveCalibration(CalibrationSettings next)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(calibrationPath)!);
        File.WriteAllText(calibrationPath + ".tmp", JsonSerializer.Serialize(next, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(calibrationPath + ".tmp", calibrationPath, true);
        Calibration = next;
    }
}

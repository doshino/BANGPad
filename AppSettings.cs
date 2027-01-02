using System;
using System.IO;
using System.Text.Json;
using System.Diagnostics;
using System.Threading.Tasks;

namespace StickLab;
public sealed record AppSettings
{
    public string Theme {get;init;}="Crimson";
    public string Mode {get;init;}="Dark";
    public int Scale {get;init;}=100;
    public string CustomAccent {get;init;}="#FF3333";
    public bool MinimizeToTray {get;init;}=true;
    public bool CloseToTray {get;init;}
    public bool StartWithWindows {get;init;}
    public bool StartMinimized {get;init;}
    public bool RememberWindow {get;init;}=true;
    public bool AlwaysOnTop {get;init;}
    public bool AutoConnect {get;init;}=true;
    public bool AutoReconnect {get;init;}=true;
    public bool AutoVirtual {get;init;}
    public bool RememberController {get;init;}=true;
    public bool AimLine {get;init;}
    public bool Trail {get;init;}
    public bool RawInput {get;init;}=true;
    public bool CheckUpdates {get;init;}=true;
    public bool Notifications {get;init;}
    public bool LowBatteryAlerts {get;init;}=true;
    public int LowBatteryThreshold {get;init;}=20;
    public double? X {get;init;}
    public double? Y {get;init;}
    public double? Width {get;init;}
    public double? Height {get;init;}
    static string PathName => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BANGPad","settings.json");
    public static AppSettings Load(){try{return AppTheme.Normalize(JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(PathName))??new());}catch{return new();}}
    public void Save(){Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);File.WriteAllText(PathName+".tmp",JsonSerializer.Serialize(this,new JsonSerializerOptions{WriteIndented=true}));File.Move(PathName+".tmp",PathName,true);}
    public static async Task Startup(bool enabled){var p=new ProcessStartInfo("schtasks.exe"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true}; foreach(var a in enabled?new[]{"/Create","/TN","BANGPad Startup","/SC","ONLOGON","/TR","\""+Environment.ProcessPath+"\"","/RL","HIGHEST","/RU",Environment.UserDomainName+"\\"+Environment.UserName,"/IT","/F"}:new[]{"/Delete","/TN","BANGPad Startup","/F"})p.ArgumentList.Add(a);using var process=Process.Start(p)??throw new IOException("Task Scheduler unavailable");var err=process.StandardError.ReadToEndAsync();var output=process.StandardOutput.ReadToEndAsync();await process.WaitForExitAsync();if(process.ExitCode!=0)throw new IOException((await err)+ (await output));}
}

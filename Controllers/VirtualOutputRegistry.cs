using System;
namespace StickLab;

public static class VirtualOutputRegistry
{
    public const string Auto = "Automatic (Native)";
    public const string Xbox = "Xbox 360";
    public const string DS4 = "DualShock 4";
    public const string DS5 = "DualSense";
    public const string DS3 = "DualShock 3";
    public const string Edge = "DualSense Edge";
    public const string XboxOne = "Xbox One";
    public const string XboxOneS = "Xbox One S";
    public const string XboxSeries = "Xbox Series X/S";
    public const string XboxElite = "Xbox Elite Series 2";
    public const string SwitchPro = "Nintendo Switch Pro";
    public const string Stadia = "Google Stadia";
    public const string F310 = "Logitech F310";
    public static string[] AdvancedOptions => new[] { DS3, Edge, XboxOne, XboxOneS, XboxSeries, XboxElite, SwitchPro, Stadia, F310 };
    public const string Other = "Other (Advanced)";
    public static string[] MainOptions => new[] { Auto, DS4, Xbox, DS5, Other };
    public static bool IsAvailable(string choice, string profile) => choice is Auto or Xbox or DS4 or DS5 or DS3 or Edge or XboxOne or XboxOneS or XboxSeries or XboxElite or SwitchPro or Stadia or F310;
    public static string Normalize(string? choice, string profile) => choice != null && IsAvailable(choice, profile) ? choice : Auto;
    public static string? CompatibilityNote(string choice) => choice switch {
        SwitchPro => "Validated with Steam Input. Windows joy.cpl may display incorrect inputs.",
        XboxOne or XboxOneS or XboxSeries or XboxElite => "Validated in Steam. Windows may display a different device name; compatibility outside Steam is not fully verified.",
        _ => null
    };
    public static string Resolve(string choice, string native) => choice switch {
        Xbox => "xbox-360-wired", DS4 => "dualshock-4-v2", DS5 => "dualsense", DS3 => "dualshock-3", Edge => "dualsense-edge", XboxOne => "xbox-one-original", XboxOneS => "xbox-one-s", XboxSeries => "xbox-series-xs", XboxElite => "xbox-elite-v2", SwitchPro => "switch-pro-usb", Stadia => "stadia-controller-usb", F310 => "logitech-f310", _ => native
    };
}

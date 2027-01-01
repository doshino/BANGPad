using System;
namespace StickLab;

public static class VirtualOutputRegistry
{
    public const string Auto = "Automatic (Native)";
    public const string Xbox = "Xbox 360";
    public const string DS4 = "DualShock 4";
    public const string DS5 = "DualSense";
    public const string Other = "Other (Advanced)";
    public static string[] MainOptions => new[] { Auto, DS4, Xbox, DS5, Other };
    public static bool IsAvailable(string choice, string profile) => choice is Auto or Xbox or DS4 or DS5;
    public static string Normalize(string? choice, string profile) => choice != null && IsAvailable(choice, profile) ? choice : Auto;
    public static string Resolve(string choice, string native) => choice switch {
        Xbox => "xbox-360-wired", DS4 => "dualshock-4-v2", DS5 => "dualsense", _ => native
    };
}

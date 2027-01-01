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
    // Foundation: only existing native encoders are exposed as selectable.
    public static bool IsAvailable(string choice, string profile) => choice switch
    {
        Auto => true,
        Xbox => profile == "xbox-360-wired",
        DS4 => profile == "dualshock-4-v2" || profile == "dualshock-4-v1-full",
        DS5 => profile == "dualsense",
        _ => false
    };
    public static string Normalize(string? choice, string profile) =>
        choice != null && IsAvailable(choice, profile) ? choice : Auto;
}

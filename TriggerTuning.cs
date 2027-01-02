using System;
using System.Buffers.Binary;
namespace StickLab;
public readonly record struct TriggerTuning(double Inner = 0, double Outer = 0, double? Sensitivity = null, double? Exponent = null, ResponseCurve? CustomCurve = null, bool HairEnabled = false, double? Activation = null, double? Release = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public double EffectiveSensitivity => Sensitivity ?? 1;
    [System.Text.Json.Serialization.JsonIgnore]
    public double EffectiveExponent => Exponent ?? 1;
    [System.Text.Json.Serialization.JsonIgnore]
    public double EffectiveActivation => Activation ?? .15;
    [System.Text.Json.Serialization.JsonIgnore]
    public double EffectiveRelease => Release ?? .05;
    public bool Valid => double.IsFinite(EffectiveActivation) && double.IsFinite(EffectiveRelease) && EffectiveActivation >= .01 && EffectiveActivation <= 1 && EffectiveRelease >= 0 && EffectiveRelease < EffectiveActivation && double.IsFinite(EffectiveExponent) && EffectiveExponent >= .25 && EffectiveExponent <= 3 && double.IsFinite(Inner) && double.IsFinite(Outer) && Inner >= 0 && Inner <= .4 && Outer >= 0 && Outer <= .4 && double.IsFinite(EffectiveSensitivity) && EffectiveSensitivity >= 0 && EffectiveSensitivity <= 2;
    public double BeforeCurve(double input) => Math.Clamp(Math.Clamp((input - Inner) / (1 - Inner - Outer), 0, 1) * EffectiveSensitivity, 0, 1);
    public double EvaluateCurve(double input) => CustomCurve?.Evaluate(input) ?? (EffectiveExponent == 1 ? input : Math.Pow(input, EffectiveExponent));
    public byte Apply(byte value) => Inner == 0 && Outer == 0 && EffectiveSensitivity == 1 && EffectiveExponent == 1 && CustomCurve == null ? value : (byte)Math.Clamp(Math.Round(255 * EvaluateCurve(BeforeCurve(value / 255.0))), 0, 255);
    public static byte UpdateClick(byte keys, int mask, byte value) => (byte)((keys & ~mask) | (value > 0 ? mask : 0));
    public static void WriteNative(string profile, byte[] payload, byte left, byte right, bool changeLeft = true, bool changeRight = true)
    {
        if (profile.StartsWith("dualshock-4", StringComparison.Ordinal)) { if (changeLeft) { payload[7]=left; payload[5]=UpdateClick(payload[5],4,left); } if (changeRight) { payload[8]=right; payload[5]=UpdateClick(payload[5],8,right); } }
        else if (profile.StartsWith("dualsense", StringComparison.Ordinal)) { if (changeLeft) { payload[4]=left; payload[8]=UpdateClick(payload[8],4,left); } if (changeRight) { payload[5]=right; payload[8]=UpdateClick(payload[8],8,right); } }
        else if (profile=="xbox-360-wired") {
            double v=(right-left)/255.0;
            BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(8),(ushort)Math.Round(32768+v*(v<0?32768:32767)));
            BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(10),(ushort)(left*257));
            BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(12),(ushort)(right*257));
        }
    }
}

// One state per physical trigger and read loop; never serialized.
public struct HairTriggerState
{
    TriggerTuning previous;
    bool pressed;
    public void Reset() { previous = default; pressed = false; }
    public byte Apply(TriggerTuning tuning, byte raw)
    {
        if (previous != tuning) { pressed = false; previous = tuning; }
        byte analog = tuning.Apply(raw);
        if (!tuning.HairEnabled) { pressed = false; return analog; }
        double value = analog / 255.0;
        if (value >= tuning.EffectiveActivation) pressed = true;
        else if (value <= tuning.EffectiveRelease) pressed = false;
        return pressed ? (byte)255 : (byte)0;
    }
}

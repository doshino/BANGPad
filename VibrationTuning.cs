using System;
namespace StickLab;
public readonly record struct VibrationTuning(bool Enabled,int Left,int Right)
{
    public static VibrationTuning Default => new(true,100,100);
    public VibrationTuning Normalize()=>new(Enabled,Math.Clamp(Left,0,100),Math.Clamp(Right,0,100));
    public (byte Left,byte Right) Apply(byte left,byte right)=>Enabled?((byte)((left*Math.Clamp(Left,0,100)+50)/100),(byte)((right*Math.Clamp(Right,0,100)+50)/100)):((byte)0,(byte)0);
}
public readonly record struct RumblePreview(byte InputLeft,byte InputRight,byte OutputLeft,byte OutputRight);

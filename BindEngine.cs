using System;
namespace StickLab;

// Immutable sequence definition. Times are relative to the start, in milliseconds.
public readonly record struct BindStep(int AtMs, PadButton Press, PadButton Release);
public sealed class BindSequence
{
    readonly BindStep[] steps;
    public int DurationMs { get; }
    public int Count => steps.Length;
    public BindStep this[int index] => steps[index];
    public BindSequence(int durationMs, params BindStep[] actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if(durationMs < 1 || durationMs > 60000 || actions.Length == 0 || actions.Length > 1024)
            throw new ArgumentException("Invalid sequence size or duration");
        steps = (BindStep[])actions.Clone();
        int previous = -1;
        foreach(var step in steps)
        {
            if(step.AtMs < previous || step.AtMs < 0 || step.AtMs >= durationMs ||
                ((step.Press | step.Release) & ~ButtonRemapping.Eligible) != 0 ||
                (step.Press & step.Release) != 0)
                throw new ArgumentException("Invalid bind action");
            previous = step.AtMs;
        }
        DurationMs = durationMs;
    }
}

// Single-owner runtime; caller supplies monotonic elapsed milliseconds.
// Output is an overlay only, never a replacement for physical input.
public sealed class BindEngine
{
    BindSequence? sequence;
    long started;
    int next;
    PadButton held;
    public bool Active => sequence != null;
    public void Start(BindSequence definition, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(definition);
        Cancel(); sequence = definition; started = nowMs;
    }
    public PadButton Advance(long nowMs)
    {
        var current = sequence;
        if(current == null) return PadButton.None;
        if(nowMs < started || nowMs - started >= current.DurationMs)
        { Cancel(); return PadButton.None; }
        long elapsed = nowMs - started;
        while(next < current.Count && current[next].AtMs <= elapsed)
        {
            var action = current[next++];
            held = (held & ~action.Release) | action.Press;
        }
        return held;
    }
    public void Cancel() { sequence = null; next = 0; held = PadButton.None; }
}

// Digital overlay preserves physical input and analog trigger pressure.
public static class BindDigitalOutput
{
    public const PadButton Supported = ButtonRemapping.Eligible & ~(PadButton.LeftTrigger | PadButton.RightTrigger);
    static int Bit(PadButton b, PadButton flag, int mask) => (b & flag)!=0 ? mask : 0;
    static int Face(PadButton b) => Bit(b,PadButton.FaceWest,16)|Bit(b,PadButton.FaceSouth,32)|Bit(b,PadButton.FaceEast,64)|Bit(b,PadButton.FaceNorth,128);
    static int Keys(PadButton b) => Bit(b,PadButton.LeftBumper,1)|Bit(b,PadButton.RightBumper,2)|Bit(b,PadButton.Select,16)|Bit(b,PadButton.Start,32)|Bit(b,PadButton.LeftStick,64)|Bit(b,PadButton.RightStick,128);
    static int Hat(int h, PadButton b)
    {
        int x=h is 1 or 2 or 3?1:h is 5 or 6 or 7?-1:0;
        int y=h is 3 or 4 or 5?1:h is 7 or 0 or 1?-1:0;
        bool l=x<0||(b&PadButton.DPadLeft)!=0,r=x>0||(b&PadButton.DPadRight)!=0,u=y<0||(b&PadButton.DPadUp)!=0,d=y>0||(b&PadButton.DPadDown)!=0;
        return ((r?1:0)-(l?1:0),(d?1:0)-(u?1:0)) switch {(0,-1)=>0,(1,-1)=>1,(1,0)=>2,(1,1)=>3,(0,1)=>4,(-1,1)=>5,(-1,0)=>6,(-1,-1)=>7,_=>8};
    }
    public static UniversalControllerState Apply(UniversalControllerState s,PadButton b) => b==0?s:s with {HatFace=(byte)((s.HatFace&240)|Face(b)|Hat(s.HatFace&15,b)),Keys=(byte)(s.Keys|Keys(b))};
    public static bool NativeSupported(string profile)=>profile.StartsWith("dualshock-4",StringComparison.Ordinal)||profile.StartsWith("dualsense",StringComparison.Ordinal)||profile=="xbox-360-wired";
    public static void WriteNative(string profile,byte[] payload,PadButton b)
    {
        if(b==0)return;
        if(profile.StartsWith("dualshock-4",StringComparison.Ordinal)||profile.StartsWith("dualsense",StringComparison.Ordinal))
        {int i=profile.StartsWith("dualshock-4",StringComparison.Ordinal)?4:7;payload[i]=(byte)((payload[i]&240)|Face(b)|Hat(payload[i]&15,b));payload[i+1]|=(byte)Keys(b);}
        else if(profile=="xbox-360-wired")
        {int bits=System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(14));int f=Face(b),k=Keys(b),h=(bits>>10)&15;h=Hat(h>=1&&h<=8?h-1:8,b);bits=(bits&~(15<<10))|((h<8?h+1:0)<<10)|((f&32)>>5)|((f&64)>>5)|((f&16)>>2)|((f&128)>>4)|((k&3)<<4)|((k&240)<<2);System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(14),(ushort)bits);}
    }
}

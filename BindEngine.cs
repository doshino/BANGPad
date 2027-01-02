using System;
namespace StickLab;

// Immutable sequence definition. Times are relative to the start, in milliseconds.
public readonly record struct BindStep(int AtMs, PadButton Press, PadButton Release, BindAnalog? Analog = null);
public readonly record struct BindAnalog(double? LX=null,double? LY=null,double? RX=null,double? RY=null,byte? LT=null,byte? RT=null)
{
 public bool Valid => ValidAxis(LX)&&ValidAxis(LY)&&ValidAxis(RX)&&ValidAxis(RY);
 static bool ValidAxis(double? v)=>v is null || (double.IsFinite(v.Value)&&Math.Abs(v.Value)<=1);
 public ControllerState Apply(ControllerState s)=>new(LX??s.X,LY??s.Y,RX??s.RX,RY??s.RY);
 public UniversalControllerState ApplyTriggers(UniversalControllerState s)=>s with {LT=LT??s.LT,RT=RT??s.RT,Keys=RT.HasValue?TriggerTuning.UpdateClick(LT.HasValue?TriggerTuning.UpdateClick(s.Keys,4,LT.Value):s.Keys,8,RT.Value):LT.HasValue?TriggerTuning.UpdateClick(s.Keys,4,LT.Value):s.Keys};
}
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
                (step.Press & step.Release) != 0 || step.Analog is { Valid: false })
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
    public BindAnalog Analog {get; private set;}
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
            if(action.Analog is {} analog) Analog=analog;
        }
        return held;
    }
    public void Cancel() { sequence = null; next = 0; held = PadButton.None; Analog=default; }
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

public enum BindActivationMode { OnPress, OnRelease, WhileHeld, Toggle, RepeatCount }
public sealed record BindActivation(BindSequence Sequence, PadButton Button, BindActivationMode Mode, int Count=1);
public sealed class BindActivationRuntime
{
    BindActivation? config;
    bool initialized, previous, running;
    int remaining;
    public void Configure(BindActivation? value, BindEngine engine)
    { config=value; initialized=previous=running=false; remaining=0; engine.Cancel(); }
    public PadButton Advance(ButtonSample sample, long now, BindEngine engine)
    {
        var c=config;
        if(c==null)return engine.Advance(now);
        if(!sample.Available || (sample.Supported & c.Button)!=c.Button)
        { Configure(c,engine); return 0; }
        bool down=(sample.Pressed & c.Button)==c.Button;
        if(!initialized){if(!down){initialized=true;previous=false;}return 0;}
        bool press=down&&!previous, release=!down&&previous; previous=down;
        if(c.Mode==BindActivationMode.WhileHeld && release || c.Mode==BindActivationMode.Toggle && press && running)
        {running=false;remaining=0;engine.Cancel();return 0;}
        if((c.Mode==BindActivationMode.OnRelease?release:press))
        {running=true;remaining=c.Mode==BindActivationMode.RepeatCount?Math.Clamp(c.Count,1,50):1;engine.Start(c.Sequence,now);}
        var output=engine.Advance(now);
        if(running&&!engine.Active)
        {
            if(c.Mode==BindActivationMode.Toggle || c.Mode==BindActivationMode.WhileHeld && down || c.Mode==BindActivationMode.RepeatCount && --remaining>0)
            {engine.Start(c.Sequence,now);return engine.Advance(now);}
            running=false;
        }
        return output;
    }
}

// Presets use absolute elapsed time rather than restarting each rounded cycle.
public sealed record GameBind(PadButton Activation, PadButton Jump, PadButton Roll, BindAnalog Direction, int Cps)
{
    public bool Valid => Single(Activation) && Single(Jump) && (Roll==0 || Single(Roll)) && Activation!=Jump && Activation!=Roll && Jump!=Roll && Direction.Valid && (Roll!=0 ? Cps==0 : Cps>=5 && Cps<=60);
    static bool Single(PadButton b) => b!=0 && (b & BindDigitalOutput.Supported)==b && (((uint)b & ((uint)b-1))==0);
}
public sealed class GameBindRuntime
{
    GameBind? config;
    bool ready, held;
    long start;
    public BindAnalog Analog {get; private set;}
    public void Configure(GameBind? value){config=value;ready=held=false;Analog=default;}
    public PadButton Advance(ButtonSample sample,long now)
    {
        Analog=default;
        var c=config;
        if(c==null || !sample.Available || (sample.Supported & c.Activation)!=c.Activation){ready=held=false;return 0;}
        bool down=(sample.Pressed & c.Activation)!=0;
        if(!down){ready=true;held=false;return 0;}
        if(!ready)return 0;
        if(!held){held=true;start=now;}
        Analog=c.Direction;
        if(c.Roll!=0)return c.Jump|c.Roll;
        return ((Math.Max(0,now-start)%1000)*c.Cps%1000)<500 ? c.Jump : 0;
    }
}

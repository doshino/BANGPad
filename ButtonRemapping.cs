using System;
using System.Buffers.Binary;
namespace StickLab;
// Immutable snapshot: UI publishes a new map, report loop reads it once.
public sealed class ButtonRemapping
{
    public const PadButton Eligible = PadButton.FaceSouth|PadButton.FaceEast|PadButton.FaceWest|PadButton.FaceNorth|PadButton.LeftBumper|PadButton.RightBumper|PadButton.Select|PadButton.Start|PadButton.DPadUp|PadButton.DPadDown|PadButton.DPadLeft|PadButton.DPadRight;
    readonly PadButton[] destinations;
    public static ButtonRemapping Identity { get; } = new();
    public bool IsIdentity { get; }
    public ButtonRemapping() { destinations=new PadButton[18]; for(int i=0;i<18;i++) destinations[i]=(PadButton)(1u<<i); IsIdentity=true; }
    ButtonRemapping(PadButton[] d) { destinations=d; IsIdentity=true; for(int i=0;i<18;i++) if(d[i]!=(PadButton)(1u<<i)) IsIdentity=false; }
    public static bool CanMap(PadButton b) { uint v=(uint)b; return v!=0&&(v&(v-1))==0&&(b&Eligible)!=0; }
    public PadButton Destination(PadButton b) { if(!CanMap(b)) return b; return destinations[System.Numerics.BitOperations.TrailingZeroCount((uint)b)]; }
    public ButtonRemapping With(PadButton source,PadButton target) { if(!CanMap(source)||(target!=PadButton.None&&!CanMap(target))) throw new ArgumentException("Unsupported mapping"); var d=(PadButton[])destinations.Clone(); d[System.Numerics.BitOperations.TrailingZeroCount((uint)source)]=target; return new(d); }
    public ButtonRemapping Swap(PadButton first,PadButton second) { if(!CanMap(first)||!CanMap(second)) throw new ArgumentException("Unsupported swap"); return With(first,second).With(second,first); }
    public PadButton Apply(PadButton pressed) { if(IsIdentity)return pressed; PadButton result=pressed&~Eligible; for(int i=0;i<18;i++) { var bit=(PadButton)(1u<<i); if((pressed&Eligible&bit)!=0) result|=destinations[i]; } return result; }
    static int Hat(PadButton b) { int x=((b&PadButton.DPadRight)!=0?1:0)-((b&PadButton.DPadLeft)!=0?1:0), y=((b&PadButton.DPadDown)!=0?1:0)-((b&PadButton.DPadUp)!=0?1:0); return (x,y) switch {(0,-1)=>0,(1,-1)=>1,(1,0)=>2,(1,1)=>3,(0,1)=>4,(-1,1)=>5,(-1,0)=>6,(-1,-1)=>7,_=>8}; }
    static int B(PadButton b,PadButton key,int mask)=>(b&key)!=0?mask:0;
    public UniversalControllerState Apply(UniversalControllerState state,ButtonSample sample) {
        if(IsIdentity||!sample.Available)return state;
        var b=Apply(sample.Pressed);
        return state with { HatFace=(byte)(Hat(b)|B(b,PadButton.FaceSouth,32)|B(b,PadButton.FaceEast,64)|B(b,PadButton.FaceWest,16)|B(b,PadButton.FaceNorth,128)), Keys=(byte)((state.Keys&0xcc)|B(b,PadButton.LeftBumper,1)|B(b,PadButton.RightBumper,2)|B(b,PadButton.Select,16)|B(b,PadButton.Start,32)) };
    }
    public void WriteNative(string profile,byte[] payload,ButtonSample sample) {
        if(IsIdentity||!sample.Available)return;
        var s=Apply(new UniversalControllerState(default,0,0,0,0,0),sample);
        int f=s.HatFace,k=s.Keys,h=f&15;
        if(profile.StartsWith("dualshock-4",StringComparison.Ordinal)||profile.StartsWith("dualsense",StringComparison.Ordinal)) { int i=profile.StartsWith("dualshock-4",StringComparison.Ordinal)?4:7; payload[i]=s.HatFace; payload[i+1]=(byte)((payload[i+1]&0xcc)|k); }
        else if(profile=="xbox-360-wired") { int old=BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(14)); int bits=((f&32)>>5)|((f&64)>>5)|((f&16)>>2)|((f&128)>>4)|((k&3)<<4)|((k&48)<<2)|((h<8?h+1:0)<<10); BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(14),(ushort)((old&~0x3cff)|bits)); }
    }
}

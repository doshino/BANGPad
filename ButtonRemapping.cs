using System;
using System.Buffers.Binary;
namespace StickLab;
// Immutable snapshot: UI publishes a new map, report loop reads it once.
[System.Text.Json.Serialization.JsonConverter(typeof(ButtonRemappingJsonConverter))]
public sealed class ButtonRemapping : IEquatable<ButtonRemapping>
{
    public const PadButton Eligible = PadButton.FaceSouth|PadButton.FaceEast|PadButton.FaceWest|PadButton.FaceNorth|PadButton.LeftBumper|PadButton.RightBumper|PadButton.Select|PadButton.Start|PadButton.DPadUp|PadButton.DPadDown|PadButton.DPadLeft|PadButton.DPadRight|PadButton.LeftStick|PadButton.RightStick|PadButton.LeftTrigger|PadButton.RightTrigger;
    readonly PadButton[] destinations;
    public int Threshold { get; } = 50;
    public static ButtonRemapping Identity { get; } = new();
    public bool IsIdentity { get; }
    public ButtonRemapping() { destinations=new PadButton[18]; for(int i=0;i<18;i++) destinations[i]=(PadButton)(1u<<i); IsIdentity=true; }
    ButtonRemapping(PadButton[] d,int threshold) { destinations=d; Threshold=threshold; IsIdentity=true; for(int i=0;i<18;i++) if(d[i]!=(PadButton)(1u<<i)) IsIdentity=false; }
    public static bool CanMap(PadButton b) { uint v=(uint)b; return v!=0&&(v&(v-1))==0&&(b&Eligible)!=0; }
    public PadButton Destination(PadButton b) { if(!CanMap(b)) return b; return destinations[System.Numerics.BitOperations.TrailingZeroCount((uint)b)]; }
    public ButtonRemapping With(PadButton source,PadButton target) { if(!CanMap(source)||(target!=PadButton.None&&!CanMap(target))) throw new ArgumentException("Unsupported mapping"); var d=(PadButton[])destinations.Clone(); d[System.Numerics.BitOperations.TrailingZeroCount((uint)source)]=target; return new(d,Threshold); }
    public ButtonRemapping Swap(PadButton first,PadButton second) { if(!CanMap(first)||!CanMap(second)) throw new ArgumentException("Unsupported swap"); return With(first,second).With(second,first); }
    public PadButton Apply(PadButton pressed) { if(IsIdentity)return pressed; PadButton result=pressed&~Eligible; for(int i=0;i<18;i++) { var bit=(PadButton)(1u<<i); if((pressed&Eligible&bit)!=0) result|=destinations[i]; } return result; }
    public bool Equals(ButtonRemapping? other) { if(other is null || Threshold!=other.Threshold)return false; for(int i=0;i<18;i++)if(destinations[i]!=other.destinations[i])return false;return true; }
    public override bool Equals(object? other)=>other is ButtonRemapping m&&Equals(m);
    public override int GetHashCode(){var h=new HashCode();h.Add(Threshold);foreach(var d in destinations)h.Add(d);return h.ToHashCode();}
    static int Hat(PadButton b) { int x=((b&PadButton.DPadRight)!=0?1:0)-((b&PadButton.DPadLeft)!=0?1:0), y=((b&PadButton.DPadDown)!=0?1:0)-((b&PadButton.DPadUp)!=0?1:0); return (x,y) switch {(0,-1)=>0,(1,-1)=>1,(1,0)=>2,(1,1)=>3,(0,1)=>4,(-1,1)=>5,(-1,0)=>6,(-1,-1)=>7,_=>8}; }
    static int B(PadButton b,PadButton key,int mask)=>(b&key)!=0?mask:0;
    public ButtonRemapping WithThreshold(int value)=>new(destinations,Math.Clamp(value,1,100));
    public (PadButton Buttons,byte Left,byte Right) Route(ButtonSample sample,TriggerSample pressure) {
        var pressed=sample.Pressed; var result=pressed&~Eligible; byte left=0,right=0;
        for(int i=0;i<16;i++) { var source=(PadButton)(1u<<i); var target=Destination(source);
            bool analog=source==PadButton.LeftTrigger||source==PadButton.RightTrigger;
            byte v=analog&&pressure.Available?(source==PadButton.LeftTrigger?pressure.Left:pressure.Right):(byte)((pressed&source)!=0?255:0);
            if(target==PadButton.LeftTrigger) left=Math.Max(left,v);
            else if(target==PadButton.RightTrigger) right=Math.Max(right,v);
            else if(v>0&&(!analog||v*100>=Threshold*255))result|=target;
        }
        if(left>0)result|=PadButton.LeftTrigger;if(right>0)result|=PadButton.RightTrigger;
        return (result,left,right);
    }
    public UniversalControllerState Apply(UniversalControllerState state,ButtonSample sample,TriggerSample pressure=default) {
        if(IsIdentity||!sample.Available)return state;
        var r=Route(sample,pressure);var b=r.Buttons;
        return state with { LT=r.Left,RT=r.Right,HatFace=(byte)(Hat(b)|B(b,PadButton.FaceSouth,32)|B(b,PadButton.FaceEast,64)|B(b,PadButton.FaceWest,16)|B(b,PadButton.FaceNorth,128)), Keys=(byte)(B(b,PadButton.LeftBumper,1)|B(b,PadButton.RightBumper,2)|B(b,PadButton.LeftTrigger,4)|B(b,PadButton.RightTrigger,8)|B(b,PadButton.Select,16)|B(b,PadButton.Start,32)|B(b,PadButton.LeftStick,64)|B(b,PadButton.RightStick,128)) };
    }
    public void WriteNative(string profile,byte[] payload,ButtonSample sample,TriggerSample pressure=default) {
        if(IsIdentity||!sample.Available)return;
        var s=Apply(new UniversalControllerState(default,0,0,0,0,0),sample,pressure);
        int f=s.HatFace,k=s.Keys,h=f&15;
        if(profile.StartsWith("dualshock-4",StringComparison.Ordinal)||profile.StartsWith("dualsense",StringComparison.Ordinal)) { int i=profile.StartsWith("dualshock-4",StringComparison.Ordinal)?4:7; payload[i]=s.HatFace; payload[i+1]=s.Keys; TriggerTuning.WriteNative(profile,payload,s.LT,s.RT); }
        else if(profile=="xbox-360-wired") { int bits=((f&32)>>5)|((f&64)>>5)|((f&16)>>2)|((f&128)>>4)|((k&3)<<4)|((k&240)<<2)|((h<8?h+1:0)<<10); BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(14),(ushort)bits); TriggerTuning.WriteNative(profile,payload,s.LT,s.RT); }
    }
}

public sealed class ButtonRemappingJsonConverter : System.Text.Json.Serialization.JsonConverter<ButtonRemapping>
{
    public override ButtonRemapping Read(ref System.Text.Json.Utf8JsonReader reader, Type type, System.Text.Json.JsonSerializerOptions options)
    {
        using var doc=System.Text.Json.JsonDocument.ParseValue(ref reader); var root=doc.RootElement;
        int threshold=root.GetProperty("Threshold").GetInt32(); if(threshold<1||threshold>100)throw new System.Text.Json.JsonException("Invalid mapping threshold");
        var map=ButtonRemapping.Identity.WithThreshold(threshold); var seen=new System.Collections.Generic.HashSet<PadButton>();
        foreach(var item in root.GetProperty("Mappings").EnumerateArray()) { var source=(PadButton)item.GetProperty("Source").GetUInt32(); var target=(PadButton)item.GetProperty("Target").GetUInt32(); if(!ButtonRemapping.CanMap(source)||(target!=PadButton.None&&!ButtonRemapping.CanMap(target))||!seen.Add(source))throw new System.Text.Json.JsonException("Invalid button mapping"); map=map.With(source,target); }
        return map;
    }
    public override void Write(System.Text.Json.Utf8JsonWriter writer,ButtonRemapping value,System.Text.Json.JsonSerializerOptions options)
    {
        writer.WriteStartObject();writer.WriteNumber("Threshold",value.Threshold);writer.WriteStartArray("Mappings");for(int i=0;i<18;i++){var source=(PadButton)(1u<<i);if(!ButtonRemapping.CanMap(source))continue;var target=value.Destination(source);if(target==source)continue;writer.WriteStartObject();writer.WriteNumber("Source",(uint)source);writer.WriteNumber("Target",(uint)target);writer.WriteEndObject();}writer.WriteEndArray();writer.WriteEndObject();
    }
}

using System;
using System.Buffers.Binary;
namespace StickLab;

// Canonical buttons: Sony face nibble, common shoulder/menu bits, PS/touch.
public readonly record struct UniversalControllerState(ControllerState Axes, byte HatFace, byte Keys, byte Special, byte LT, byte RT);
public static class UniversalOutputEncoder
{
    public static UniversalControllerState Decode(IControllerAdapter adapter, byte[] report, byte[] native, ControllerState axes)
    {
        if (adapter is DualShock3Adapter)
            return new(axes, (byte)((report[5]&15) | ((report[5]&0x40)>>1) | ((report[5]&0x20)<<1) | ((report[5]&0x80)>>3) | ((report[5]&0x10)<<3)),
                (byte)(((report[6]&0xC0)>>6) | ((report[6]&0x30)>>2) | ((report[6]&1)<<4) | ((report[6]&8)<<2) | ((report[6]&6)<<5)), (byte)(report[7]&1),report[8],report[9]);
        if (adapter.Profile.StartsWith("dualshock-4",StringComparison.Ordinal))
            return new(axes,native[4],native[5],(byte)(native[6]&3),native[7],native[8]);
        if (adapter.Profile.StartsWith("dualsense",StringComparison.Ordinal))
            return new(axes,native[7],native[8],(byte)(native[9]&3),native[4],native[5]);
        ushort keys=BinaryPrimitives.ReadUInt16LittleEndian(native.AsSpan(14));
        int hat=(keys>>10)&15;
        int face=((keys&1)<<5)|((keys&2)<<5)|((keys&4)<<2)|((keys&8)<<4);
        int common=((keys&0x30)>>4)|((keys&0x3c0)>>2);
        byte lt=(byte)(BinaryPrimitives.ReadUInt16LittleEndian(native.AsSpan(10))/257);
        byte rt=(byte)(BinaryPrimitives.ReadUInt16LittleEndian(native.AsSpan(12))/257);
        return new(axes,(byte)(face|(hat is >=1 and <=8?hat-1:8)),(byte)(common|(lt>0?4:0)|(rt>0?8:0)),0,lt,rt);
    }
    static byte Axis(double v)=>(byte)Math.Clamp(Math.Round(128+Math.Clamp(v,-1,1)*(v<0?128:127)),0,255);
    static ushort Wide(double v)=>(ushort)Math.Clamp(Math.Round(32768+Math.Clamp(v,-1,1)*(v<0?32768:32767)),0,65535);
    public static int Length(string profile)=>profile=="xbox-360-wired"?18:63;
    public static void Encode(UniversalControllerState s,string profile,byte[] payload)
    {
        Array.Clear(payload); var a=s.Axes; var b=payload.AsSpan();
        if(profile=="xbox-360-wired") {
            BinaryPrimitives.WriteUInt16LittleEndian(b,Wide(a.X)); BinaryPrimitives.WriteUInt16LittleEndian(b[2..],Wide(a.Y));
            BinaryPrimitives.WriteUInt16LittleEndian(b[4..],Wide(a.RX)); BinaryPrimitives.WriteUInt16LittleEndian(b[6..],Wide(a.RY));
            BinaryPrimitives.WriteUInt16LittleEndian(b[8..],Wide((s.RT-s.LT)/255.0));
            BinaryPrimitives.WriteUInt16LittleEndian(b[10..],(ushort)(s.LT*257)); BinaryPrimitives.WriteUInt16LittleEndian(b[12..],(ushort)(s.RT*257));
            int f=s.HatFace,k=s.Keys,h=f&15;
            int buttons=((f&0x20)>>5)|((f&0x40)>>5)|((f&0x10)>>2)|((f&0x80)>>4)|((k&3)<<4)|((k&0xf0)<<2);
            BinaryPrimitives.WriteUInt16LittleEndian(b[14..],(ushort)(buttons|((h<8?h+1:0)<<10))); return;
        }
        payload[0]=Axis(a.X);payload[1]=Axis(a.Y);payload[2]=Axis(a.RX);payload[3]=Axis(a.RY);
        if(profile=="dualsense") {payload[4]=s.LT;payload[5]=s.RT;payload[7]=s.HatFace;payload[8]=s.Keys;payload[9]=s.Special;payload[32]=0x80;payload[36]=0x80;}
        else {payload[4]=s.HatFace;payload[5]=s.Keys;payload[6]=s.Special;payload[7]=s.LT;payload[8]=s.RT;payload[35]=0x80;payload[39]=0x80;}
    }
}

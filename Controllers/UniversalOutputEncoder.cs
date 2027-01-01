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
    static bool ModernXbox(string profile) => profile is "xbox-one-original" or "xbox-one-s" or "xbox-series-xs" or "xbox-elite-v2";
    public static int Length(string profile) => profile switch {
        "xbox-360-wired" => 18, "dualshock-3" or "switch-pro-usb" => 48,
        "stadia-controller-usb" => 9, "logitech-f310" => 7,
        _ => ModernXbox(profile) ? 17 : 63
    };
    static int Bit(bool on, int index) => on ? 1 << index : 0;
    static int Buttons(UniversalControllerState s, int south, int east, int west, int north,
        int lb, int rb, int lt, int rt, int back, int start, int ls, int rs, int guide)
    {
        int f=s.HatFace,k=s.Keys;
        int B(bool on,int index)=>index>=0?Bit(on,index):0;
        return B((f&32)!=0,south)|B((f&64)!=0,east)|B((f&16)!=0,west)|B((f&128)!=0,north)
            |B((k&1)!=0,lb)|B((k&2)!=0,rb)|B(s.LT>0||(k&4)!=0,lt)|B(s.RT>0||(k&8)!=0,rt)
            |B((k&16)!=0,back)|B((k&32)!=0,start)|B((k&64)!=0,ls)|B((k&128)!=0,rs)|B((s.Special&1)!=0,guide);
    }
    static ushort Trigger10(byte v)=>(ushort)((v*1023+127)/255);

    static void WriteSwitchStick(Span<byte> b,double x,double y)
    {
        int sx=(int)Math.Round(2048+1536*Math.Clamp(x,-1,1));
        int sy=(int)Math.Round(2048-1536*Math.Clamp(y,-1,1));
        b[0]=(byte)sx; b[1]=(byte)((sx>>8)|((sy&15)<<4)); b[2]=(byte)(sy>>4);
    }

    public static void Encode(UniversalControllerState s,string profile,byte[] payload)
    {
        Array.Clear(payload); var a=s.Axes; var b=payload.AsSpan();
        if(payload.Length != Length(profile)) throw new ArgumentException("Unexpected output payload size",nameof(payload));
        int hat=s.HatFace&15;
        if(ModernXbox(profile)) {
            BinaryPrimitives.WriteUInt16LittleEndian(b,Wide(a.X)); BinaryPrimitives.WriteUInt16LittleEndian(b[2..],Wide(a.Y));
            BinaryPrimitives.WriteUInt16LittleEndian(b[4..],Wide(a.RX)); BinaryPrimitives.WriteUInt16LittleEndian(b[6..],Wide(a.RY));
            BinaryPrimitives.WriteUInt16LittleEndian(b[8..],Trigger10(s.LT)); BinaryPrimitives.WriteUInt16LittleEndian(b[10..],Trigger10(s.RT));
            BinaryPrimitives.WriteUInt16LittleEndian(b[12..],(ushort)Buttons(s,0,1,2,3,4,5,-1,-1,6,7,8,9,-1));
            b[14]=(byte)(hat<8?hat+1:0); b[15]=(byte)(s.Special&1); return;
        }
        if(profile=="switch-pro-usb") {
            int f=s.HatFace,k=s.Keys;
            b[2]=(byte)(Bit((f&0x10)!=0,0)|Bit((f&0x80)!=0,1)|Bit((f&0x20)!=0,2)|Bit((f&0x40)!=0,3)|Bit((k&2)!=0,6)|Bit(s.RT>0||(k&8)!=0,7));
            b[3]=(byte)(Bit((k&16)!=0,0)|Bit((k&32)!=0,1)|Bit((k&128)!=0,2)|Bit((k&64)!=0,3)|Bit((s.Special&1)!=0,4)|Bit((s.Special&2)!=0,5));
            int d=hat switch {0=>2,1=>6,2=>4,3=>5,4=>1,5=>9,6=>8,7=>10,_=>0};
            b[4]=(byte)(d|Bit((k&1)!=0,6)|Bit(s.LT>0||(k&4)!=0,7));
            WriteSwitchStick(b[5..],a.X,a.Y); WriteSwitchStick(b[8..],a.RX,a.RY); return;
        }
        if(profile=="stadia-controller-usb") {
            b[0]=(byte)(hat<8?hat:8);
            BinaryPrimitives.WriteUInt16LittleEndian(b[1..],(ushort)Buttons(s,0,1,2,3,4,5,-1,-1,6,7,9,10,8));
            b[3]=(byte)Math.Max(1,(int)Axis(a.X)); b[4]=(byte)Math.Max(1,(int)Axis(a.Y));
            b[5]=(byte)Math.Max(1,(int)Axis(a.RX)); b[6]=(byte)Math.Max(1,(int)Axis(a.RY)); b[7]=s.LT; b[8]=s.RT; return;
        }
        if(profile=="logitech-f310") {
            b[0]=Axis(a.X); b[1]=Axis(a.Y); b[2]=Axis(a.RX); b[3]=Axis(a.RY);
            int buttons=Buttons(s,1,2,0,3,4,5,6,7,8,9,10,11,-1);
            BinaryPrimitives.WriteUInt16LittleEndian(b[4..],(ushort)((buttons<<4)|(hat<8?hat:8))); return;
        }
        if(profile=="xbox-360-wired") {
            BinaryPrimitives.WriteUInt16LittleEndian(b,Wide(a.X)); BinaryPrimitives.WriteUInt16LittleEndian(b[2..],Wide(a.Y));
            BinaryPrimitives.WriteUInt16LittleEndian(b[4..],Wide(a.RX)); BinaryPrimitives.WriteUInt16LittleEndian(b[6..],Wide(a.RY));
            BinaryPrimitives.WriteUInt16LittleEndian(b[8..],Wide((s.RT-s.LT)/255.0));
            BinaryPrimitives.WriteUInt16LittleEndian(b[10..],(ushort)(s.LT*257)); BinaryPrimitives.WriteUInt16LittleEndian(b[12..],(ushort)(s.RT*257));
            int f=s.HatFace,k=s.Keys,h=f&15;
            int buttons=((f&0x20)>>5)|((f&0x40)>>5)|((f&0x10)>>2)|((f&0x80)>>4)|((k&3)<<4)|((k&0xf0)<<2);
            BinaryPrimitives.WriteUInt16LittleEndian(b[14..],(ushort)(buttons|((h<8?h+1:0)<<10))); return;
        }
        if (profile=="dualshock-3") {
            int h=s.HatFace&15, f=s.HatFace, k=s.Keys;
            int d=h switch {0=>1,1=>3,2=>2,3=>6,4=>4,5=>12,6=>8,7=>9,_=>0};
            payload[1]=(byte)(((k&0x10)>>4)|((k&0xC0)>>5)|((k&0x20)>>2)|(d<<4));
            payload[2]=(byte)(((k&12)>>2)|((k&3)<<2)|((f&0x80)>>3)|((f&0x40)>>1)|((f&0x20)<<1)|((f&0x10)<<3));
            payload[3]=(byte)(s.Special&1);
            payload[5]=Axis(a.X);payload[6]=Axis(a.Y);payload[7]=Axis(a.RX);payload[8]=Axis(a.RY);
            for(int i=0;i<4;i++) payload[13+i]=(byte)((d&(1<<i))!=0?255:0);
            payload[17]=s.LT;payload[18]=s.RT;
            payload[19]=(byte)((k&1)!=0?255:0);payload[20]=(byte)((k&2)!=0?255:0);
            for(int i=0;i<4;i++) payload[21+i]=(byte)((f&(0x80>>i))!=0?255:0);
            payload[29]=238;
            for(int i=40;i<=46;i+=2) BinaryPrimitives.WriteUInt16BigEndian(b[i..],512);
            return;
        }
        payload[0]=Axis(a.X);payload[1]=Axis(a.Y);payload[2]=Axis(a.RX);payload[3]=Axis(a.RY);
        if(profile is "dualsense" or "dualsense-edge") {payload[4]=s.LT;payload[5]=s.RT;payload[7]=s.HatFace;payload[8]=s.Keys;payload[9]=s.Special;payload[32]=0x80;payload[36]=0x80;if(profile=="dualsense-edge"){payload[41]=9;payload[42]=9;payload[48]=128;}}
        else {payload[4]=s.HatFace;payload[5]=s.Keys;payload[6]=s.Special;payload[7]=s.LT;payload[8]=s.RT;payload[35]=0x80;payload[39]=0x80;}
    }
}

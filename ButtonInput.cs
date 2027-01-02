using System;
using System.Buffers.Binary;
namespace StickLab;
[Flags]
public enum PadButton : uint
{
    None=0, FaceSouth=1u<<0, FaceEast=1u<<1, FaceWest=1u<<2, FaceNorth=1u<<3,
    LeftBumper=1u<<4, RightBumper=1u<<5, LeftTrigger=1u<<6, RightTrigger=1u<<7,
    LeftStick=1u<<8, RightStick=1u<<9, DPadUp=1u<<10, DPadDown=1u<<11,
    DPadLeft=1u<<12, DPadRight=1u<<13, Select=1u<<14, Start=1u<<15, Home=1u<<16, Touchpad=1u<<17
}
public readonly record struct ButtonSample(bool Available, PadButton Pressed, PadButton Supported);
public static class ButtonInput
{
    const PadButton Common=(PadButton)((1u<<16)-1);
    static PadButton Bit(int value,int mask,PadButton button) => (value&mask)!=0?button:PadButton.None;
    static PadButton Hat(int h) => h switch {0=>PadButton.DPadUp,1=>PadButton.DPadUp|PadButton.DPadRight,2=>PadButton.DPadRight,3=>PadButton.DPadRight|PadButton.DPadDown,4=>PadButton.DPadDown,5=>PadButton.DPadDown|PadButton.DPadLeft,6=>PadButton.DPadLeft,7=>PadButton.DPadLeft|PadButton.DPadUp,_=>PadButton.None};
    public static ButtonSample Read(IControllerAdapter adapter,byte[] report,int count)
    {
        if(count<=0 || count>report.Length || !adapter.IsValidReport(report,count)) return default;
        if(adapter is XInputAdapter)
        {
            if(count<4)return default;
            int k=BinaryPrimitives.ReadUInt16LittleEndian(report);
            var b=Bit(k,0x1000,PadButton.FaceSouth)|Bit(k,0x2000,PadButton.FaceEast)|Bit(k,0x4000,PadButton.FaceWest)|Bit(k,0x8000,PadButton.FaceNorth)|Bit(k,0x100,PadButton.LeftBumper)|Bit(k,0x200,PadButton.RightBumper)|Bit(k,0x40,PadButton.LeftStick)|Bit(k,0x80,PadButton.RightStick)|Bit(k,1,PadButton.DPadUp)|Bit(k,2,PadButton.DPadDown)|Bit(k,4,PadButton.DPadLeft)|Bit(k,8,PadButton.DPadRight)|Bit(k,0x20,PadButton.Select)|Bit(k,0x10,PadButton.Start);
            if(report[2]>0)b|=PadButton.LeftTrigger; if(report[3]>0)b|=PadButton.RightTrigger;
            return new(true,b,Common);
        }
        if(adapter is DualShock3Adapter)
        {
            if(count<10)return default;
            int f=report[5],k=report[6];
            return new(true,Hat(f&15)|Bit(f,0x40,PadButton.FaceSouth)|Bit(f,0x20,PadButton.FaceEast)|Bit(f,0x80,PadButton.FaceWest)|Bit(f,0x10,PadButton.FaceNorth)|Bit(k,0x40,PadButton.LeftBumper)|Bit(k,0x80,PadButton.RightBumper)|Bit(k,0x10,PadButton.LeftTrigger)|Bit(k,0x20,PadButton.RightTrigger)|Bit(k,2,PadButton.LeftStick)|Bit(k,4,PadButton.RightStick)|Bit(k,1,PadButton.Select)|Bit(k,8,PadButton.Start)|Bit(report[7],1,PadButton.Home),Common|PadButton.Home);
        }
        int offset=adapter switch { DualShock4BluetoothAdapter=>report[0]==0x11?7:5, DualShock4Adapter=>5, DualSenseAdapter=>report[0]==0x31?9:adapter.Connection=="Bluetooth"?5:8, _=>-1 };
        if(offset<0 || count<offset+3)return default;
        int face=report[offset],keys=report[offset+1],special=report[offset+2];
        return new(true,Hat(face&15)|Bit(face,0x20,PadButton.FaceSouth)|Bit(face,0x40,PadButton.FaceEast)|Bit(face,0x10,PadButton.FaceWest)|Bit(face,0x80,PadButton.FaceNorth)|Bit(keys,1,PadButton.LeftBumper)|Bit(keys,2,PadButton.RightBumper)|Bit(keys,4,PadButton.LeftTrigger)|Bit(keys,8,PadButton.RightTrigger)|Bit(keys,64,PadButton.LeftStick)|Bit(keys,128,PadButton.RightStick)|Bit(keys,16,PadButton.Select)|Bit(keys,32,PadButton.Start)|Bit(special,1,PadButton.Home)|Bit(special,2,PadButton.Touchpad),Common|PadButton.Home|PadButton.Touchpad);
    }
}

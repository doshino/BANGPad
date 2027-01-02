using System;
namespace StickLab;

public enum BatteryPower { Unknown, Discharging, ExternalPower, Charging, Full }
public readonly record struct BatterySample(bool Available, int Percent, BatteryPower Power)
{
    public string Display => !Available ? "Battery: N/A" : $"Battery: ~{Percent}% ({Power switch { BatteryPower.ExternalPower => "External power", BatteryPower.Discharging => "Discharging", BatteryPower.Charging => "Charging", BatteryPower.Full => "Full", _ => "Unknown" }})";
}
public static class BatteryInput
{
    public static BatterySample Read(IControllerAdapter adapter, byte[] report, int count)
    {
        if(count <= 0 || count > report.Length) return default;
        int offset = adapter switch
        {
            DualShock4Adapter when report[0]==1 && count>=64 => 30,
            DualShock4BluetoothAdapter when report[0]==0x11 && count>=78 => 32,
            DualSenseAdapter when adapter.Connection=="USB" && report[0]==1 && count>=64 => 53,
            DualSenseAdapter when adapter.Connection=="Bluetooth" && report[0]==0x31 && count>=78 => 54,
            _ => -1
        };
        if(offset<0 || offset>=count) return default;
        int value=report[offset], level=value&15;
        if(adapter is DualSenseAdapter)
        {
            int state=value>>4;
            if(state==2) return new(true,100,BatteryPower.Full);
            if(level>10 || state>1) return default;
            return new(true,Math.Min(100,level*10+5),state==1?BatteryPower.Charging:BatteryPower.Discharging);
        }
        bool cable=(value&16)!=0;
        if(cable && level==11) return new(true,100,BatteryPower.Full);
        if(level>10) return default;
        return new(true,Math.Min(100,level*10+5),cable?BatteryPower.ExternalPower:BatteryPower.Discharging);
    }
}

using System;
using System.Collections.Generic;
using HIDMaestro;
namespace StickLab;
public static class VirtualRumble
{
    static bool ByteField(IReadOnlyDictionary<string,object> fields,string key,out byte value){
        value=0;if(!fields.TryGetValue(key,out var v))return false;
        try{int n=Convert.ToInt32(v);if(v==null||n<0||n>255)return false;value=(byte)n;return true;}catch{return false;}
    }
    public static bool Decode(string profile,byte report,IReadOnlyDictionary<string,object> fields,bool crcChecked,bool crcValid,out byte left,out byte right){
        left=right=0;if(crcChecked&&!crcValid)return false;
        bool ds4=profile.StartsWith("dualshock-4-",StringComparison.Ordinal),ds5=profile.StartsWith("dualsense",StringComparison.Ordinal);
        if(!(ds4&&(report==5||report==17)||ds5&&(report==2||report==49)))return false;
        if(!ByteField(fields,"validFlag0",out var flags)||(flags&1)==0)return false;
        return ByteField(fields,"leftMotor",out left)&&ByteField(fields,"rightMotor",out right);
    }
    public static bool XInput(ReadOnlySpan<byte> data,out byte left,out byte right){
        left=right=0;if(data.Length!=5||(data[4]&2)==0)return false;left=data[2];right=data[3];return true;
    }
}

using System;
using System.IO;
using System.Collections.Generic;
using System.Buffers.Binary;

namespace StickLab;

public static class ControllerSelfTests
{
    public static int Run()
    {
        var lines = new List<string>();
        int failed = 0;
        void Test(string name, Action test)
        {
            try { test(); lines.Add("PASS: " + name); }
            catch (Exception ex) { failed++; lines.Add("FAIL: " + name + " - " + ex.Message); }
        }
        static void Check(bool ok) { if (!ok) throw new InvalidOperationException("Unexpected result"); }
        static void Near(double actual, double expected) => Check(Math.Abs(actual - expected) < 0.000001);
        void Sony(IControllerAdapter a, byte id, int length, int offset)
        {
            Test(a.Model + " " + a.Connection + " report " + id.ToString("X2"), () => {
                var r = new byte[length]; r[0] = id;
                r[offset]=0; r[offset+1]=255; r[offset+2]=128; r[offset+3]=128;
                Check(a.IsValidReport(r, length));
                Check(!a.IsValidReport(r, 0));
                var v=a.DecodeReport(r); Near(v.X,-1); Near(v.Y,1); Near(v.RX,0); Near(v.RY,0);
                var p=new byte[a.PayloadLength]; a.WritePayload(r,p,new ControllerState(1,-1,0,0));
                Check(p[0]==255 && p[1]==0 && p[2]==128 && p[3]==128);
            });
        }
        foreach(bool v2 in new[]{false,true}) {
            Sony(new DualShock4Adapter(v2),1,64,1);
            Sony(new DualShock4BluetoothAdapter(v2),1,10,1);
            Sony(new DualShock4BluetoothAdapter(v2),0x11,78,3);
        }
        foreach(bool edge in new[]{false,true}) {
            Sony(new DualSenseAdapter(edge,false),1,64,1);
            Sony(new DualSenseAdapter(edge,true),1,10,1);
            Sony(new DualSenseAdapter(edge,true),0x31,78,2);
        }
        var xbox=new XInputAdapter();
        Test("XInput signed axes",()=>{
            var r=new byte[12];
            BinaryPrimitives.WriteInt16LittleEndian(r.AsSpan(4),short.MinValue);
            BinaryPrimitives.WriteInt16LittleEndian(r.AsSpan(6),short.MaxValue);
            Check(xbox.IsValidReport(r,12) && !xbox.IsValidReport(r,11));
            var v=xbox.DecodeReport(r); Near(v.X,-1); Near(v.Y,-1); Near(v.RX,0); Near(v.RY,0);
        });
        Test("Xbox payload axes and independent triggers",()=>{
            var r=new byte[12]; r[2]=255; r[3]=64; var p=new byte[18];
            xbox.WritePayload(r,p,new ControllerState(-1,1,0,0));
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p)==0);
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(2))==65535);
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(4))==32768);
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(10))==65535);
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(12))==64*257);
        });
        Test("Xbox buttons and diagonal",()=>{
            var r=new byte[12]; var p=new byte[18];
            BinaryPrimitives.WriteUInt16LittleEndian(r,0x1009);
            xbox.WritePayload(r,p,new ControllerState(0,0,0,0));
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(14))==(1 | (2<<10)));
        });
        var ds3 = new DualShock3Adapter();
        Test("DS3 SDF axes and report validation",()=>{
            var r=new byte[39]; r[0]=1; r[1]=0; r[2]=255; r[3]=128; r[4]=128;
            Check(ds3.IsValidReport(r,39) && !ds3.IsValidReport(r,38));
            var v=ds3.DecodeReport(r); Near(v.X,-1); Near(v.Y,1); Near(v.RX,0); Near(v.RY,0);
            r[0]=2; Check(!ds3.IsValidReport(r,39));
        });
        Test("DS3 SDF buttons, hat and triggers",()=>{
            var r=new byte[39]; var p=new byte[18]; r[0]=1; r[5]=0x41; r[6]=0x40; r[8]=76; r[9]=255;
            ds3.WritePayload(r,p,new ControllerState(-1,1,0,0));
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p)==0);
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(2))==65535);
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(10))==76*257);
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(12))==65535);
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(14))==(1|16|(2<<10)));
            r[5]=8; r[6]=0; r[8]=r[9]=0;
            ds3.WritePayload(r,p,new ControllerState(0,0,0,0));
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(14))==0);
        });
        lines.Add($"Result: {lines.Count-failed}/{lines.Count} passed");
        lines.Add("Synthetic reports only; no physical HID, HidHide or virtual driver validation.");
        File.WriteAllLines("self-test.log",lines);
        return failed==0?0:1;
    }
}
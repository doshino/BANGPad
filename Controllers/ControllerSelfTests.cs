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
        Test("DS3 USB and BthPS3 interface selection",()=>{
            var usb = @"\\?\HID#VID_054C&PID_0268#8&39259cbf&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";
            var bt = @"\\?\HID#{53f88889-1aaf-4353-a047-556b69ec6da6}&Dev&VID_054C&PID_0268#a&2066360d&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";
            var wireless = new DualShock3Adapter(true);
            Check(ds3.Matches(usb) && !ds3.Matches(bt));
            Check(wireless.Matches(bt) && !wireless.Matches(usb));
            Check(ControllerRegistry.Resolve(bt).Connection == "Bluetooth / SDF");
            Check(ControllerRegistry.Resolve(usb).Connection == "USB / SDF");
        });
        Test("DS3 captured Bluetooth reports",()=>{
            var wireless = new DualShock3Adapter(true);
            string[] captures = {
                "018080848108000000000000000000000000000000000000000000000000000000000000000000",
                "01006D848108000000000000000000000000000000000000000000000000000000000000000000",
                "01FFA8848108000000000000000000000000000000000000000000000000000000000000000000",
                "019500838108000000000000000000000000000000000000000000000000000000000000000000",
                "0189FF848108000000000000000000000000000000000000000000000000000000000000000000",
                "018380007808000000000000000000000000000000000000000000000000000000000000000000",
                "01837FFF8608000000000000000000000000000000000000000000000000000000000000000000",
                "018380780008000000000000000000000000000000000000000000000000000000000000000000",
                "01837F8FFF08000000000000000000000000000000000000000000000000000000000000000000",
                "01837F808008100057000000000000000000000000000000000000000000000000000000000000",
                "0183808381081000FF000000000000000000000000000000000000000000000000000000000000",
                "018380808008200000670000000000000000000000000000000000000000000000000000000000",
                "018380808008200000FF0000000000000000000000000000000000000000000000000000000000",
                "01837F8080480000000000000000000000006B0000000000000000000000000000000000000000",
                "01837F80802800000000000000000000009A000000000000000000000000000000000000000000",
                "01837F80808800000000000000000000000000B600000000000000000000000000000000000000",
                "01837F80801800000000000000000000C200000000000000000000000000000000000000000000",
                "0183808080084000000000000000FF000000000000000000000000000000000000000000000000",
                "01837F808008800000000000000000FF0000000000000000000000000000000000000000000000",
                "017E84808008020000000000000000000000000000000000000000000000000000000000000000",
                "018080838308040000000000000000000000000000000000000000000000000000000000000000",
                "01847E808008010000000000000000000000000000000000000000000000000000000000000000",
                "01847E837F08080000000000000000000000000000000000000000000000000000000000000000",
                "01847E847F08000100000000000000000000000000000000000000000000000000000000000000",
                "01847E837F00000000007400000000000000000000000000000000000000000000000000000000",
                "01857E837F02000000000089000000000000000000000000000000000000000000000000000000",
                "01847E837F04000000000000640000000000000000000000000000000000000000000000000000",
                "01847E837F06000000000000006F00000000000000000000000000000000000000000000000000",
                "01847F847F0100000000518E000000000000000000000000000000000000000000000000000000",
            };
            foreach(var hex in captures) {
                var report = Convert.FromHexString(hex);
                Check(wireless.IsValidReport(report, report.Length));
                var state = wireless.DecodeReport(report);
                var a = new byte[18]; var b = new byte[18];
                wireless.WritePayload(report,a,state); ds3.WritePayload(report,b,state);
                Check(a.AsSpan().SequenceEqual(b));
            }
            var half = Convert.FromHexString(captures[11]);
            var payload = new byte[18];
            wireless.WritePayload(half,payload,wireless.DecodeReport(half));
            Check(BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(12)) == 103*257);
        });
        Test("Experimental Xbox USB identification and shared payload",()=>{
            var models = new (string Pid, string Name)[] {
                ("02d1", "Xbox One"),
                ("02dd", "Xbox One (2015)"),
                ("02ea", "Xbox One S"),
                ("02e3", "Xbox Elite"),
                ("0b00", "Xbox Elite Series 2"),
                ("0b12", "Xbox Series X/S"),
            };
            foreach (var model in models) {
                var path = $@"\\?\hid#vid_045e&pid_{model.Pid}&ig_00#test";
                var adapter = ControllerRegistry.Find(path);
                Check(adapter is XInputAdapter && adapter.Model.StartsWith(model.Name, StringComparison.Ordinal));
                var report = new byte[12]; report[2]=87; report[3]=103;
                BinaryPrimitives.WriteUInt16LittleEndian(report,0x1009);
                BinaryPrimitives.WriteInt16LittleEndian(report.AsSpan(4),short.MinValue);
                Check(adapter!.IsValidReport(report,12) && !adapter.IsValidReport(report,11));
                var state=adapter.DecodeReport(report); Near(state.X,-1);
                var actual=new byte[18]; var expected=new byte[18];
                adapter.WritePayload(report,actual,state); xbox.WritePayload(report,expected,state);
                Check(actual.AsSpan().SequenceEqual(expected));
                Check(!adapter.Matches(path.Replace("&ig_00", "")));
                Check(!adapter.Matches(path.Replace("045e", "054c")));
            }
        });
        Test("Universal DS3 cross-model face and triggers",()=>{
            var adapter = new DualShock3Adapter(); var r = new byte[39]; r[0]=1;r[5]=0x48;r[6]=0x10;r[8]=87;
            var axes=new ControllerState(1,-1,0,0); var native=new byte[18];adapter.WritePayload(r,native,axes);
            var state=UniversalOutputEncoder.Decode(adapter,r,native,axes);
            var sony=new byte[63];UniversalOutputEncoder.Encode(state,"dualshock-4-v2",sony);
            Check(sony[0]==255 && sony[1]==0 && sony[4]==0x28 && sony[7]==87);
            UniversalOutputEncoder.Encode(state,"dualsense",sony);Check(sony[7]==0x28 && sony[4]==87);
            var xboxPayload=new byte[18];UniversalOutputEncoder.Encode(state,"xbox-360-wired",xboxPayload);Check(native.AsSpan().SequenceEqual(xboxPayload));
        });
        Test("Advanced PlayStation output layouts",()=>{
            var state=new UniversalControllerState(new ControllerState(1,-1,0,0),0x21,0x15,1,87,0);
            var ds3=new byte[UniversalOutputEncoder.Length("dualshock-3")];
            UniversalOutputEncoder.Encode(state,"dualshock-3",ds3);
            Check(ds3.Length==48 && ds3[1]==0x31 && ds3[2]==0x45 && ds3[3]==1);
            Check(ds3[5]==255 && ds3[6]==0 && ds3[7]==128 && ds3[8]==128);
            Check(ds3[13]==255 && ds3[14]==255 && ds3[15]==0 && ds3[17]==87 && ds3[23]==255);
            Check(BinaryPrimitives.ReadUInt16BigEndian(ds3.AsSpan(40))==512);
            var edge=new byte[UniversalOutputEncoder.Length("dualsense-edge")];
            UniversalOutputEncoder.Encode(state,"dualsense-edge",edge);
            Check(edge.Length==63 && edge[0]==255 && edge[1]==0 && edge[4]==87 && edge[7]==0x21 && edge[8]==0x15 && edge[9]==1);
            Check(edge[32]==128 && edge[36]==128 && edge[48]==128);
            Check(VirtualOutputRegistry.Resolve(VirtualOutputRegistry.DS3,"dualsense")=="dualshock-3");
            Check(VirtualOutputRegistry.Resolve(VirtualOutputRegistry.Edge,"dualsense")=="dualsense-edge");
            foreach(var choice in VirtualOutputRegistry.AdvancedOptions) Check(Array.IndexOf(VirtualOutputRegistry.MainOptions,choice)<0);
        });
        Test("Additional output layouts",()=>{
            var state=new UniversalControllerState(new ControllerState(1,-1,0,0),0x21,0x15,1,255,0);
            foreach(var profile in new[]{"xbox-one-original","xbox-one-s","xbox-series-xs","xbox-elite-v2"}) {
                var p=new byte[UniversalOutputEncoder.Length(profile)]; UniversalOutputEncoder.Encode(state,profile,p);
                Check(p.Length==17 && p[0]==255 && p[1]==255 && p[2]==0 && p[3]==0);
                Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(8))==1023 && p[12]==0x51 && p[14]==2 && p[15]==1);
            }
            var sw=new byte[48]; UniversalOutputEncoder.Encode(state,"switch-pro-usb",sw);
            Check(UniversalOutputEncoder.Length("switch-pro-usb")==48);
            Check(sw[2]==4 && sw[3]==17 && sw[4]==198);
            Check(sw[5]==0 && sw[6]==14 && sw[7]==224);
            Check(sw[8]==0 && sw[9]==8 && sw[10]==128);
            UniversalOutputEncoder.Encode(new UniversalControllerState(new ControllerState(0,0,0,0),8,0,0,0,0),"switch-pro-usb",sw);
            Check(sw[2]==0 && sw[3]==0 && sw[4]==0 && sw[5]==0 && sw[6]==8 && sw[7]==128);
            var stadia=new byte[9]; UniversalOutputEncoder.Encode(state,"stadia-controller-usb",stadia);
            Check(stadia[0]==1 && stadia[1]==0x51 && stadia[2]==1 && stadia[3]==255 && stadia[4]==1 && stadia[7]==255);
            var f310=new byte[7]; UniversalOutputEncoder.Encode(state,"logitech-f310",f310);
            Check(f310[0]==255 && f310[1]==0 && f310[4]==0x21 && f310[5]==0x15);
            foreach(var choice in VirtualOutputRegistry.AdvancedOptions) {
                Check(Array.IndexOf(VirtualOutputRegistry.MainOptions,choice)<0);
                Check(VirtualOutputRegistry.IsAvailable(choice,"dualshock-4-v2"));
            }
        });
        Test("Final output registry integration", () => {
            var choices = new HashSet<string>(StringComparer.Ordinal);
            var profiles = new HashSet<string>(StringComparer.Ordinal);
            var neutral = new UniversalControllerState(new ControllerState(0,0,0,0),8,0,0,0,0);
            foreach (var choice in VirtualOutputRegistry.MainOptions) Check(choices.Add(choice));
            foreach (var choice in VirtualOutputRegistry.AdvancedOptions) Check(choices.Add(choice));
            Check(choices.Count == 14);
            foreach (var choice in choices) {
                if (choice == VirtualOutputRegistry.Other || choice == VirtualOutputRegistry.Auto) continue;
                Check(VirtualOutputRegistry.IsAvailable(choice,"dualshock-4-v2"));
                var target = VirtualOutputRegistry.Resolve(choice,"dualshock-4-v2");
                Check(profiles.Add(target));
                var buffer = new byte[UniversalOutputEncoder.Length(target)];
                UniversalOutputEncoder.Encode(neutral,target,buffer);
                var expected = (byte[])buffer.Clone();
                Array.Fill(buffer,(byte)255);
                UniversalOutputEncoder.Encode(neutral,target,buffer);
                Check(buffer.AsSpan().SequenceEqual(expected));
                Check(VirtualOutputRegistry.Resolve(choice,"xbox-360-wired") == target);
            }
            Check(profiles.Count == 12);
            Check(VirtualOutputRegistry.Normalize(null,"dualsense") == VirtualOutputRegistry.Auto);
            Check(VirtualOutputRegistry.Normalize("invalid","dualsense") == VirtualOutputRegistry.Auto);
            Check(VirtualOutputRegistry.Normalize(VirtualOutputRegistry.Other,"dualsense") == VirtualOutputRegistry.Auto);
            foreach (var native in profiles) Check(VirtualOutputRegistry.Resolve(VirtualOutputRegistry.Auto,native) == native);
        });
        Test("Axis sensitivity neutral and independent", () => {
            var t = new Tuning(); var v = t.Apply(.4, -.3); Near(v.x,.4); Near(v.y,-.3);
            v = (t with { SensitivityX = 2, SensitivityY = .5 }).Apply(.4,-.3); Near(v.x,.8); Near(v.y,-.15);
        });
        Test("Axis sensitivity saturation and zero", () => {
            var v = new Tuning(SensitivityX:2, SensitivityY:0).Apply(-.8,.8); Near(v.x,-1); Near(v.y,0);
        });
        Test("Axis sensitivity preserves deadzone and custom shape", () => {
            var t = new Tuning(Center:.2, SensitivityX:2); var v=t.Apply(.1,0); Near(v.x,0); Near(v.y,0);
            t = new Tuning(OuterShape:"Custom"); var b=t.Apply(.3,.2);
            v=(t with { SensitivityX = .5, SensitivityY = 2 }).Apply(.3,.2);
            Near(v.x,b.x*.5); Near(v.y,Math.Clamp(b.y*2,-1,1));
        });
        Test("Axis sensitivity legacy JSON and round trip", () => {
            var t=System.Text.Json.JsonSerializer.Deserialize<Tuning>("{}")!;
            Near(t.SensitivityX,1); Near(t.SensitivityY,1);
            t=t with { SensitivityX=0, SensitivityY=1.5 };
            var copy=System.Text.Json.JsonSerializer.Deserialize<Tuning>(System.Text.Json.JsonSerializer.Serialize(t))!;
            Near(copy.SensitivityX,0); Near(copy.SensitivityY,1.5);
        });
        Test("Axis inversion independent and neutral", () => {
            var t = new Tuning(); var v = t.Apply(.4,-.3); Near(v.x,.4); Near(v.y,-.3);
            v = (t with { InvertX = true }).Apply(.4,-.3); Near(v.x,-.4); Near(v.y,-.3);
            v = (t with { InvertY = true }).Apply(.4,-.3); Near(v.x,.4); Near(v.y,.3);
            v = (t with { InvertX = true, InvertY = true }).Apply(.4,-.3); Near(v.x,-.4); Near(v.y,.3);
        });
        Test("Axis inversion sensitivity and deadzone", () => {
            var t = new Tuning(Center:.2, SensitivityX:2, SensitivityY:.5);
            var b = t.Apply(.6,-.4);
            var v = (t with { InvertX = true, InvertY = true }).Apply(.6,-.4);
            Near(v.x,-b.x); Near(v.y,-b.y);
            v = (t with { InvertX = true }).Apply(.1,0); Near(v.x,0); Near(v.y,0);
        });
        Test("Axis inversion legacy JSON and round trip", () => {
            var t = System.Text.Json.JsonSerializer.Deserialize<Tuning>("{}")!;
            Check(!t.InvertX && !t.InvertY);
            t = t with { InvertX = true };
            var copy = System.Text.Json.JsonSerializer.Deserialize<Tuning>(System.Text.Json.JsonSerializer.Serialize(t))!;
            Check(copy.InvertX && !copy.InvertY);
        });
        Test("Stick rotation neutral and cardinal directions", () => {
            var t = new Tuning(); var v = t.Apply(.4,-.3); Near(v.x,.4); Near(v.y,-.3);
            v = (t with { Rotation = 90 }).Apply(0,-.5); Near(v.x,.5); Near(v.y,0);
            v = (t with { Rotation = -90 }).Apply(0,-.5); Near(v.x,-.5); Near(v.y,0);
            v = (t with { Rotation = 180 }).Apply(.4,-.3); Near(v.x,-.4); Near(v.y,.3);
        });
        Test("Stick rotation composition and saturation", () => {
            var t = new Tuning(SensitivityX:2, InvertX:true, Rotation:90);
            var v = t.Apply(.3,.2); Near(v.x,-.2); Near(v.y,-.6);
            v = new Tuning(Rotation:45).Apply(1,1); Near(v.x,0); Near(v.y,1);
            v = new Tuning(Center:.2, Rotation:45).Apply(.1,0); Near(v.x,0); Near(v.y,0);
        });
        Test("Stick rotation legacy JSON and round trip", () => {
            var t = System.Text.Json.JsonSerializer.Deserialize<Tuning>("{}")!; Near(t.Rotation,0);
            t = t with { Rotation = -37 };
            var copy = System.Text.Json.JsonSerializer.Deserialize<Tuning>(System.Text.Json.JsonSerializer.Serialize(t))!;
            Near(copy.Rotation,-37); var v = copy.Apply(.5,0);
            Near(v.x,.5*Math.Cos(-37*Math.PI/180)); Near(v.y,.5*Math.Sin(-37*Math.PI/180));
        });
        Test("Stick synchronization copy both directions", () => {
            var left = new Tuning(Center:.2, SensitivityX:.5, InvertY:true, Rotation:45);
            var right = new Tuning(Outer:.3, SensitivityY:2);
            var pair = new StickPair(left,right);
            Check(StickSynchronization.Copy(pair,0) == new StickPair(left,left));
            Check(StickSynchronization.Copy(pair,1) == new StickPair(right,right));
            Check(pair.Left == left && pair.Right == right);
        });
        Test("Stick synchronization linked and independent edits", () => {
            var left = new Tuning(Center:.2); var right = new Tuning(Rotation:90);
            var pair = new StickPair(left,right); var next = new Tuning(InvertX:true, SensitivityY:.5);
            Check(StickSynchronization.Edit(pair,0,next,false) == new StickPair(next,right));
            Check(StickSynchronization.Edit(pair,1,next,false) == new StickPair(left,next));
            Check(StickSynchronization.Edit(pair,0,next,true) == new StickPair(next,next));
            Check(StickSynchronization.Edit(pair,1,next,true) == new StickPair(next,next));
        });
        Test("Smoothing bypass and reset", () => {
            var f = new StickSmoothing();
            Near(f.Apply((.5,0),0,4).x,.5);
            Near(f.Apply((1,0),80,4).x,1);
            f.Reset(); Near(f.Apply((-.5,0),80,4).x,-.5);
        });
        Test("Smoothing time consistency and independent state", () => {
            var a = new StickSmoothing(); var b = new StickSmoothing();
            a.Apply((0,0),50,4); b.Apply((0,0),50,4);
            var v = a.Apply((1,0),50,8);
            b.Apply((1,0),50,4); var w = b.Apply((1,0),50,4);
            Near(v.x,w.x); Check(v.x > 0 && v.x < 1); Near(v.y,0);
            Near(a.Apply((0,0),50,300).x,0);
        });
        Test("Smoothing legacy JSON and round trip", () => {
            var t = System.Text.Json.JsonSerializer.Deserialize<Tuning>("{}")!;
            Near(t.Smoothing,0);
            t = t with { Smoothing = 75 };
            var copy = System.Text.Json.JsonSerializer.Deserialize<Tuning>(System.Text.Json.JsonSerializer.Serialize(t))!;
            Near(copy.Smoothing,75);
        });
        Test("Advanced tuning full pipeline and smoothing", () => {
            var t = new Tuning(Center:.2, Curve:2, SensitivityX:2, InvertX:true, Rotation:90, Smoothing:50);
            var f = new StickSmoothing();
            var neutral = t.Apply(.1,0); Near(neutral.x,0); Near(neutral.y,0);
            f.Apply(neutral,t.Smoothing,4);
            var target = t.Apply(.5,0); Near(target.x,0); Near(target.y,-.5);
            var v = f.Apply(target,t.Smoothing,4);
            Near(v.x,0); Near(v.y,-.5*(1-Math.Exp(-.2)));
        });
        Test("Advanced tuning linked profile round trip", () => {
            var t = new Tuning(Center:.15, SensitivityX:1.5, SensitivityY:.75, InvertY:true, Rotation:-45, Smoothing:80);
            var pair = StickSynchronization.Copy(new StickPair(t,new Tuning()),0);
            var copy = System.Text.Json.JsonSerializer.Deserialize<StickPair>(System.Text.Json.JsonSerializer.Serialize(pair))!;
            Check(copy.Left == t && copy.Right == t);
            var independent = StickSynchronization.Edit(copy,1,new Tuning(),false);
            Check(independent.Left == t && independent.Right == new Tuning());
        });
        Test("Advanced tuning neutral legacy and filter isolation", () => {
            var t = System.Text.Json.JsonSerializer.Deserialize<Tuning>("{}")!;
            var a = new StickSmoothing(); var b = new StickSmoothing();
            var v = t.Apply(.4,-.3); Near(v.x,.4); Near(v.y,-.3);
            a.Apply((0,0),80,4); b.Apply((1,0),80,4);
            Check(a.Apply((1,0),80,4).x < 1); Near(b.Apply((1,0),80,4).x,1);
            a.Reset(); Near(a.Apply((-.5,0),80,4).x,-.5);
            Near(b.Apply((.2,0),0,4).x,.2);
        });
        lines.Add($"Result: {lines.Count-failed}/{lines.Count} passed");
        lines.Add("Synthetic reports only; no physical HID, HidHide or virtual driver validation.");
        File.WriteAllLines("self-test.log",lines);
        return failed==0?0:1;
    }
}
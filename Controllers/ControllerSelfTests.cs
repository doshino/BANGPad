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
        Test("Profile mapping JSON roundtrip",()=>{var m=ButtonRemapping.Identity.Swap(PadButton.LeftTrigger,PadButton.RightTrigger).With(PadButton.FaceSouth,PadButton.None).WithThreshold(73);var p=new GameProfile(Guid.NewGuid(),"Test",new Tuning(),new Tuning(),Mapping:m);var copy=System.Text.Json.JsonSerializer.Deserialize<GameProfile>(System.Text.Json.JsonSerializer.Serialize(p));Check(copy!=null&&copy.Pair==p.Pair);});
        Test("Legacy profile mapping defaults",()=>{var p=new GameProfile(Guid.NewGuid(),"Legacy",new Tuning(),new Tuning());var copy=System.Text.Json.JsonSerializer.Deserialize<GameProfile>(System.Text.Json.JsonSerializer.Serialize(p));Check(copy!=null&&copy.Pair.Mapping==null);});
        Test("Mapping history snapshots",()=>{var b=new Bridge();var original=b.Tunings;b.Remapping=b.Remapping.With(PadButton.FaceSouth,PadButton.FaceWest);var edited=b.Tunings;Check(original!=edited);b.SetTunings(original);Check(b.Remapping.IsIdentity);b.SetTunings(edited);Check(b.Remapping.Destination(PadButton.FaceSouth)==PadButton.FaceWest);});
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
        Test("Remapping identity and one-way",()=>{
            var m=ButtonRemapping.Identity.With(PadButton.FaceSouth,PadButton.FaceWest);
            if(m.Apply(PadButton.FaceSouth)!=PadButton.FaceWest || m.Apply(PadButton.FaceWest)!=PadButton.FaceWest || m.Apply(PadButton.None)!=PadButton.None)throw new Exception("Mapping mismatch");
        });
        Test("Remapping simultaneous and non-recursive",()=>{
            var m=ButtonRemapping.Identity.With(PadButton.FaceSouth,PadButton.FaceWest).With(PadButton.FaceWest,PadButton.FaceNorth);
            if(m.Apply(PadButton.FaceSouth|PadButton.LeftTrigger)!=(PadButton.FaceWest|PadButton.LeftTrigger)||m.Apply(PadButton.FaceSouth|PadButton.FaceWest)!=(PadButton.FaceWest|PadButton.FaceNorth))throw new Exception("Mapping mismatch");
        });
        Test("Remapping native DS4 preserves trigger and special",()=>{
            var m=ButtonRemapping.Identity.With(PadButton.FaceSouth,PadButton.FaceWest);var p=new byte[63];p[5]=0xcc;p[6]=3;p[7]=123;
            m.WriteNative("dualshock-4-v2",p,new ButtonSample(true,PadButton.FaceSouth|PadButton.LeftStick|PadButton.RightStick,ButtonRemapping.Eligible),new TriggerSample(true,123,100));
            if(p[4]!=24||p[5]!=0xcc||p[6]!=3||p[7]!=123)throw new Exception("Native mapping mismatch");
        });
        Test("Disable preserves other buttons",()=>{var m=ButtonRemapping.Identity.With(PadButton.FaceSouth,PadButton.None);if(m.Apply(PadButton.FaceSouth|PadButton.FaceWest)!=PadButton.FaceWest)throw new Exception("Disable mismatch");});
        Test("Swap is simultaneous",()=>{var m=ButtonRemapping.Identity.Swap(PadButton.FaceSouth,PadButton.FaceWest);if(m.Apply(PadButton.FaceSouth)!=PadButton.FaceWest||m.Apply(PadButton.FaceWest)!=PadButton.FaceSouth||m.Apply(PadButton.FaceSouth|PadButton.FaceWest)!=(PadButton.FaceSouth|PadButton.FaceWest))throw new Exception("Swap mismatch");});
        Test("Disable native DS4",()=>{var m=ButtonRemapping.Identity.With(PadButton.FaceSouth,PadButton.None);var p=new byte[63];p[5]=0xcc;m.WriteNative("dualshock-4-v2",p,new ButtonSample(true,PadButton.FaceSouth|PadButton.LeftStick|PadButton.RightStick,ButtonRemapping.Eligible),new TriggerSample(true,100,100));if(p[4]!=8||p[5]!=0xcc)throw new Exception("Native disable mismatch");});
        Test("Trigger threshold",()=>{var m=ButtonRemapping.Identity.With(PadButton.LeftTrigger,PadButton.FaceSouth);var b=new ButtonSample(true,PadButton.LeftTrigger,ButtonRemapping.Eligible);if(m.Route(b,new TriggerSample(true,127,0)).Buttons!=PadButton.None||m.Route(b,new TriggerSample(true,128,0)).Buttons!=PadButton.FaceSouth)throw new Exception("Threshold");});
        Test("Trigger swap pressure",()=>{var m=ButtonRemapping.Identity.Swap(PadButton.LeftTrigger,PadButton.RightTrigger);var r=m.Route(new ButtonSample(true,PadButton.None,ButtonRemapping.Eligible),new TriggerSample(true,30,200));if(r.Left!=200||r.Right!=30)throw new Exception("Pressure");});
        Test("Digital to trigger",()=>{var m=ButtonRemapping.Identity.With(PadButton.FaceSouth,PadButton.RightTrigger);if(m.Route(new ButtonSample(true,PadButton.FaceSouth,ButtonRemapping.Eligible),new TriggerSample(true,0,20)).Right!=255)throw new Exception("Digital pressure");});
        Test("Stick click mapping",()=>{var m=ButtonRemapping.Identity.With(PadButton.LeftStick,PadButton.FaceSouth);if(m.Apply(PadButton.LeftStick)!=PadButton.FaceSouth)throw new Exception("Stick click");});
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
        Test("Trigger deadzone neutral and endpoints", () => {
            for(int i=0;i<256;i++) Check(default(TriggerTuning).Apply((byte)i)==i);
            var t=new TriggerTuning(.2,.2); Check(t.Apply(51)==0); Check(t.Apply(204)==255); Check(t.Apply(128)==128);
        });
        Test("Trigger profile and stick copy preservation", () => {
            var t=new TriggerTuning(.1,.2); var pair=new StickPair(new Tuning(),new Tuning(),t,default);
            Check(StickSynchronization.Copy(pair,0).LeftTrigger==t);
            Check(StickSynchronization.Edit(pair,1,new Tuning(),true).LeftTrigger==t);
            var json=System.Text.Json.JsonSerializer.Serialize(pair); Check(System.Text.Json.JsonSerializer.Deserialize<StickPair>(json)==pair);
        });
        Test("Trigger sensitivity neutral, zero and saturation", () => {
            for(int i=0;i<256;i++) Check(new TriggerTuning(Sensitivity:1).Apply((byte)i)==i);
            Check(new TriggerTuning(Sensitivity:0).Apply(255)==0);
            Check(new TriggerTuning(Sensitivity:.5).Apply(255)==128);
            Check(new TriggerTuning(Sensitivity:2).Apply(128)==255);
        });
        Test("Trigger sensitivity after deadzones", () => {
            var t=new TriggerTuning(.2,.2,.5); Check(t.Apply(51)==0); Check(t.Apply(204)==128);
            Check(!new TriggerTuning(Sensitivity:2.1).Valid); Check(!new TriggerTuning(Sensitivity:double.NaN).Valid);
        });
        Test("Trigger sensitivity legacy and profile roundtrip", () => {
            var legacy=System.Text.Json.JsonSerializer.Deserialize<TriggerTuning>("{\"Inner\":0.1,\"Outer\":0.2}"); Check(legacy.EffectiveSensitivity==1);
            var pair=new StickPair(new Tuning(),new Tuning(),new TriggerTuning(Sensitivity:0),new TriggerTuning(Sensitivity:1.5));
            Check(System.Text.Json.JsonSerializer.Deserialize<StickPair>(System.Text.Json.JsonSerializer.Serialize(pair))==pair);
            Check(StickSynchronization.Copy(pair,0).RightTrigger==pair.RightTrigger);
        });
        Test("Trigger curve neutral and exponent presets", () => {
            for(int i=0;i<256;i++) Check(new TriggerTuning(Exponent:1).Apply((byte)i)==i);
            Check(new TriggerTuning(Exponent:2).Apply(128)==64);
            Check(new TriggerTuning(Exponent:.5).Apply(64)==128);
            Check(!new TriggerTuning(Exponent:double.NaN).Valid);
            Check(!new TriggerTuning(Exponent:4).Valid);
        });
        Test("Trigger custom curve monotonic and processing order", () => {
            var t=new TriggerTuning(.2,.2,.5,2); Check(t.Apply(51)==0); Check(t.Apply(204)==64);
            var c=new TriggerTuning(CustomCurve:new ResponseCurve(.1,.3,.8));
            Check(c.Apply(0)==0 && c.Apply(255)==255);
            for(int i=1;i<256;i++) Check(c.Apply((byte)i)>=c.Apply((byte)(i-1)));
        });
        Test("Trigger curve profile roundtrip and independence", () => {
            var legacy=System.Text.Json.JsonSerializer.Deserialize<TriggerTuning>("{\"Inner\":0.1}"); Check(legacy.EffectiveExponent==1 && legacy.CustomCurve==null);
            var pair=new StickPair(new Tuning(),new Tuning(),new TriggerTuning(Exponent:2),new TriggerTuning(CustomCurve:new ResponseCurve(.1,.4,.8)));
            Check(System.Text.Json.JsonSerializer.Deserialize<StickPair>(System.Text.Json.JsonSerializer.Serialize(pair))==pair);
            Check(StickSynchronization.Copy(pair,0).RightTrigger==pair.RightTrigger);
        });
        Test("Hair trigger hysteresis and neutral bypass", () => {
            var h=new HairTriggerState(); var t=new TriggerTuning(HairEnabled:true,Activation:.2,Release:.1);
            Check(h.Apply(t,40)==0); Check(h.Apply(t,51)==255); Check(h.Apply(t,40)==255); Check(h.Apply(t,25)==0);
            for(int i=0;i<256;i++) Check(h.Apply(default,(byte)i)==i);
        });
        Test("Hair trigger independent state and reset", () => {
            var l=new HairTriggerState(); var r=new HairTriggerState(); var t=new TriggerTuning(HairEnabled:true,Activation:.2,Release:.1);
            Check(l.Apply(t,60)==255); Check(r.Apply(t,40)==0); Check(l.Apply(t,40)==255); l.Reset(); Check(l.Apply(t,40)==0);
            Check(l.Apply(t with { Sensitivity=.5 },60)==0);
        });
        Test("Hair trigger profile compatibility and validation", () => {
            var legacy=System.Text.Json.JsonSerializer.Deserialize<TriggerTuning>("{}"); Check(!legacy.HairEnabled && legacy.Valid);
            var t=new TriggerTuning(HairEnabled:true,Activation:.3,Release:.1); Check(t.Valid); Check(System.Text.Json.JsonSerializer.Deserialize<TriggerTuning>(System.Text.Json.JsonSerializer.Serialize(t))==t);
            Check(!(t with { Release=.3 }).Valid); Check(!(t with { Activation=double.NaN }).Valid);
        });
        Test("Trigger synchronization copies complete settings", () => {
            var l=new TriggerTuning(.1,.2,1.5,2,new ResponseCurve(.1,.3,.8),true,.3,.1);
            var r=new TriggerTuning(Sensitivity:.5);
            var pair=new StickPair(new Tuning(),new Tuning(),l,r);
            var a=TriggerSynchronization.Copy(pair,0); var b=TriggerSynchronization.Copy(pair,1);
            Check(a.LeftTrigger==l && a.RightTrigger==l && b.LeftTrigger==r && b.RightTrigger==r);
            Check(a.Left==pair.Left && a.Right==pair.Right);
        });
        Test("Trigger synchronization linked and independent edits", () => {
            var pair=new StickPair(new Tuning(),new Tuning()); var t=new TriggerTuning(Sensitivity:1.5);
            var a=TriggerSynchronization.Edit(pair,1,t,false); Check(a.LeftTrigger==default && a.RightTrigger==t);
            var b=TriggerSynchronization.Edit(a,0,t,true); Check(b.LeftTrigger==t && b.RightTrigger==t);
            Check(b.Left==pair.Left && b.Right==pair.Right);
        });
        Test("Linked hair trigger settings preserve independent state", () => {
            var t=new TriggerTuning(HairEnabled:true,Activation:.2,Release:.1);
            var pair=TriggerSynchronization.Copy(new StickPair(new Tuning(),new Tuning(),t),0);
            var l=new HairTriggerState(); var r=new HairTriggerState();
            Check(l.Apply(pair.LeftTrigger,100)==255 && r.Apply(pair.RightTrigger,0)==0);
            Check(l.Apply(pair.LeftTrigger,38)==255 && r.Apply(pair.RightTrigger,38)==0);
        });
        Test("Native trigger edits preserve untouched Sony click bits", () => {
            var ds4=new byte[63]; ds4[5]=0xA8; ds4[8]=0;
            TriggerTuning.WriteNative("dualshock-4-v2",ds4,200,0,true,false);
            Check(ds4[5]==0xAC && ds4[7]==200 && ds4[8]==0);
            var ds5=new byte[63]; ds5[8]=0xA4; ds5[4]=0;
            TriggerTuning.WriteNative("dualsense",ds5,0,200,false,true);
            Check(ds5[8]==0xAC && ds5[4]==0 && ds5[5]==200);
        });
        Test("Converted trigger click masks preserve unrelated buttons", () => {
            Check(TriggerTuning.UpdateClick(0xAB,4,255)==0xAF);
            Check(TriggerTuning.UpdateClick(0xAF,8,0)==0xA7);
            Check(TriggerTuning.UpdateClick(0xA7,4,0)==0xA3);
        });
        Test("Combined trigger pipeline and hysteresis", () => {
            var t=new TriggerTuning(.2,.2,.5,2,HairEnabled:true,Activation:.2,Release:.05);
            var h=new HairTriggerState();
            Check(h.Apply(t,51)==0); Check(h.Apply(t,204)==255);
            Check(h.Apply(t,153)==255); Check(h.Apply(t,51)==0);
            Check(h.Apply(t with { HairEnabled=false },204)==64);
        });
        Test("Trigger native payload", () => {
            var b=new byte[63]; TriggerTuning.WriteNative("dualshock-4-v2",b,0,200); Check(b[7]==0 && b[8]==200 && b[5]==8);
            var x=new byte[18]; TriggerTuning.WriteNative("xbox-360-wired",x,255,0); Check(x[10]==255 && x[11]==255 && x[8]==0 && x[9]==0);
        });
        Test("Trigger foundation Sony USB and Bluetooth", () => {
            var r = new byte[78]; r[0]=1; r[8]=64; r[9]=255;
            var a=TriggerInput.Read(new DualShock4Adapter(true),r,64);
            Check(a.Available && a.Left==64 && a.Right==255);
            r[0]=0x11; r[10]=128; r[11]=32;
            a=TriggerInput.Read(new DualShock4BluetoothAdapter(true),r,78);
            Check(a.Left==128 && a.Right==32);
            r[0]=0x31; r[6]=200; r[7]=100;
            a=TriggerInput.Read(new DualSenseAdapter(false,true),r,78);
            Check(a.Left==200 && a.Right==100);
            r[0]=1; r[5]=22; r[6]=33;
            a=TriggerInput.Read(new DualSenseAdapter(false,false),r,64);
            Check(a.Left==22 && a.Right==33);
            a=TriggerInput.Read(new DualSenseAdapter(true,true),r,10);
            Check(a.Left==64 && a.Right==255);
        });
        Test("Trigger foundation DS3 and XInput", () => {
            var r=new byte[39]; r[0]=1; r[8]=76; r[9]=255;
            var a=TriggerInput.Read(new DualShock3Adapter(),r,39);
            Check(a.Available && a.Left==76 && a.Right==255);
            r[2]=255; r[3]=0;
            a=TriggerInput.Read(new XInputAdapter(),r,12);
            Near(a.LeftOutput,1); Near(a.RightOutput,0);
        });
        Test("Trigger foundation unavailable and neutral", () => {
            var r=new byte[12];
            Check(!TriggerInput.Read(new XInputAdapter(),r,3).Available);
            Check(!TriggerInput.Read(new XInputAdapter(),r,13).Available);
            var a=TriggerInput.Read(new XInputAdapter(),r,12);
            Check(a.Available); Near(a.LeftOutput,0); Near(a.RightOutput,0);
        });
        Test("Button monitor DS4 face and diagonal",()=>{var r=new byte[64];r[0]=1;r[5]=0x21;r[6]=0x81;r[7]=3;var b=ButtonInput.Read(new DualShock4Adapter(true),r,64);Check(b.Available && b.Pressed==(PadButton.FaceSouth|PadButton.DPadUp|PadButton.DPadRight|PadButton.LeftBumper|PadButton.RightStick|PadButton.Home|PadButton.Touchpad));});
        Test("Button monitor DS3 and neutral",()=>{var r=new byte[39];r[0]=1;r[5]=0x48;r[6]=0x40;var b=ButtonInput.Read(new DualShock3Adapter(),r,39);Check(b.Available && b.Pressed==(PadButton.FaceSouth|PadButton.LeftBumper));r[5]=8;r[6]=0;Check(ButtonInput.Read(new DualShock3Adapter(),r,39).Pressed==PadButton.None);});
        Test("Button monitor XInput and unavailable",()=>{var r=new byte[12];BinaryPrimitives.WriteUInt16LittleEndian(r,0x1009);r[2]=1;var b=ButtonInput.Read(new XInputAdapter(),r,12);Check(b.Available && b.Pressed==(PadButton.FaceSouth|PadButton.DPadUp|PadButton.DPadRight|PadButton.LeftTrigger));Check((b.Supported&PadButton.Home)==0);Check(!ButtonInput.Read(new XInputAdapter(),r,3).Available);});
        Test("Button monitor Sony Bluetooth offsets",()=>{var r=new byte[78];r[0]=0x11;r[7]=0x48;Check(ButtonInput.Read(new DualShock4BluetoothAdapter(true),r,78).Pressed==PadButton.FaceEast);Array.Clear(r);r[0]=0x31;r[9]=0x88;Check(ButtonInput.Read(new DualSenseAdapter(false,true),r,78).Pressed==PadButton.FaceNorth);});
        Test("Mapping collision uses maximum pressure",()=>{
            var m=ButtonRemapping.Identity.With(PadButton.LeftTrigger,PadButton.RightTrigger);
            var b=new ButtonSample(true,PadButton.None,ButtonRemapping.Eligible);
            var r=m.Route(b,new TriggerSample(true,190,70)); Check(r.Left==0 && r.Right==190);
            r=m.Route(b,new TriggerSample(true,0,70)); Check(r.Right==70);
            r=m.Route(b,new TriggerSample(true,0,0)); Check(r.Right==0 && r.Buttons==PadButton.None);
        });
        Test("Mapping opposite directions cancel in output",()=>{
            var m=ButtonRemapping.Identity.With(PadButton.FaceSouth,PadButton.DPadLeft);
            var b=new ButtonSample(true,PadButton.FaceSouth|PadButton.DPadRight,ButtonRemapping.Eligible);
            var r=m.Apply(new UniversalControllerState(default,8,0,3,0,0),b,new TriggerSample(true,0,0));
            Check((r.HatFace&15)==8 && r.Special==3);
        });
        Test("Mapping native and converted Sony parity",()=>{
            var m=ButtonRemapping.Identity.Swap(PadButton.LeftTrigger,PadButton.RightTrigger).With(PadButton.LeftStick,PadButton.FaceSouth);
            var b=new ButtonSample(true,PadButton.LeftStick,ButtonRemapping.Eligible); var t=new TriggerSample(true,50,200);
            var r=m.Apply(new UniversalControllerState(default,8,0,3,0,0),b,t);
            var p=new byte[63]; p[6]=3; m.WriteNative("dualshock-4-v2",p,b,t);
            Check(p[4]==r.HatFace && p[5]==r.Keys && p[6]==r.Special && p[7]==r.LT && p[8]==r.RT);
            var q=new byte[63]; q[9]=3; m.WriteNative("dualsense",q,b,t);
            Check(q[7]==r.HatFace && q[8]==r.Keys && q[9]==r.Special && q[4]==r.LT && q[5]==r.RT);
        });
        Test("Mapping native Xbox pressure and buttons",()=>{
            var m=ButtonRemapping.Identity.Swap(PadButton.LeftTrigger,PadButton.RightTrigger).With(PadButton.FaceSouth,PadButton.FaceWest);
            var b=new ButtonSample(true,PadButton.FaceSouth,ButtonRemapping.Eligible); var p=new byte[18];
            m.WriteNative("xbox-360-wired",p,b,new TriggerSample(true,40,180));
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(10))==180*257 && BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(12))==40*257);
            Check(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(14))==4);
        });
        Test("Mapping rejects duplicate sources in JSON",()=>{
            bool rejected=false;
            try { System.Text.Json.JsonSerializer.Deserialize<ButtonRemapping>("{\"Threshold\":50,\"Mappings\":[{\"Source\":1,\"Target\":2},{\"Source\":1,\"Target\":4}]}"); }
            catch(System.Text.Json.JsonException){rejected=true;} Check(rejected);
        });
        Test("Mapping independent session snapshots",()=>{
            var a=new Bridge(); var b=new Bridge(); a.Remapping=a.Remapping.With(PadButton.FaceSouth,PadButton.None).WithThreshold(80);
            Check(b.Remapping.IsIdentity && b.Remapping.Threshold==50);
            var saved=a.Tunings; a.Remapping=ButtonRemapping.Identity; a.SetTunings(saved);
            Check(a.Remapping.Destination(PadButton.FaceSouth)==PadButton.None && a.Remapping.Threshold==80 && b.Remapping.IsIdentity);
        });
        Test("Bind overlay preserves physical buttons and pressure",()=>{var s=new UniversalControllerState(default,40,4,1,123,0);var r=BindDigitalOutput.Apply(s,PadButton.LeftBumper);Check(r.HatFace==40 && r.Keys==5 && r.LT==123 && r.Special==1);});
        Test("Bind overlay cancels opposite directions",()=>{var s=new UniversalControllerState(default,2,0,0,0,0);Check(BindDigitalOutput.Apply(s,PadButton.DPadLeft).HatFace==8);});
        Test("Bind overlay native Sony preserves pressure",()=>{var p=new byte[63];p[4]=40;p[5]=4;p[7]=123;BindDigitalOutput.WriteNative("dualshock-4-v2",p,PadButton.LeftBumper);Check(p[4]==40&&p[5]==5&&p[7]==123);});
        Test("Bind analog axis override",()=>{var a=new BindAnalog(LX:1);Check(a.Apply(new ControllerState(0,.2,.3,.4))==new ControllerState(1,.2,.3,.4));});
        Test("Bind analog pressure override",()=>{var s=new UniversalControllerState(default,8,8,0,0,99);var r=new BindAnalog(LT:191).ApplyTriggers(s);Check(r.LT==191&&r.RT==99&&r.Keys==12);});
        Test("Bind analog cancellation",()=>{var e=new BindEngine();e.Start(new BindSequence(100,new BindStep(0,0,0,new BindAnalog(LX:1))),0);e.Advance(0);Check(e.Analog.LX==1);e.Cancel();Check(e.Analog==default);});
        Test("Bind analog invalid axis",()=>{bool rejected=false;try{new BindSequence(100,new BindStep(0,0,0,new BindAnalog(LX:double.NaN)));}catch(ArgumentException){rejected=true;}Check(rejected);});
        Test("Bind overlay idle unchanged",()=>{var s=new UniversalControllerState(default,40,4,1,123,0);Check(BindDigitalOutput.Apply(s,0)==s);});
        Test("Bind engine starts idle",()=>{var e=new BindEngine();Check(!e.Active && e.Advance(0)==PadButton.None);});
        Test("Bind timed press and release",()=>{var e=new BindEngine();e.Start(new BindSequence(100,new BindStep(10,PadButton.FaceSouth,0),new BindStep(50,0,PadButton.FaceSouth)),1000);Check(e.Advance(1009)==0 && e.Advance(1010)==PadButton.FaceSouth && e.Advance(1049)==PadButton.FaceSouth && e.Advance(1050)==0);});
        Test("Bind simultaneous buttons",()=>{var e=new BindEngine();var b=PadButton.FaceSouth|PadButton.LeftBumper;e.Start(new BindSequence(100,new BindStep(0,b,0)),0);Check(e.Advance(0)==b);});
        Test("Bind cancellation clears overlay",()=>{var e=new BindEngine();e.Start(new BindSequence(100,new BindStep(0,PadButton.FaceSouth,0)),0);e.Advance(0);e.Cancel();Check(!e.Active && e.Advance(1)==0);});
        Test("Bind completion clears overlay",()=>{var e=new BindEngine();e.Start(new BindSequence(100,new BindStep(0,PadButton.FaceSouth,0)),0);Check(e.Advance(99)==PadButton.FaceSouth && e.Advance(100)==0 && !e.Active);});
        Test("Bind runtime independence",()=>{var a=new BindEngine();var b=new BindEngine();a.Start(new BindSequence(100,new BindStep(0,PadButton.FaceSouth,0)),0);Check(a.Advance(0)==PadButton.FaceSouth && b.Advance(0)==0);});
        Test("Bind invalid sequence rejected",()=>{bool rejected=false;try{new BindSequence(100,new BindStep(100,PadButton.FaceSouth,0));}catch(ArgumentException){rejected=true;}Check(rejected);});
        Test("Bind definition immutable",()=>{var steps=new[]{new BindStep(0,PadButton.FaceSouth,0)};var s=new BindSequence(100,steps);steps[0]=new BindStep(0,PadButton.FaceWest,0);Check(s[0].Press==PadButton.FaceSouth);});
        Test("Game bind synchronized hold",()=>{var r=new GameBindRuntime();var b=PadButton.RightStick;var j=PadButton.FaceSouth;var a=PadButton.FaceWest;r.Configure(new GameBind(b,j,a,new BindAnalog(LX:-1,LY:0),0));r.Advance(new ButtonSample(true,0,b),0);Check(r.Advance(new ButtonSample(true,b,b),1)==(j|a)&&r.Analog.LX==-1&&r.Advance(new ButtonSample(true,b,b),70000)==(j|a)&&r.Advance(new ButtonSample(true,0,b),70001)==0&&r.Analog==default);});
        Test("Game bind repeat phase",()=>{var r=new GameBindRuntime();var b=PadButton.RightStick;var j=PadButton.FaceSouth;r.Configure(new GameBind(b,j,0,default,30));r.Advance(new ButtonSample(true,0,b),0);Check(r.Advance(new ButtonSample(true,b,b),1)==j&&r.Advance(new ButtonSample(true,b,b),18)==0&&r.Advance(new ButtonSample(true,b,b),35)==j&&r.Advance(new ButtonSample(true,0,b),36)==0);});
        Test("Activation on press",()=>{var e=new BindEngine();var r=new BindActivationRuntime();var b=PadButton.RightStick;r.Configure(new BindActivation(new BindSequence(100,new BindStep(0,PadButton.FaceSouth,0)),b,BindActivationMode.OnPress),e);Check(r.Advance(new ButtonSample(true,0,b),0,e)==0 && r.Advance(new ButtonSample(true,b,b),1,e)==PadButton.FaceSouth);});
        Test("Activation while held cancels",()=>{var e=new BindEngine();var r=new BindActivationRuntime();var b=PadButton.RightStick;r.Configure(new BindActivation(new BindSequence(100,new BindStep(0,PadButton.FaceSouth,0)),b,BindActivationMode.WhileHeld),e);r.Advance(new ButtonSample(true,0,b),0,e);r.Advance(new ButtonSample(true,b,b),1,e);Check(r.Advance(new ButtonSample(true,0,b),2,e)==0&&!e.Active);});
        Test("Bind release requires neutral after arming",()=>{var e=new BindEngine();var r=new BindActivationRuntime();var b=PadButton.RightStick;var j=PadButton.FaceSouth;r.Configure(new BindActivation(new BindSequence(100,new BindStep(0,j,0)),b,BindActivationMode.OnRelease),e);Check(r.Advance(new ButtonSample(true,b,b),0,e)==0);Check(r.Advance(new ButtonSample(true,0,b),1,e)==0);Check(r.Advance(new ButtonSample(true,b,b),2,e)==0);Check(r.Advance(new ButtonSample(true,0,b),3,e)==j);});
        Test("Bind unavailable input cancels and requires neutral",()=>{var e=new BindEngine();var r=new BindActivationRuntime();var b=PadButton.RightStick;var j=PadButton.FaceSouth;r.Configure(new BindActivation(new BindSequence(100,new BindStep(0,j,0)),b,BindActivationMode.WhileHeld),e);r.Advance(new ButtonSample(true,0,b),0,e);Check(r.Advance(new ButtonSample(true,b,b),1,e)==j);Check(r.Advance(default,2,e)==0&&!e.Active);Check(r.Advance(new ButtonSample(true,b,b),3,e)==0);});
        Test("Saved bind library copies actions",()=>{var steps=new[]{new BindStep(0,PadButton.FaceSouth,0)};var b=new SavedBind(Guid.NewGuid(),"Test",true,PadButton.RightStick,BindActivationMode.OnPress,1,100,steps);var copy=SavedBind.CopyLibrary(new[]{b});steps[0]=new BindStep(0,PadButton.FaceWest,0);Check(copy[0].CreateSequence()[0].Press==PadButton.FaceSouth);});
        Test("Saved bind duplicate activation rejected",()=>{var b=new SavedBind(Guid.NewGuid(),"Test",true,PadButton.RightStick,BindActivationMode.OnPress,1,100,new[]{new BindStep(0,PadButton.FaceSouth,0)});bool rejected=false;try{SavedBind.ValidateLibrary(new[]{b,b with {Id=Guid.NewGuid()}});}catch(IOException){rejected=true;}Check(rejected);SavedBind.ValidateLibrary(new[]{b,b with {Id=Guid.NewGuid(),Enabled=false}});});
        Test("Saved bind JSON round trip",()=>{var b=new SavedBind(Guid.NewGuid(),"Test",true,PadButton.RightStick,BindActivationMode.OnPress,1,100,new[]{new BindStep(0,PadButton.FaceSouth,0,new BindAnalog(LX:.5))});var copy=System.Text.Json.JsonSerializer.Deserialize<SavedBind[]>(System.Text.Json.JsonSerializer.Serialize(new[]{b}));SavedBind.ValidateLibrary(copy);Check(copy!=null&&copy[0].Id==b.Id&&copy[0].CreateSequence()[0]==b.Steps![0]);});
        Test("Saved bind legacy empty library",()=>{Check(SavedBind.CopyLibrary(null).Length==0);});
        Test("Vibration default identity",()=>Check(VibrationTuning.Default.Apply(123,255)==((byte)123,(byte)255)));
        Test("Vibration independent gains",()=>Check(new VibrationTuning(true,50,25).Apply(200,200)==((byte)100,(byte)50)));
        Test("Vibration disabled",()=>Check(new VibrationTuning(false,100,100).Apply(255,255)==((byte)0,(byte)0)));
        Test("Vibration zero gain",()=>Check(new VibrationTuning(true,0,100).Apply(255,200)==((byte)0,(byte)200)));
        Test("Vibration clamp",()=>Check(new VibrationTuning(true,-5,150).Normalize()==new VibrationTuning(true,0,100)));
        Test("Vibration rounding",()=>Check(new VibrationTuning(true,50,50).Apply(255,1)==((byte)128,(byte)1)));
        Test("Rumble XInput motors",()=>Check(VirtualRumble.XInput(new byte[]{0,0,128,255,2},out var l,out var r)&&l==128&&r==255));
        Test("Rumble XInput LED ignored",()=>Check(!VirtualRumble.XInput(new byte[]{0,1,0,0,1},out _,out _)));
        Test("Rumble XInput short ignored",()=>Check(!VirtualRumble.XInput(new byte[]{0,0},out _,out _)));
        Test("Rumble Sony motors",()=>Check(VirtualRumble.Decode("dualshock-4-v2",5,new System.Collections.Generic.Dictionary<string,object>{{"validFlag0",1},{"leftMotor",200},{"rightMotor",30}},false,false,out var l,out var r)&&l==200&&r==30));
        Test("Rumble Sony bad CRC",()=>Check(!VirtualRumble.Decode("dualshock-4-v2",5,new System.Collections.Generic.Dictionary<string,object>{{"validFlag0",1},{"leftMotor",200},{"rightMotor",30}},true,false,out _,out _)));
        Test("Rumble exact motor bytes",()=>{var r=VibrationOutput.ReportBytes(false,1,254);Check(r[4]==254&&r[5]==1);});
        Test("Vibration USB motor layout",()=>{var r=VibrationOutput.Report(false,100,50);Check(r.Length==32&&r[0]==5&&r[1]==1&&r[4]==128&&r[5]==255);});
        Test("Vibration Bluetooth motor layout",()=>{var r=VibrationOutput.Report(true,25,100);Check(r.Length==78&&r[0]==17&&r[1]==192&&r[3]==1&&r[6]==255&&r[7]==64);});
        Test("Vibration Bluetooth CRC",()=>{var r=VibrationOutput.Report(true,100,100);Check(BinaryPrimitives.ReadUInt32LittleEndian(r.AsSpan(74))==VibrationOutput.Crc(r.AsSpan(0,74)));});
        Test("Vibration intensity clamp",()=>Check(VibrationOutput.Intensity(-1)==0&&VibrationOutput.Intensity(101)==255));
        Test("Vibration stop reports",()=>{var u=VibrationOutput.Report(false,0,0);var b=VibrationOutput.Report(true,0,0);Check(u[4]==0&&u[5]==0&&b[6]==0&&b[7]==0);});
        Test("Vibration supported devices",()=>Check(VibrationOutput.Supported(new DualShock4Adapter(true))&&VibrationOutput.Supported(new DualShock4BluetoothAdapter(true))&&!VibrationOutput.Supported(new XInputAdapter())));
        Test("Battery DS4 USB external power",()=>{var r=new byte[64];r[0]=1;r[30]=0x15;Check(BatteryInput.Read(new DualShock4Adapter(true),r,64)==new BatterySample(true,55,BatteryPower.ExternalPower));});
        Test("Battery DS4 Bluetooth discharge",()=>{var r=new byte[78];r[0]=0x11;r[32]=8;Check(BatteryInput.Read(new DualShock4BluetoothAdapter(true),r,78)==new BatterySample(true,85,BatteryPower.Discharging));});
        Test("Battery DS4 full",()=>{var r=new byte[64];r[0]=1;r[30]=0x1b;Check(BatteryInput.Read(new DualShock4Adapter(true),r,64).Power==BatteryPower.Full);});
        Test("Battery DualSense USB charging",()=>{var r=new byte[64];r[0]=1;r[53]=0x14;Check(BatteryInput.Read(new DualSenseAdapter(false,false),r,64)==new BatterySample(true,45,BatteryPower.Charging));});
        Test("Battery DualSense Bluetooth full",()=>{var r=new byte[78];r[0]=0x31;r[54]=0x20;Check(BatteryInput.Read(new DualSenseAdapter(true,true),r,78)==new BatterySample(true,100,BatteryPower.Full));});
        Test("Battery unavailable and invalid reports",()=>{var r=new byte[78];r[0]=1;Check(!BatteryInput.Read(new DualShock4BluetoothAdapter(true),r,10).Available);Check(!BatteryInput.Read(new XInputAdapter(),r,12).Available);r[30]=15;Check(!BatteryInput.Read(new DualShock4Adapter(true),r,64).Available);Check(!BatteryInput.Read(new DualShock4Adapter(true),r,79).Available);});
        Test("Legacy vibration profile defaults",()=>{var p=new GameProfile(Guid.NewGuid(),"Legacy",new Tuning(),new Tuning());var json=System.Text.Json.JsonSerializer.Serialize(p);var copy=System.Text.Json.JsonSerializer.Deserialize<GameProfile>(json);Check(copy!=null&&(copy.Pair.Motors??VibrationTuning.Default)==VibrationTuning.Default);});
        Test("Vibration profile JSON roundtrip",()=>{var p=new GameProfile(Guid.NewGuid(),"Motors",new Tuning(),new Tuning(),Motors:new VibrationTuning(false,25,75));var copy=System.Text.Json.JsonSerializer.Deserialize<GameProfile>(System.Text.Json.JsonSerializer.Serialize(p));Check(copy!=null&&copy.Pair.Motors==p.Motors);});
        Test("Vibration default canonical profile",()=>{var p=new GameProfile(Guid.NewGuid(),"Default",new Tuning(),new Tuning(),Motors:VibrationTuning.Default);Check(p.Pair.Motors==null);});
        Test("Vibration history and independent bridges",()=>{var a=new Bridge();var b=new Bridge();var initial=a.Tunings;a.MotorTuning=new VibrationTuning(true,25,75);var edited=a.Tunings;Check(b.MotorTuning==VibrationTuning.Default);a.SetTunings(initial);Check(a.MotorTuning==VibrationTuning.Default);a.SetTunings(edited);Check(a.MotorTuning==new VibrationTuning(true,25,75));});
        Test("Vibration profile rejects invalid imported gain",()=>{var folder=Path.Combine(Path.GetTempPath(),"BANGPad-test-"+Guid.NewGuid());try{var p=new GameProfile(Guid.NewGuid(),"Default",new Tuning(),new Tuning());var manager=new ProfileManager(folder,new ProfileManager.Store(p.Id,new List<GameProfile>{p}));var file=Path.Combine(folder,"invalid.json");File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(p with {Motors=new VibrationTuning(true,-1,101)}));bool rejected=false;try{manager.Import(file);}catch(IOException){rejected=true;}Check(rejected&&manager.Data.Profiles.Count==1);}finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}});
        Test("Rumble Sony ignores non-motor output",()=>Check(!VirtualRumble.Decode("dualshock-4-v2",5,new Dictionary<string,object>{{"validFlag0",0},{"leftMotor",255},{"rightMotor",255}},false,false,out _,out _)));
        lines.Add($"Result: {lines.Count-failed}/{lines.Count} passed");
        lines.Add("Synthetic reports only; no physical HID, HidHide or virtual driver validation.");
        File.WriteAllLines("self-test.log",lines);
        return failed==0?0:1;
    }
}
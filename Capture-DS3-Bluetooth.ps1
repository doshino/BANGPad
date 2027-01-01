$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
public static class DS3Capture {
 [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern SafeFileHandle CreateFile(string p,uint a,uint s,IntPtr sec,uint d,uint f,IntPtr t);
 [DllImport("hid.dll")] [return:MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr p);
 [DllImport("hid.dll")] [return:MarshalAs(UnmanagedType.U1)] static extern bool HidD_FreePreparsedData(IntPtr p);
 [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p,IntPtr c);
 public static string Read(string path) {
 using(var h=CreateFile(path,0x80000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)) {
 if(h.IsInvalid) throw new IOException("Open failed: "+Marshal.GetLastWin32Error());
 IntPtr p; if(!HidD_GetPreparsedData(h,out p)) throw new IOException("HID descriptor unavailable");
 int n; IntPtr c=Marshal.AllocHGlobal(64); try { if(HidP_GetCaps(p,c)!=0x00110000) throw new IOException("HID caps failed"); n=(ushort)Marshal.ReadInt16(c,4); } finally { Marshal.FreeHGlobal(c); HidD_FreePreparsedData(p); }
 if(n<1 || n>4096) throw new IOException("Invalid report length");
 using(var s=new FileStream(h,FileAccess.Read,1,true)) { var b=new byte[n]; using(var ct=new System.Threading.CancellationTokenSource(3000)) { int k=s.ReadAsync(b,0,n,ct.Token).GetAwaiter().GetResult(); return "Length="+n+" Count="+k+" "+BitConverter.ToString(b,0,k); } }
 }
 }
}
'@
$path = '\\?\HID#{53f88889-1aaf-4353-a047-556b69ec6da6}&Dev&VID_054C&PID_0268#a&2066360d&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}'
$steps = @('Neutral','LX left','LX right','LY up','LY down','RX left','RX right','RY up','RY down','L2 half','L2 full','R2 half','R2 full','Cross','Circle','Square','Triangle','L1','R1','L3','R3','Select','Start','PS','Dpad up','Dpad right','Dpad down','Dpad left','Dpad up-right')
$log = Join-Path $PSScriptRoot 'DS3-Bluetooth-reports.txt'
'SDF HID capture' | Set-Content $log
foreach($step in $steps) {
 Write-Host "Hold: $step ; press Enter while holding (release other controls)."
 [void](Read-Host)
 $line = "$step : $([DS3Capture]::Read($path))"
 $line | Tee-Object -FilePath $log -Append
}
Write-Host "Saved: $log"

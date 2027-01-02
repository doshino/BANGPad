using System;
using System.IO;
using System.Threading.Channels;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Buffers.Binary;
using Microsoft.Win32.SafeHandles;

namespace StickLab;

public static class VibrationOutput
{
    public static bool Supported(IControllerAdapter a) => a is DualShock4Adapter or DualShock4BluetoothAdapter;
    public static byte Intensity(int percent) => (byte)Math.Round(Math.Clamp(percent,0,100)*255.0/100);
    public static uint Crc(ReadOnlySpan<byte> data)
    {
        uint crc=0xffffffff;
        void Add(byte b) { crc ^= b; for(int i=0;i<8;i++) crc=(crc>>1)^((crc&1)!=0?0xedb88320u:0u); }
        Add(0xa2); foreach(byte b in data) Add(b); return ~crc;
    }
    public static byte[] Report(bool bluetooth,int left,int right) => ReportBytes(bluetooth,Intensity(left),Intensity(right));
    public static byte[] ReportBytes(bool bluetooth,byte left,byte right)
    {
        var r=new byte[bluetooth?78:32];
        if(bluetooth){r[0]=0x11;r[1]=0xc0;r[3]=0x01;r[6]=right;r[7]=left;BinaryPrimitives.WriteUInt32LittleEndian(r.AsSpan(74),Crc(r.AsSpan(0,74)));}
        else {r[0]=0x05;r[1]=0x01;r[4]=right;r[5]=left;}
        return r;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFile(string name,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
    internal static FileStream Open(string path)
    {
        var h=CreateFile(path,0x40000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
        if(h.IsInvalid){int e=Marshal.GetLastWin32Error();h.Dispose();throw new IOException("HID vibration output error: "+e);}
        try{return new FileStream(h,FileAccess.Write,1,true);}catch{h.Dispose();throw;}
    }
}

// One serialized output worker per physical connection. No writes on the input loop.
public sealed class VibrationSession : IAsyncDisposable
{
    readonly string path; readonly bool bluetooth; readonly SemaphoreSlim gate=new(1,1);
    readonly object sync=new(); CancellationTokenSource? current; bool closed;
    readonly Channel<byte> updates=Channel.CreateBounded<byte>(new BoundedChannelOptions(1){FullMode=BoundedChannelFullMode.DropOldest,SingleReader=true});
    readonly Task gameWorker; byte gameLeft,gameRight;
    VibrationTuning tuning=VibrationTuning.Default;
    public VibrationTuning Tuning { get { lock(sync)return tuning; } set { lock(sync){if(closed)return;tuning=value.Normalize();updates.Writer.TryWrite(0);} } }
    public RumblePreview Preview { get { lock(sync){var (l,r)=tuning.Apply(gameLeft,gameRight);return new(gameLeft,gameRight,l,r);} } }
    public VibrationSession(string path,bool bluetooth){this.path=path;this.bluetooth=bluetooth;gameWorker=Task.Run(GameLoop);}
    public void Game(byte left,byte right){lock(sync){if(closed)return;gameLeft=left;gameRight=right;updates.Writer.TryWrite(0);}}
    async Task GameLoop(){
        while(await updates.Reader.WaitToReadAsync()){
            while(updates.Reader.TryRead(out _)){}
            await gate.WaitAsync();
            try{
                byte l,r; lock(sync){(l,r)=tuning.Apply(gameLeft,gameRight);}
                using var stream=VibrationOutput.Open(path);
                using var timeout=new CancellationTokenSource(1000);
                await stream.WriteAsync(VibrationOutput.ReportBytes(bluetooth,l,r),timeout.Token);
            }catch(Exception ex){System.Diagnostics.Debug.WriteLine("Rumble output: "+ex.Message);}
            finally{gate.Release();}
        }
    }
    public void Stop(){lock(sync)current?.Cancel();}
    public Task Test(int left,int right,int milliseconds)
    {
        lock(sync){if(closed)throw new ObjectDisposedException(nameof(VibrationSession));current?.Cancel();var c=new CancellationTokenSource();current=c;return Task.Run(()=>Run(left,right,Math.Clamp(milliseconds,100,3000),c));}
    }
    async Task Run(int left,int right,int duration,CancellationTokenSource c)
    {
        bool entered=false;
        try{
            await gate.WaitAsync(c.Token);entered=true;c.Token.ThrowIfCancellationRequested();
            using var stream=VibrationOutput.Open(path);
            try{using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(c.Token)){timeout.CancelAfter(1000);await stream.WriteAsync(VibrationOutput.Report(bluetooth,left,right),timeout.Token);}await Task.Delay(duration,c.Token);}
            finally{using var timeout=new CancellationTokenSource(1000);await stream.WriteAsync(VibrationOutput.Report(bluetooth,0,0),timeout.Token);}
        }catch(OperationCanceledException) when(c.IsCancellationRequested){}
        finally{lock(sync){if(ReferenceEquals(current,c)){current=null;if(!closed)updates.Writer.TryWrite(0);}c.Dispose();}if(entered)gate.Release();}
    }
    public async ValueTask DisposeAsync(){lock(sync){closed=true;current?.Cancel();gameLeft=gameRight=0;updates.Writer.TryWrite(0);updates.Writer.TryComplete();}await gameWorker;await gate.WaitAsync();gate.Release();}
}

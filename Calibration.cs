using System;
using System.IO;
using System.Text.Json;

namespace StickLab;

public sealed class StickCalibration
{
    public const int Bins = 36;
    public double X { get; }
    public double Y { get; }
    readonly double[] radii;
    public double[] Radii => (double[])radii.Clone();
    public StickCalibration(double x, double y, double[] radii)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y) || Math.Abs(x)>0.25 || Math.Abs(y)>0.25 || radii == null || radii.Length != Bins)
            throw new ArgumentException("Invalid center or range data.");
        foreach (double r in radii)
            if (!double.IsFinite(r) || r < 0.5 || r > 1.8) throw new ArgumentException("Invalid radial range.");
        X=x; Y=y; this.radii=(double[])radii.Clone();
    }
    public static double Sector(double x, double y)
    {
        double a=Math.Atan2(y,x)*Bins/(2*Math.PI);
        return a<0?a+Bins:a;
    }
    public (double x,double y) Apply(double x,double y)
    {
        x-=X; y-=Y;
        double a=Sector(x,y); int i=(int)a % Bins;
        double f=a-Math.Floor(a);
        double r=radii[i]*(1-f)+radii[(i+1)%Bins]*f;
        double scale=1/Math.Max(r,Math.Sqrt(x*x+y*y));
        return (x*scale,y*scale);
    }
}

public sealed record CalibrationSettings(bool Enabled=false, StickCalibration? Left=null, StickCalibration? Right=null)
{
    static string PathName => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StickLab X","calibration.json");
    public static CalibrationSettings Load()
    {
        if (!File.Exists(PathName)) return new();
        return JsonSerializer.Deserialize<CalibrationSettings>(File.ReadAllText(PathName)) ?? new();
    }
    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        File.WriteAllText(PathName+".tmp",JsonSerializer.Serialize(this,new JsonSerializerOptions { WriteIndented=true }));
        File.Move(PathName+".tmp",PathName,true);
    }
}

// Capture is active only during the wizard. The HID loop never waits for UI rendering.
public sealed class CalibrationCapture
{
    readonly object gate=new();
    int phase, count;
    double sx,sy,cx,cy,peak;
    readonly double[] ranges=new double[StickCalibration.Bins];
    public bool Right { get; }
    public CalibrationCapture(bool right) { Right=right; }
    public void Add(ControllerState s)
    {
        double x=Right?s.RX:s.X, y=Right?s.RY:s.Y;
        lock(gate)
        {
            if(phase==0) { sx+=x; sy+=y; count++; peak=Math.Max(peak,Math.Sqrt(x*x+y*y)); }
            else if(phase==1)
            {
                x-=cx; y-=cy;
                int i=(int)Math.Round(StickCalibration.Sector(x,y))%StickCalibration.Bins;
                ranges[i]=Math.Max(ranges[i],Math.Sqrt(x*x+y*y));
            }
        }
    }
    public void BeginRotation()
    {
        lock(gate)
        {
            if(count<250 || peak>0.25) throw new InvalidOperationException("Keep the stick released for at least two seconds and retry if it moved.");
            cx=sx/count; cy=sy/count; phase=1;
        }
    }
    public (int count,int covered,double drift) Progress()
    {
        lock(gate) { int n=0; foreach(double r in ranges) if(r>=0.5)n++; return(count,n,count==0?0:Math.Sqrt(sx*sx+sy*sy)/count); }
    }
    public StickCalibration Finish()
    {
        lock(gate)
        {
            if(phase!=1) throw new InvalidOperationException("Complete center sampling first.");
            var result=new StickCalibration(cx,cy,ranges); phase=2; return result;
        }
    }
}

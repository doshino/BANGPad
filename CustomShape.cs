using System;
using System.Text.Json.Serialization;
namespace StickLab;
public sealed class CustomShape : IEquatable<CustomShape>
{
    const int N=1024;
    readonly double[] points, table;
    public double[] Radii => (double[])points.Clone();
    public string Preset {get;}
    public static CustomShape Circle {get;}=new(new double[]{1,1,1,1,1,1,1,1},"Circle");
    [JsonConstructor]
    public CustomShape(double[] radii,string preset="Custom")
    {
        if(radii==null || radii.Length!=8 || preset is not ("Custom" or "Circle" or "Square" or "Octagon" or "Diamond" or "Cross")) throw new ArgumentException("Invalid custom shape.");
        points=(double[])radii.Clone(); Preset=preset;
        foreach(double v in points) if(!double.IsFinite(v)||v<.1||v>Math.Sqrt(2)+.0001) throw new ArgumentException("Invalid radius.");
        table=new double[N+1];
        for(int i=0;i<=N;i++) {
            double a=2*Math.PI*i/N, x=Math.Abs(Math.Sin(a)), y=Math.Abs(Math.Cos(a));
            double k=i*8.0/N; int j=(int)k%8; double f=k-Math.Floor(k), s=f*f*(3-2*f);
            double v=Preset switch {"Circle"=>1,"Square"=>1/Math.Max(x,y),"Diamond"=>1/(x+y),"Octagon"=>Math.Cos(Math.PI/8)/Math.Cos((a+Math.PI/8)%(Math.PI/4)-Math.PI/8),_=>points[j]*(1-s)+points[(j+1)%8]*s};
            table[i]=Math.Min(v,1/Math.Max(x,y));
        }
    }
    public double Radius(double angle) { double p=angle/(2*Math.PI); p=(p-Math.Floor(p))*N; int i=Math.Min(N-1,(int)p); return table[i]+(table[i+1]-table[i])*(p-i); }
    public bool Equals(CustomShape? other) { if(other==null||Preset!=other.Preset)return false; for(int i=0;i<8;i++)if(points[i]!=other.points[i])return false;return true; }
    public override bool Equals(object? other)=>Equals(other as CustomShape);
    public override int GetHashCode(){var h=new HashCode();h.Add(Preset);foreach(var v in points)h.Add(v);return h.ToHashCode();}
}
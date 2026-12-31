using System;
using System.Text.Json.Serialization;
namespace StickLab;

// Immutable control points; the lookup table is built once, outside the HID loop.
public sealed record ResponseCurve
{
    const int Resolution = 1024;
    public double P25 { get; }
    public double P50 { get; }
    public double P75 { get; }
    readonly double[] table;
    [JsonConstructor]
    public ResponseCurve(double p25, double p50, double p75)
    {
        if (!double.IsFinite(p25) || !double.IsFinite(p50) || !double.IsFinite(p75) ||
            p25 < 0 || p25 > p50 || p50 > p75 || p75 > 1)
            throw new ArgumentException("Curve points must be finite and monotonic.");
        P25=p25; P50=p50; P75=p75;
        double[] y={0,p25,p50,p75,1};
        double[] d=new double[4], m=new double[5];
        for(int i=0;i<4;i++) d[i]=4*(y[i+1]-y[i]);
        m[0]=d[0]; m[4]=d[3];
        for(int i=1;i<4;i++) m[i]=d[i-1]*d[i]==0?0:2*d[i-1]*d[i]/(d[i-1]+d[i]);
        table=new double[Resolution+1];
        for(int i=0;i<=Resolution;i++)
        {
            double x=4.0*i/Resolution; int j=Math.Min(3,(int)x); double t=x-j;
            double t2=t*t,t3=t2*t;
            table[i]=Math.Clamp((2*t3-3*t2+1)*y[j]+(t3-2*t2+t)*m[j]/4+(-2*t3+3*t2)*y[j+1]+(t3-t2)*m[j+1]/4,y[j],y[j+1]);
        }
    }
    public bool Equals(ResponseCurve? other) => other is not null && P25==other.P25 && P50==other.P50 && P75==other.P75;
    public override int GetHashCode()=>HashCode.Combine(P25,P50,P75);
    public double Evaluate(double x)
    {
        double p=Math.Clamp(x,0,1)*Resolution; int i=(int)p;
        if(i>=Resolution)return 1;
        return table[i]+(table[i+1]-table[i])*(p-i);
    }
}
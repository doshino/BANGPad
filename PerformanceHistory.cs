using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace StickLab;

// UI-thread only. Reuses the existing rolling snapshot; never runs in the HID loop.
public sealed class PerformanceHistory
{
    public readonly record struct Point(double Seconds, PerformanceMonitor.Snapshot Metrics,
        long Reports, long Invalid, bool Connected, bool Virtual);
    readonly Queue<Point> points = new();
    long start = Stopwatch.GetTimestamp();
    long lastReports, lastInvalid, lastErrors;
    bool baseline;
    public long Reports { get; private set; }
    public long Invalid { get; private set; }
    public long Errors { get; private set; }
    public long Samples { get; private set; }
    public double MeanHz { get; private set; }
    public double MeanInternal { get; private set; }
    public double MeanJitter { get; private set; }
    public double MaxInternal { get; private set; }
    public double Elapsed => Stopwatch.GetElapsedTime(start).TotalSeconds;
    public Point[] Points => points.ToArray();
    public void Reset(Bridge bridge)
    {
        points.Clear(); start = Stopwatch.GetTimestamp();
        Reports = Invalid = Errors = Samples = 0;
        MeanHz = MeanInternal = MeanJitter = MaxInternal = 0;
        lastReports = Interlocked.Read(ref bridge.ReceivedReports);
        lastInvalid = Interlocked.Read(ref bridge.InvalidReports);
        lastErrors = bridge.Performance.Read().Errors;
        baseline = true;
    }
    public void Add(Bridge bridge, PerformanceMonitor.Snapshot p)
    {
        long r = Interlocked.Read(ref bridge.ReceivedReports), i = Interlocked.Read(ref bridge.InvalidReports);
        bool connected = bridge.PhysicalConnected;
        if (baseline)
        {
            Reports += r >= lastReports ? r-lastReports : r;
            Invalid += i >= lastInvalid ? i-lastInvalid : i;
            Errors += p.Errors >= lastErrors ? p.Errors-lastErrors : p.Errors;
        }
        else { Reports += r; Invalid += i; Errors += p.Errors; baseline = true; }
        lastReports=r; lastInvalid=i; lastErrors=p.Errors;
        double now=Elapsed;
        points.Enqueue(new Point(now,p,Reports,Invalid,connected,bridge.VirtualConnected));
        while(points.Count>1201 || (points.Count>0 && points.Peek().Seconds<now-300)) points.Dequeue();
        if (!connected || p.Count==0 || p.PhysicalHz<=0) return;
        Samples++;
        MeanHz += (p.PhysicalHz-MeanHz)/Samples;
        MeanInternal += (p.TotalMean-MeanInternal)/Samples;
        MeanJitter += (p.Jitter-MeanJitter)/Samples;
        MaxInternal=Math.Max(MaxInternal,p.Max);
    }
}
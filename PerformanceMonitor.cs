using System;
using System.Diagnostics;

namespace StickLab;

public sealed class PerformanceMonitor
{
    const int Capacity = 512;
    readonly object gate = new();
    readonly Entry[] entries = new Entry[Capacity];
    int next, count;
    long errors;
    readonly record struct Entry(long Stamp, double Interval, double Engine,
        double Submit, double Total, bool Submitted, bool Valid);
    public readonly record struct Snapshot(double PhysicalHz, double VirtualHz,
        double EngineMean, double SubmitMean, double TotalMean, double P95,
        double P99, double Max, double Jitter, long Errors, int Count);

    public void Reset()
    {
        lock (gate) { next = count = 0; errors = 0; }
    }

    public void Record(long stamp, double interval, double engine, double submit,
        double total, bool submitted, bool failed, bool transition)
    {
        lock (gate)
        {
            entries[next] = new(stamp, interval, engine, submit, total,
                submitted, !failed && !transition);
            next = (next + 1) % Capacity;
            count = Math.Min(count + 1, Capacity);
            if (failed) errors++;
        }
    }

    public Snapshot Read()
    {
        // Copy under lock; statistics and sorting run outside the HID lock.
        Entry[] copy;
        long errorCount;
        lock (gate)
        {
            copy = new Entry[count];
            for (int i = 0; i < count; i++)
                copy[i] = entries[(next - count + i + Capacity) % Capacity];
            errorCount = errors;
        }
        if (copy.Length == 0) return default;
        double engine = 0, submit = 0, total = 0, mean = 0, m2 = 0;
        int n = 0, sent = 0, intervals = 0, rateSent = 0;
        var sorted = new double[copy.Length];
        for (int i = 0; i < copy.Length; i++)
        {
            var e = copy[i];
            if (i > 0 && e.Submitted) rateSent++;
            if (e.Interval > 0)
            {
                intervals++;
                double delta = e.Interval - mean;
                mean += delta / intervals;
                m2 += delta * (e.Interval - mean);
            }
            if (!e.Valid) continue;
            engine += e.Engine;
            total += e.Total;
            sorted[n++] = e.Total;
            if (e.Submitted) { submit += e.Submit; sent++; }
        }
        Array.Sort(sorted, 0, n);
        double Percentile(double p) => n == 0 ? 0 : sorted[Math.Max(0, (int)Math.Ceiling(n * p) - 1)];
        double elapsed = Stopwatch.GetElapsedTime(copy[0].Stamp, copy[^1].Stamp).TotalSeconds;
        bool stale = Stopwatch.GetElapsedTime(copy[^1].Stamp).TotalSeconds > 1;
        return new Snapshot(
            elapsed > 0 && !stale ? (copy.Length - 1) / elapsed : 0,
            elapsed > 0 && !stale ? rateSent / elapsed : 0,
            n > 0 ? engine / n : 0, sent > 0 ? submit / sent : 0,
            n > 0 ? total / n : 0, Percentile(.95), Percentile(.99),
            n > 0 ? sorted[n - 1] : 0,
            intervals > 0 ? Math.Sqrt(Math.Max(0, m2 / intervals)) : 0,
            errorCount, n);
    }
}

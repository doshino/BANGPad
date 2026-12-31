
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using HIDMaestro;

namespace StickLab;

public sealed class Bridge
{
    public volatile Tuning Left = new();
    public volatile Tuning Right = new();

    public readonly record struct Sample(
        double X,
        double Y,
        double RX,
        double RY,
        double OX,
        double OY,
        double ORX,
        double ORY,
        double Us,
        double Hz
    );

    readonly object sampleGate = new();
    Sample latest;
    public Sample Latest { get { lock (sampleGate) return latest; } }
    public PerformanceMonitor Performance { get; } = new();

    public volatile bool PhysicalConnected;
    public volatile bool VirtualConnected;
    public volatile bool VirtualRequested;

    public volatile string Status = "Disconnected";
    public volatile string VirtualError = "";

    public long ReceivedReports;
    public long InvalidReports;

    static double Decode(byte value)
    {
        return value >= 128
            ? (value - 128) / 127.0
            : (value - 128) / 128.0;
    }

    static byte Encode(double value)
    {
        value = Math.Clamp(value, -1, 1);

        return (byte)Math.Clamp(
            Math.Round(
                128 + value * (value >= 0 ? 127 : 128)
            ),
            0,
            255
        );
    }

    public static string DetectProfile(string path)
    {
        if (path.Contains(
            "pid_09cc",
            StringComparison.OrdinalIgnoreCase))
        {
            return "dualshock-4-v2";
        }

        if (path.Contains(
            "pid_05c4",
            StringComparison.OrdinalIgnoreCase))
        {
            return "dualshock-4-v1-full";
        }

        throw new NotSupportedException(
            "Unsupported physical controller."
        );
    }

    public void SetVirtualOutput(bool enabled)
    {
        VirtualError = "";
        VirtualRequested = enabled;
    }

    public Task ReadPhysical(
        string path,
        CancellationToken ct)
    {
        return ReadLoop(
            path,
            DetectProfile(path),
            ct
        );
    }

    public Task Run(
        string path,
        string profile,
        CancellationToken ct)
    {
        VirtualRequested = true;

        return ReadLoop(path, profile, ct);
    }

    public Task RunVirtual(
        string path,
        CancellationToken ct)
    {
        return Run(
            path,
            DetectProfile(path),
            ct
        );
    }

    sealed class VirtualDevice : IDisposable
    {
        readonly HMContext context;
        readonly IDisposable controller;
        readonly Action<byte[]> submit;

        public VirtualDevice(string profile)
        {
            context = new HMContext();

            try
            {
                context.LoadDefaultProfiles();

                var selected =
                    context.GetProfile(profile)
                    ?? throw new InvalidOperationException(
                        $"Profile unavailable: {profile}"
                    );

                var pad =
                    context.CreateController(selected);

                controller = pad;

                submit = payload =>
                {
                    pad.SubmitRawReport(payload);
                };
            }
            catch
            {
                context.Dispose();
                throw;
            }
        }

        public void Submit(byte[] payload)
        {
            submit(payload);
        }

        public void Dispose()
        {
            try
            {
                controller.Dispose();
            }
            finally
            {
                context.Dispose();
            }
        }
    }

    async Task ReadLoop(
        string path,
        string profile,
        CancellationToken ct)
    {
        VirtualDevice? virtualPad = null;

        PhysicalConnected = false;
        VirtualConnected = false;

        ReceivedReports = 0;
        InvalidReports = 0;

        lock (sampleGate) latest = default;
        Performance.Reset();

        Status = "Opening physical controller...";

        void StopVirtual()
        {
            var pad = virtualPad;
            virtualPad = null;

            try
            {
                pad?.Dispose();
            }
            catch (Exception ex)
            {
                VirtualError = ex.Message;
            }
            finally
            {
                VirtualConnected = false;
            }
        }

        try
        {
            using var handle = Devices.Open(path);

            if (handle.IsInvalid)
            {
                int error =
                    System.Runtime.InteropServices.Marshal
                        .GetLastWin32Error();

                throw new IOException(
                    $"Physical controller error: {error}"
                );
            }

            using var stream = new FileStream(
                handle,
                FileAccess.Read,
                64,
                true
            );

            PhysicalConnected = true;

            Status = "Physical input active";

            byte[] report = new byte[64];
            byte[] payload = new byte[63];

            long previous = 0;
            double hz = 0;

            while (!ct.IsCancellationRequested)
            {
                int count = await stream.ReadAsync(
                    report.AsMemory(),
                    ct
                ).ConfigureAwait(false);

                long arrival = Stopwatch.GetTimestamp();

                if (count == 0)
                {
                    throw new IOException(
                        "Physical controller disconnected."
                    );
                }

                if (count != 64 || report[0] != 0x01)
                {
                    Interlocked.Increment(
                        ref InvalidReports
                    );

                    continue;
                }

                Interlocked.Increment(
                    ref ReceivedReports
                );

                double intervalMs = previous == 0 ? 0 :
                    Stopwatch.GetElapsedTime(previous, arrival).TotalMilliseconds;
                previous = arrival;
                bool transition = false;

                // Virtual controller lifecycle

                if (VirtualRequested &&
                    virtualPad == null)
                {
                    transition = true;
                    try
                    {
                        Status =
                            "Creating virtual controller...";

                        virtualPad =
                            new VirtualDevice(profile);

                        VirtualConnected = true;

                        VirtualError = "";

                        Status =
                            $"Virtual output active: {profile}";
                    }
                    catch (Exception ex)
                    {
                        StopVirtual();

                        VirtualRequested = false;
                        VirtualError = ex.ToString();

                        Status = "Virtual output failed";
                    }
                }

                if (!VirtualRequested &&
                    virtualPad != null)
                {
                    transition = true;
                    StopVirtual();

                    Status = "Physical input active";
                }

                long start = Stopwatch.GetTimestamp();

                // Physical axes

                double x = Decode(report[1]);
                double y = Decode(report[2]);

                double rx = Decode(report[3]);
                double ry = Decode(report[4]);

                // Deadzone engine

                var left = Left.Apply(x, y);
                var right = Right.Apply(rx, ry);

                long engineEnd = Stopwatch.GetTimestamp();
                double engineUs = Stopwatch.GetElapsedTime(start, engineEnd).TotalMicroseconds;
                double submissionUs = 0;
                bool submitted = false;
                bool failed = false;

                // Forward the original report,
                // replacing only the four axes.

                if (virtualPad != null)
                {
                    try
                    {
                        Buffer.BlockCopy(
                            report,
                            1,
                            payload,
                            0,
                            63
                        );

                        payload[0] = Encode(left.x);
                        payload[1] = Encode(left.y);

                        payload[2] = Encode(right.x);
                        payload[3] = Encode(right.y);

                        long submitStart = Stopwatch.GetTimestamp();
                        virtualPad.Submit(payload);
                        submissionUs = Stopwatch.GetElapsedTime(submitStart).TotalMicroseconds;
                        submitted = true;
                    }
                    catch (Exception ex)
                    {
                        StopVirtual();

                        VirtualRequested = false;
                        VirtualError = ex.ToString();

                        failed = true;
                        Status = "Virtual report failed";
                    }
                }

                double us = Stopwatch
                    .GetElapsedTime(start)
                    .TotalMicroseconds;

                if (intervalMs > 0)
                {
                    double instant = 1000 / intervalMs;
                    hz = hz == 0 ? instant : hz * 0.95 + 0.05 * instant;
                }
                Performance.Record(arrival, intervalMs, engineUs, submissionUs,
                    us, submitted, failed, transition);

                lock (sampleGate) latest = new Sample(
                    x,
                    y,
                    rx,
                    ry,
                    left.x,
                    left.y,
                    right.x,
                    right.y,
                    us,
                    hz
                );
            }
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            Status = "Disconnected";
        }
        catch (Exception ex)
        {
            Status = ex.Message;
            throw;
        }
        finally
        {
            VirtualRequested = false;

            StopVirtual();

            PhysicalConnected = false;
            VirtualConnected = false;
        }
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;

namespace StickLab;

// Lifecycle operations are serialized by the caller (WPF dispatcher).
public sealed class ControllerSession : IAsyncDisposable
{
    public string Path { get; }
    public Bridge Bridge { get; } = new();
    public PerformanceHistory History { get; } = new();
    public Guid? ProfileId { get; set; }
    CancellationTokenSource? cancellation;
    Task? worker;
    public bool Running => worker is { IsCompleted: false };
    public string? Error { get; private set; }
    public ControllerSession(string path, StickPair tuning, CalibrationSettings calibration)
    {
        Path = path;
        Bridge.SetTunings(tuning);
        Bridge.Calibration = calibration;
    }
    public void Start()
    {
        if (Running || cancellation != null) throw new InvalidOperationException("Stop the previous session first.");
        Error = null;
        cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        worker = Task.Run(async () => {
            try { await Bridge.ReadPhysical(Path, token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception ex) { Error = ex.Message; }
        });
    }
    public async Task StopAsync()
    {
        Bridge.SetVirtualOutput(false);
        cancellation?.Cancel();
        if (worker != null) await worker;
        cancellation?.Dispose();
        cancellation = null;
        worker = null;
    }
    public async ValueTask DisposeAsync() => await StopAsync();
}
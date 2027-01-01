using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace StickLab;

public sealed class VirtualOutput : IDisposable
{
    readonly Bridge bridge;
    readonly Button button;
    readonly DispatcherTimer timer;
    readonly HidHideManager hiding = new();
    string? physicalPath;
    string lastError = "";
    bool hidden;
    bool restoreRequested;
    bool physicalOnly;

    public VirtualOutput(Bridge bridge, Button button)
    {
        this.bridge = bridge;
        this.button = button;
        button.Click += Toggle;
        button.ToolTip = "Virtual output with automatic HidHide";
        timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        timer.Tick += Refresh;
        timer.Start();
    }

    public void SetPhysicalPath(string path) { physicalPath = path; physicalOnly = false; }

    void Report(Exception ex)
    {
        try { File.WriteAllText("virtual-error.log", ex.ToString()); } catch { }
        MessageBox.Show(ex.Message, "BANGPad / HidHide", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public void Stop()
    {
        restoreRequested = false;
        Release();
    }

    void Release()
    {
        try { hiding.Restore(); hidden = false; }
        catch (Exception ex) { Report(ex); }
        finally { bridge.SetVirtualOutput(false); }
    }

    public bool IsHidden => hidden;
    void Toggle(object sender, RoutedEventArgs e) => ToggleOutput();
    public void ToggleOutput()
    {
        if (bridge.VirtualRequested || bridge.VirtualConnected) { Stop(); return; }
        if (!bridge.PhysicalConnected || physicalPath == null || physicalOnly) return;
        lastError = "";
        restoreRequested = true;
        bridge.SetVirtualOutput(true);
    }

    void Refresh(object? sender, EventArgs e)
    {
        if (bridge.VirtualConnected && bridge.VirtualRequested && !hidden && physicalPath != null) {
            try { hiding.Hide(physicalPath); hidden = true; }
            catch (Exception ex) { Stop(); Report(ex); }
        }
        if (hidden && !bridge.SwitchingOutput && (!bridge.VirtualConnected || !bridge.VirtualRequested)) {
            Release();
        }
        button.IsEnabled = bridge.PhysicalConnected && !physicalOnly;
        button.Content = physicalOnly ? "Virtual Output: unavailable" : bridge.VirtualConnected && hidden ? "Virtual Output: ON" :
            bridge.VirtualRequested ? "Virtual Output: Starting..." : "Virtual Output: OFF";
        bool active=bridge.VirtualConnected && hidden;
        button.Background=AppTheme.Brush(active?"#681818":"#202020");
        button.Foreground=AppTheme.Brush(active?"#FF3333":"#F2F2F2");
        string error = bridge.VirtualError;
        if (!string.IsNullOrWhiteSpace(error) && error != lastError) {
            lastError = error;
            Stop();
            Report(new IOException(error));
        }
    }

    public void SuspendForReconnect() => Release();

    public void ResumeAfterReconnect()
    {
        if (restoreRequested && bridge.PhysicalConnected && !hidden) {
            lastError = "";
            bridge.SetVirtualOutput(true);
        }
    }

    public void Dispose()
    {
        timer.Stop();
        timer.Tick -= Refresh;
        button.Click -= Toggle;
        Stop();
    }
}
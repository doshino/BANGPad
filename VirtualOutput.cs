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
        bridge.SetVirtualOutput(true);
    }

    void Refresh(object? sender, EventArgs e)
    {
        if (bridge.VirtualConnected && bridge.VirtualRequested && !hidden && physicalPath != null) {
            try { hiding.Hide(physicalPath); hidden = true; }
            catch (Exception ex) { Stop(); Report(ex); }
        }
        if (hidden && (!bridge.VirtualConnected || !bridge.VirtualRequested)) Stop();
        button.IsEnabled = bridge.PhysicalConnected && !physicalOnly;
        button.Content = physicalOnly ? "Virtual Output: unavailable" : bridge.VirtualConnected && hidden ? "Virtual Output: ON" :
            bridge.VirtualRequested ? "Virtual Output: Starting..." : "Virtual Output: OFF";
        button.Background = new SolidColorBrush(bridge.VirtualConnected && hidden ?
            Color.FromRgb(25,71,53) : Color.FromRgb(32,32,32));
        button.Foreground = new SolidColorBrush(bridge.VirtualConnected && hidden ?
            Color.FromRgb(86,212,155) : Color.FromRgb(242,242,242));
        string error = bridge.VirtualError;
        if (!string.IsNullOrWhiteSpace(error) && error != lastError) {
            lastError = error;
            Stop();
            Report(new IOException(error));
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
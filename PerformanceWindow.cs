using System;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace StickLab;

public sealed class PerformanceWindow : Window
{
    readonly Bridge bridge;
    readonly PerformanceHistory history;
    readonly DispatcherTimer timer = new() { Interval=TimeSpan.FromMilliseconds(500) };
    readonly TextBlock summary=new() { TextWrapping=TextWrapping.Wrap };
    readonly TextBlock live=new() { TextWrapping=TextWrapping.Wrap };
    readonly ComboBox range=new() { Width=120, Margin=new Thickness(4) };
    readonly Canvas[] charts=new Canvas[3];
    readonly TextBlock[] labels=new TextBlock[3];
    bool paused;
    static Brush B(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    public PerformanceWindow(Bridge bridge, PerformanceHistory history)
    {
        this.bridge=bridge; this.history=history;
        Title="StickLab X - Performance Analytics"; Width=920; Height=790; MinWidth=620; MinHeight=520;
        WindowStartupLocation=WindowStartupLocation.CenterOwner; Background=B("#0C131B"); Foreground=B("#E7EEF5");
        var root=new DockPanel { Margin=new Thickness(18) }; Content=root;
        var header=new StackPanel(); DockPanel.SetDock(header,Dock.Top); root.Children.Add(header);
        header.Children.Add(new TextBlock { Text="PERFORMANCE ANALYTICS", FontSize=24, FontWeight=FontWeights.SemiBold });
        var actions=new WrapPanel(); header.Children.Add(actions);
        foreach(var s in new[]{"30 seconds","1 minute","5 minutes"}) range.Items.Add(s);
        range.SelectedIndex=1; actions.Children.Add(range);
        Button Add(string text,Action action) { var b=new Button {Content=text,Margin=new Thickness(4),Padding=new Thickness(10,7,10,7),Background=B("#1C2C39"),Foreground=Foreground}; b.Click+=(_,_)=>action();actions.Children.Add(b);return b; }
        Button pause=null!; pause=Add("Pause visualization",()=>{paused=!paused;pause.Content=paused?"Resume visualization":"Pause visualization";if(!paused)Refresh();});
        Add("Reset statistics",()=>{if(MessageBox.Show(this,"Clear analytics history and session statistics?","Performance",MessageBoxButton.YesNo)==MessageBoxResult.Yes){history.Reset(bridge);Refresh();}});
        Add("Export CSV",Export);
        live.Margin=new Thickness(0,8,0,8); header.Children.Add(live);
        var body=new StackPanel(); root.Children.Add(new ScrollViewer {Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        string[] titles={"Physical report rate (Hz)","Internal processing mean (µs)","Interval jitter SD (ms)"};
        for(int i=0;i<3;i++)
        {
            var panel=new StackPanel {Background=B("#141F29"),Margin=new Thickness(0,0,0,8)};
            labels[i]=new TextBlock {Text=titles[i],Margin=new Thickness(10,6,10,0),FontWeight=FontWeights.SemiBold};panel.Children.Add(labels[i]);
            charts[i]=new Canvas {Height=112,Margin=new Thickness(10,4,10,8),ClipToBounds=true};panel.Children.Add(charts[i]);body.Children.Add(panel);
        }
        summary.Margin=new Thickness(8);body.Children.Add(summary);
        body.Children.Add(new TextBlock {Text="Session averages are averages of sampled rolling windows, not per-report statistics. Internal time is not end-to-end latency. History is retained in RAM for up to five minutes.",TextWrapping=TextWrapping.Wrap,Foreground=B("#91A5B6"),Margin=new Thickness(8)});
        range.SelectionChanged+=(_,_)=>{if(!paused)Refresh();};
        timer.Tick+=(_,_)=>{if(!paused)Refresh();}; Loaded+=(_,_)=>{Refresh();timer.Start();}; Closed+=(_,_)=>timer.Stop();
    }
    void Refresh()
    {
        var data=history.Points; double now=history.Elapsed;
        int seconds=range.SelectedIndex==0?30:range.SelectedIndex==2?300:60;
        var p=data.LastOrDefault();
        live.Text=p.Connected?$"Physical: {p.Metrics.PhysicalHz:F1} Hz   |   Virtual submissions: {p.Metrics.VirtualHz:F1}/s   |   Internal: {p.Metrics.TotalMean:F2} µs   |   Jitter: {p.Metrics.Jitter:F3} ms":"Physical controller disconnected / waiting for data";
        var visible=data.Where(x=>x.Seconds>=now-seconds).ToArray();
        Draw(0,visible,now,seconds,x=>x.Metrics.PhysicalHz,"#56D49B",1);
        Draw(1,visible,now,seconds,x=>x.Metrics.TotalMean,"#FF963E",.1);
        Draw(2,visible,now,seconds,x=>x.Metrics.Jitter,"#719DD0",.001);
        summary.Text=$"SESSION STATISTICS   |   {TimeSpan.FromSeconds(now):hh\\:mm\\:ss}\nReports: {history.Reports:N0}   |   Invalid: {history.Invalid:N0}   |   Submit errors: {history.Errors:N0}\nSampled windows: {history.Samples:N0}   |   Mean rate: {history.MeanHz:F2} Hz\nMean internal: {history.MeanInternal:F2} µs   |   Observed peak: {history.MaxInternal:F2} µs   |   Mean jitter SD: {history.MeanJitter:F3} ms";
    }
    void Draw(int index,PerformanceHistory.Point[] data,double now,int seconds,Func<PerformanceHistory.Point,double> value,string color,double floor)
    {
        var c=charts[index];c.Children.Clear();double w=c.ActualWidth,h=c.Height;if(w<100)return;
        double left=64,right=w-8,top=5,bottom=h-22;
        var valid=data.Where(p=>p.Connected && p.Metrics.Count>0 && p.Metrics.PhysicalHz>0).ToArray();
        double max=Math.Max(floor,valid.Length==0?floor:valid.Max(value)*1.1);
        for(int j=0;j<=4;j++) {double y=bottom-(bottom-top)*j/4; c.Children.Add(new Line {X1=left,X2=right,Y1=y,Y2=y,Stroke=B("#304352")}); var t=new TextBlock {Text=(max*j/4).ToString("0.###"),FontSize=10,Foreground=B("#91A5B6")};Canvas.SetTop(t,y-5);c.Children.Add(t);}
        Polyline? line=null;double previous=-1;
        foreach(var p in data)
        {
            if(!p.Connected || p.Metrics.Count==0 || p.Metrics.PhysicalHz<=0){line=null;continue;}
            if(line==null || p.Seconds-previous>1){line=new Polyline {Stroke=B(color),StrokeThickness=1.6};c.Children.Add(line);}
            line.Points.Add(new Point(left+(right-left)*Math.Clamp((p.Seconds-now+seconds)/seconds,0,1),bottom-(bottom-top)*Math.Clamp(value(p)/max,0,1)));previous=p.Seconds;
        }
        var axis=new TextBlock {Text=$"-{seconds}s                                      Now",Foreground=B("#91A5B6"),FontSize=11};Canvas.SetLeft(axis,left);Canvas.SetTop(axis,bottom+4);c.Children.Add(axis);
    }
    void Export()
    {
        var d=new SaveFileDialog {Filter="CSV files|*.csv",DefaultExt=".csv",AddExtension=true,FileName="sticklab-performance.csv"};if(d.ShowDialog(this)!=true)return;
        try {using var writer=new StreamWriter(d.FileName);writer.WriteLine("elapsed_s,connected,virtual,physical_hz,virtual_submissions_s,engine_us,submit_us,internal_us,p95_us,p99_us,max_us,jitter_ms,reports,invalid,submit_errors_window_counter,window_count");foreach(var x in history.Points){var p=x.Metrics;writer.WriteLine(FormattableString.Invariant($"{x.Seconds:F3},{x.Connected},{x.Virtual},{p.PhysicalHz:F3},{p.VirtualHz:F3},{p.EngineMean:F4},{p.SubmitMean:F4},{p.TotalMean:F4},{p.P95:F4},{p.P99:F4},{p.Max:F4},{p.Jitter:F6},{x.Reports},{x.Invalid},{p.Errors},{p.Count}"));}MessageBox.Show(this,"History exported.","Performance");}catch(Exception ex){MessageBox.Show(this,ex.Message,"Export failed");}
    }
}
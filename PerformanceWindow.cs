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

public sealed class PerformanceWindow : UserControl, IDisposable
{
    readonly Bridge bridge;
    readonly PerformanceHistory history;
    readonly DispatcherTimer timer = new() { Interval=TimeSpan.FromMilliseconds(500) };
    readonly TextBlock summary=new() { TextWrapping=TextWrapping.Wrap };
    readonly TextBlock[] metricValues=new TextBlock[4];
    
    int rangeIndex=1;
    readonly Canvas[] charts=new Canvas[3];
    readonly TextBlock[] labels=new TextBlock[3];
    bool paused;
    static Brush B(string hex)=>AppTheme.Brush(hex);
    public PerformanceWindow(Bridge bridge, PerformanceHistory history)
    {
        this.bridge=bridge; this.history=history;
         
         Background=B("#080808"); Foreground=B("#F2F2F2");
        var root=new DockPanel { Margin=new Thickness(16,8,16,8) }; Content=root;
        var header=new StackPanel(); DockPanel.SetDock(header,Dock.Top); root.Children.Add(header);
        header.Children.Add(new TextBlock { Text="PERFORMANCE ANALYTICS", FontSize=21, FontWeight=FontWeights.SemiBold });
        var actions=new WrapPanel(); header.Children.Add(actions);
        header.Children.Add(new TextBlock{Text="Live controller telemetry and session history",Foreground=B("#AAAAAA"),Margin=new Thickness(0,2,0,4)});
        var ranges=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Width=320};actions.Children.Add(ranges);
        void RenderRanges(){ranges.Children.Clear();string[] names={"30 seconds","1 minute","5 minutes"};for(int i=0;i<3;i++){int k=i;ranges.Children.Add(AppTheme.ActionButton(names[i],()=>{rangeIndex=k;RenderRanges();if(!paused)Refresh();},rangeIndex==i));}}RenderRanges();
        Button Add(string text,Action action){var b=AppTheme.ActionButton(text,action);actions.Children.Add(b);return b;}
        Button pause=null!; pause=Add("Pause visualization",()=>{paused=!paused;pause.Content=paused?"Resume visualization":"Pause visualization";if(!paused)Refresh();});
        Add("Reset statistics",()=>{if(MessageBox.Show(Window.GetWindow(this),"Clear analytics history and session statistics?","Performance",MessageBoxButton.YesNo)==MessageBoxResult.Yes){history.Reset(bridge);Refresh();}});
        Add("Export CSV",Export);
        var metrics=new System.Windows.Controls.Primitives.UniformGrid{Columns=4,Margin=new Thickness(0,4,0,8)};header.Children.Add(metrics);
        string[] metricNames={"Physical (Hz)","Virtual submissions/s","Internal (µs)","Jitter (ms)"};
        for(int i=0;i<4;i++){var stack=new StackPanel();stack.Children.Add(new TextBlock{Text=metricNames[i],Foreground=B("#AAAAAA"),FontSize=12});metricValues[i]=new TextBlock{Text="—",FontSize=20,FontWeight=FontWeights.SemiBold};stack.Children.Add(metricValues[i]);metrics.Children.Add(new Border{Child=stack,Background=B("#191919"),CornerRadius=new CornerRadius(8),Padding=new Thickness(10),Margin=new Thickness(0,0,6,0)});}
        var body=new Grid();body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3,GridUnitType.Star)});body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star),MinWidth=220});root.Children.Add(body);
        var graphGrid=new Grid{Margin=new Thickness(0,0,8,0)};body.Children.Add(graphGrid);
        string[] titles={"Physical report rate (Hz)","Internal processing mean (µs)","Interval jitter SD (ms)"};
        for(int i=0;i<3;i++){
            graphGrid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
            var panel=new DockPanel();labels[i]=new TextBlock{Text=titles[i],FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,4)};DockPanel.SetDock(labels[i],Dock.Top);panel.Children.Add(labels[i]);
            charts[i]=new Canvas{ClipToBounds=true};panel.Children.Add(charts[i]);
            var card=new Border{Child=panel,Background=B("#131313"),BorderBrush=B("#383838"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Padding=new Thickness(8),Margin=new Thickness(0,0,0,6)};Grid.SetRow(card,i);graphGrid.Children.Add(card);
            charts[i].SizeChanged+=(_,_)=>Refresh();
        }
        var stats=new StackPanel();stats.Children.Add(new TextBlock{Text="SESSION STATISTICS",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,10)});stats.Children.Add(summary);stats.Children.Add(new TextBlock{Text="Session averages use sampled rolling windows. Internal time is not end-to-end latency. History is retained in RAM for up to five minutes.",TextWrapping=TextWrapping.Wrap,Foreground=B("#AAAAAA"),FontSize=11,Margin=new Thickness(0,12,0,0)});
        var side=new Border{Child=CompactScroll(stats),Background=B("#191919"),BorderBrush=B("#383838"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Padding=new Thickness(12),Margin=new Thickness(0,0,0,6)};Grid.SetColumn(side,1);body.Children.Add(side);
        timer.Tick+=(_,_)=>{if(!paused)Refresh();}; Loaded+=(_,_)=>{Refresh();timer.Start();};
    }
    static ScrollViewer CompactScroll(UIElement content)
    {
        var viewer=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        const string scrollStyle = """
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="{x:Type ScrollBar}">
          <Setter Property="Width" Value="6"/>
          <Setter Property="Template"><Setter.Value>
            <ControlTemplate TargetType="{x:Type ScrollBar}">
              <Border Background="#202020" CornerRadius="4" Padding="1">
                <Track x:Name="PART_Track" Orientation="Vertical" IsDirectionReversed="True" Minimum="{TemplateBinding Minimum}" Maximum="{TemplateBinding Maximum}" ViewportSize="{TemplateBinding ViewportSize}" Value="{Binding Value, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}">
                  <Track.DecreaseRepeatButton><RepeatButton Command="{x:Static ScrollBar.PageUpCommand}" Focusable="False"><RepeatButton.Template><ControlTemplate TargetType="RepeatButton"><Border Background="Transparent"/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
                  <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType="Thumb"><Border x:Name="grip" Background="#777777" CornerRadius="3"/><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="grip" Property="Background" Value="#FF3333"/></Trigger><Trigger Property="IsDragging" Value="True"><Setter TargetName="grip" Property="Background" Value="#FF3333"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
                  <Track.IncreaseRepeatButton><RepeatButton Command="{x:Static ScrollBar.PageDownCommand}" Focusable="False"><RepeatButton.Template><ControlTemplate TargetType="RepeatButton"><Border Background="Transparent"/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>
                </Track>
              </Border>
            </ControlTemplate>
          </Setter.Value></Setter>
        </Style>
        """;
        viewer.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=(Style)System.Windows.Markup.XamlReader.Parse(AppTheme.Markup(scrollStyle));
        return viewer;
    }
    public void Dispose() => timer.Stop();
    void Refresh()
    {
        var data=history.Points; double now=history.Elapsed;
        int seconds=rangeIndex==0?30:rangeIndex==2?300:60;
        var p=data.LastOrDefault();
        string[] readings=p.Connected?new[]{p.Metrics.PhysicalHz.ToString("F1"),p.Metrics.VirtualHz.ToString("F1"),p.Metrics.TotalMean.ToString("F2"),p.Metrics.Jitter.ToString("F3")}:new[]{"—","—","—","—"};
        for(int i=0;i<4;i++)metricValues[i].Text=readings[i];
        var visible=data.Where(x=>x.Seconds>=now-seconds).ToArray();
        Draw(0,visible,now,seconds,x=>x.Metrics.PhysicalHz,"#56D49B",1);
        Draw(1,visible,now,seconds,x=>x.Metrics.TotalMean,"#FF3333",.1);
        Draw(2,visible,now,seconds,x=>x.Metrics.Jitter,"#D0D0D0",.001);
        summary.Text=$"Duration: {TimeSpan.FromSeconds(now):hh\\:mm\\:ss}\n\nReports: {history.Reports:N0}\nInvalid: {history.Invalid:N0}\nSubmit errors: {history.Errors:N0}\n\nSampled windows: {history.Samples:N0}\nMean rate: {history.MeanHz:F2} Hz\nMean internal: {history.MeanInternal:F2} µs\nObserved peak: {history.MaxInternal:F2} µs\nMean jitter SD: {history.MeanJitter:F3} ms\n\nCurrent P95: {p.Metrics.P95:F2} µs\nCurrent P99: {p.Metrics.P99:F2} µs\nCurrent maximum: {p.Metrics.Max:F2} µs";
    }
    void Draw(int index,PerformanceHistory.Point[] data,double now,int seconds,Func<PerformanceHistory.Point,double> value,string color,double floor)
    {
        var c=charts[index];c.Children.Clear();double w=c.ActualWidth,h=c.ActualHeight;if(w<100||h<42)return;
        double left=64,right=w-8,top=5,bottom=h-22;
        var valid=data.Where(p=>p.Connected && p.Metrics.Count>0 && p.Metrics.PhysicalHz>0).ToArray();
        double max=Math.Max(floor,valid.Length==0?floor:valid.Max(value)*1.1);
        for(int j=0;j<=4;j++) {double y=bottom-(bottom-top)*j/4; c.Children.Add(new Line {X1=left,X2=right,Y1=y,Y2=y,Stroke=B("#383838")}); var t=new TextBlock {Text=(max*j/4).ToString("0.###"),FontSize=10,Foreground=B("#AAAAAA")};Canvas.SetTop(t,y-5);c.Children.Add(t);}
        Polyline? line=null;double previous=-1;
        foreach(var p in data)
        {
            if(!p.Connected || p.Metrics.Count==0 || p.Metrics.PhysicalHz<=0){line=null;continue;}
            if(line==null || p.Seconds-previous>1){line=new Polyline {Stroke=B(color),StrokeThickness=1.6};c.Children.Add(line);}
            line.Points.Add(new Point(left+(right-left)*Math.Clamp((p.Seconds-now+seconds)/seconds,0,1),bottom-(bottom-top)*Math.Clamp(value(p)/max,0,1)));previous=p.Seconds;
        }
        var axis=new TextBlock {Text=$"-{seconds}s",Foreground=B("#AAAAAA"),FontSize=11};Canvas.SetLeft(axis,left);Canvas.SetTop(axis,bottom+4);c.Children.Add(axis);var end=new TextBlock{Text="Now",Foreground=B("#AAAAAA"),FontSize=11};Canvas.SetLeft(end,right-26);Canvas.SetTop(end,bottom+4);c.Children.Add(end);
    }
    void Export()
    {
        var d=new SaveFileDialog {Filter="CSV files|*.csv",DefaultExt=".csv",AddExtension=true,FileName="bangpad-performance.csv"};if(d.ShowDialog(Window.GetWindow(this))!=true)return;
        try {using var writer=new StreamWriter(d.FileName);writer.WriteLine("elapsed_s,connected,virtual,physical_hz,virtual_submissions_s,engine_us,submit_us,internal_us,p95_us,p99_us,max_us,jitter_ms,reports,invalid,submit_errors_window_counter,window_count");foreach(var x in history.Points){var p=x.Metrics;writer.WriteLine(FormattableString.Invariant($"{x.Seconds:F3},{x.Connected},{x.Virtual},{p.PhysicalHz:F3},{p.VirtualHz:F3},{p.EngineMean:F4},{p.SubmitMean:F4},{p.TotalMean:F4},{p.P95:F4},{p.P99:F4},{p.Max:F4},{p.Jitter:F6},{x.Reports},{x.Invalid},{p.Errors},{p.Count}"));}MessageBox.Show(Window.GetWindow(this),"History exported.","Performance");}catch(Exception ex){MessageBox.Show(Window.GetWindow(this),ex.Message,"Export failed");}
    }
}
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace StickLab;

public sealed class CalibrationWindow : Window
{
    readonly Bridge bridge;
    readonly DispatcherTimer timer=new() { Interval=TimeSpan.FromMilliseconds(33) };
    readonly ComboBox stick=new() { Margin=new Thickness(0,8,0,8) };
    readonly TextBlock info=new() { TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,10,0,10) };
    readonly TextBlock live=new() { TextWrapping=TextWrapping.Wrap };
    readonly Canvas plot=new() { Width=300,Height=300,ClipToBounds=true };
    readonly Ellipse raw=new() { Width=8,Height=8,Fill=Brushes.White };
    readonly Ellipse corrected=new() { Width=12,Height=12,Stroke=Brushes.Orange,StrokeThickness=2 };
    readonly Polyline trail=new() { Stroke=Brushes.SlateGray,StrokeThickness=1 };
    readonly CheckBox enabled=new() { Content="Enable calibration", Margin=new Thickness(0,8,0,8) };
    readonly Button start=new() { Content="1. Sample center" }, rotate=new() { Content="2. Sample rotation" }, finish=new() { Content="3. Save & apply" };
    CalibrationCapture? capture;
    CalibrationSettings draft;
    bool rotating;
    public CalibrationWindow(Bridge bridge)
    {
        this.bridge=bridge; draft=bridge.Calibration;
        Title="StickLab X — Analog Calibration"; Width=560; Height=690;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Background=new SolidColorBrush(Color.FromRgb(12,19,27)); Foreground=Brushes.White;
        var panel=new StackPanel { Margin=new Thickness(20) };
        Content=new ScrollViewer { Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
        panel.Children.Add(new TextBlock { Text="ANALOG STICK CALIBRATION",FontSize=20,FontWeight=FontWeights.SemiBold });
        stick.Items.Add("Left stick"); stick.Items.Add("Right stick"); stick.SelectedIndex=0;
        panel.Children.Add(stick);
        var circle=new Ellipse { Width=280,Height=280,Stroke=Brushes.SlateGray,StrokeDashArray=new DoubleCollection {4,4} };
        Canvas.SetLeft(circle,10); Canvas.SetTop(circle,10); plot.Children.Add(circle);
        plot.Children.Add(new Line { X1=10,X2=290,Y1=150,Y2=150,Stroke=Brushes.DimGray });
        plot.Children.Add(new Line { X1=150,X2=150,Y1=10,Y2=290,Stroke=Brushes.DimGray });
        plot.Children.Add(trail); plot.Children.Add(raw); plot.Children.Add(corrected); panel.Children.Add(plot);
        panel.Children.Add(live); panel.Children.Add(info);
        enabled.Foreground=Brushes.White; enabled.IsChecked=draft.Enabled; panel.Children.Add(enabled);
        foreach(var b in new[]{start,rotate,finish}) { b.Margin=new Thickness(0,3,0,3); b.Padding=new Thickness(8); panel.Children.Add(b); }
        var reset=new Button { Content="Reset selected stick",Margin=new Thickness(0,3,0,3),Padding=new Thickness(8) }; panel.Children.Add(reset);
        info.Text="Release the selected stick, then sample its center. White = raw; orange = calibrated before deadzones.";
        rotate.IsEnabled=finish.IsEnabled=false;
        start.Click+=(_,_)=>Safe(()=> { if(!bridge.PhysicalConnected)throw new InvalidOperationException("Controller disconnected."); capture=new CalibrationCapture(stick.SelectedIndex==1); bridge.Capture=capture; rotating=false; trail.Points.Clear(); stick.IsEnabled=false; rotate.IsEnabled=true; finish.IsEnabled=false; info.Text="Keep the stick released for at least two seconds, then click Sample rotation."; });
        rotate.Click+=(_,_)=>Safe(()=> { capture!.BeginRotation(); rotating=true; rotate.IsEnabled=false; finish.IsEnabled=true; info.Text="Rotate slowly against the outer gate several times in both directions, covering every sector."; });
        finish.Click+=(_,_)=>Safe(()=> { if(!bridge.PhysicalConnected)throw new InvalidOperationException("Controller disconnected."); var c=capture!.Finish(); var next=stick.SelectedIndex==1?draft with { Right=c,Enabled=true }:draft with { Left=c,Enabled=true }; try { Commit(next); } finally { StopCapture(); } info.Text="Saved. Rotate again to verify the orange output."; });
        enabled.Click+=(_,_)=>Safe(()=>Commit(draft with { Enabled=enabled.IsChecked==true }));
        reset.Click+=(_,_)=>Safe(()=> { StopCapture(); Commit(stick.SelectedIndex==1?draft with { Right=null }:draft with { Left=null }); trail.Points.Clear(); });
        stick.SelectionChanged+=(_,_)=>trail.Points.Clear();
        timer.Tick+=(_,_)=>Draw(); timer.Start(); Closed+=(_,_)=> { timer.Stop(); StopCapture(); };
    }
    void Safe(Action action) { try { action(); } catch(Exception ex) { info.Text=ex.Message; enabled.IsChecked=draft.Enabled; } }
    void Commit(CalibrationSettings next) { next.Save(); draft=next; bridge.Calibration=next; enabled.IsChecked=next.Enabled; }
    void StopCapture() { bridge.Capture=null; capture=null; rotating=false; stick.IsEnabled=true; rotate.IsEnabled=finish.IsEnabled=false; }
    void Draw()
    {
        if(!bridge.PhysicalConnected) { StopCapture(); live.Text="Controller disconnected."; return; }
        var s=bridge.Latest; bool right=stick.SelectedIndex==1;
        double x=right?s.RX:s.X,y=right?s.RY:s.Y;
        var c=right?draft.Right:draft.Left;
        var v=draft.Enabled && c!=null?c.Apply(x,y):(x,y);
        void Place(Ellipse dot,double a,double b) { Canvas.SetLeft(dot,150+140*a-dot.Width/2); Canvas.SetTop(dot,150+140*b-dot.Height/2); }
        Place(raw,x,y); Place(corrected,v.Item1,v.Item2);
        if(rotating) { if(trail.Points.Count>=1500)trail.Points.RemoveAt(0); trail.Points.Add(new Point(150+140*x,150+140*y)); }
        live.Text=$"Raw: {x:F3}, {y:F3} | Corrected: {v.Item1:F3}, {v.Item2:F3}";
        if(capture!=null) { var p=capture.Progress(); live.Text+=$"\nCenter reports: {p.count} | Sectors: {p.covered}/36 | Center offset: {p.drift:P2}"; }
        else if(c!=null) { double error=0; foreach(double r in c.Radii)error+=Math.Abs(r-1); live.Text+=$"\nSaved center: {c.X:F3}, {c.Y:F3} | Sampled radial error: {error/StickCalibration.Bins:P2}"; }
    }
}

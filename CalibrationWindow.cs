using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace StickLab;

public sealed class CalibrationWindow : UserControl, IDisposable
{
    readonly Bridge bridge;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    readonly StickView[] views = { new(), new() };
    readonly Button start = new(), rotate = new(), finish = new(), reset = new(), cancel = new(), test = new();
    readonly CheckBox enabled = new();
    readonly Border[] cards = new Border[2];
    readonly TextBlock info = new() { TextWrapping = TextWrapping.Wrap };
    CalibrationSettings draft;
    CalibrationCapture? capture;
    int selected;
    bool testing;
    static Brush B(string hex) => AppTheme.Brush(hex);
    static readonly Brush Bg = B("#080808"), PanelBg = B("#131313"), ControlBg = B("#202020"), Edge = B("#383838"), TextBg = B("#F2F2F2"), Muted = B("#AAAAAA"), Accent = B("#FF3333"), Selected = B("#681818");

    readonly Action<CalibrationSettings>? saveCalibration;
    public CalibrationWindow(Bridge bridge, Action<CalibrationSettings>? saveCalibration = null)
    {
        this.bridge = bridge; this.saveCalibration=saveCalibration; draft = bridge.Calibration;
        
        
        
        
        Background = Bg; Foreground = TextBg; FontSize = 13;
        var root = new DockPanel { Margin = new Thickness(8) };
        Content = root;
        var header = new StackPanel(); DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);
        header.Children.Add(new TextBlock { Text = "ANALOG STICK CALIBRATION", FontSize = 15, FontWeight = FontWeights.SemiBold });
        header.Children.Add(new TextBlock { Text = "White: physical input   •   Red: calibrated input before deadzones", Foreground = Muted, Margin = new Thickness(0,3,0,5) });
        var footer = new StackPanel { Margin = new Thickness(0,10,0,0) }; DockPanel.SetDock(footer,Dock.Bottom); root.Children.Add(footer);
        enabled.IsChecked = draft.Enabled; enabled.Foreground = TextBg; enabled.Margin = new Thickness(0,3,0,6);
        enabled.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(AppTheme.Markup("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="CheckBox">
          <Border Background="#202020" BorderBrush="#383838" BorderThickness="1" CornerRadius="8" Padding="10,6">
            <Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width="Auto"/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>
              <TextBlock Text="Stick Calibration" VerticalAlignment="Center" FontWeight="SemiBold"/>
              <TextBlock x:Name="state" Grid.Column="1" Text="OFF" Margin="0,0,10,0" VerticalAlignment="Center"/>
              <Border x:Name="track" Grid.Column="2" Width="42" Height="22" Background="#777777" CornerRadius="11" Padding="3"><Ellipse x:Name="knob" Width="16" Height="16" Fill="White" HorizontalAlignment="Left"/></Border>
            </Grid>
          </Border>
          <ControlTemplate.Triggers><Trigger Property="IsChecked" Value="True"><Setter TargetName="track" Property="Background" Value="#FF3333"/><Setter TargetName="knob" Property="HorizontalAlignment" Value="Right"/><Setter TargetName="state" Property="Text" Value="ON"/></Trigger><Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.45"/></Trigger></ControlTemplate.Triggers>
        </ControlTemplate>
        """));
        header.Children.Add(enabled);
        
        var actions = new UniformGrid { Columns = 3 }; footer.Children.Add(actions);
        Add(actions,start,"1. Sample center",Start); Add(actions,rotate,"2. Sample rotation",Rotate); Add(actions,finish,"3. Save & apply",Finish);
        var extras = new UniformGrid { Columns = 3 }; footer.Children.Add(extras);
        Add(extras,reset,"Reset selected stick",Reset); Add(extras,cancel,"Cancel capture",()=> { StopCapture(); info.Text="Capture cancelled."; }); Add(extras,test,"Start circularity test",ToggleTest);
        info.Margin = new Thickness(4,8,4,0); info.Foreground = Muted; footer.Children.Add(info);
        var plots = new UniformGrid { Columns = 2 }; root.Children.Add(plots);
        for(int i=0;i<2;i++) { int index=i; var card=(Border)views[i].Build(i==0?"LEFT STICK":"RIGHT STICK"); cards[i]=card; card.Focusable=true; card.ToolTip="Select this stick for calibration"; card.MouseLeftButtonUp+=(_,_)=>{if(capture==null&&!testing)Select(index);}; card.KeyDown+=(_,e)=>{if(capture==null&&!testing&&(e.Key==System.Windows.Input.Key.Enter||e.Key==System.Windows.Input.Key.Space)){Select(index);e.Handled=true;}}; plots.Children.Add(card); }
        enabled.Click += (_,_) => Safe(()=> { Commit(draft with { Enabled = enabled.IsChecked == true }); ClearTests(); });
        Select(0); Refresh();
        info.Text = "Select a stick and release it to sample its center, or start an independent circularity test.";
        timer.Tick += (_,_) => Draw(); timer.Start();
        
    }
    public void Dispose() { timer.Stop(); StopCapture(); }
    void Add(Panel panel, Button b, string label, Action action)
    {
        b.Content=label; b.Margin=new Thickness(3); b.Padding=new Thickness(8,5,8,5); b.Background=ControlBg; b.Foreground=TextBg; b.BorderBrush=Edge;
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(5));
        border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty,new Thickness(1));
        border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center); presenter.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
        border.AppendChild(presenter); template.VisualTree=border;
        var disabled = new Trigger { Property=IsEnabledProperty, Value=false }; disabled.Setters.Add(new Setter(OpacityProperty,0.4)); template.Triggers.Add(disabled);
        b.Template=template; b.Click+=(_,_)=>Safe(action); panel.Children.Add(b);
    }
    void Safe(Action action) { try { action(); } catch(Exception ex) { info.Text=ex.Message; enabled.IsChecked=draft.Enabled; Refresh(); } }
    void Select(int index) { selected=index; for(int i=0;i<2;i++){cards[i].BorderBrush=i==index?Accent:Edge; cards[i].BorderThickness=new Thickness(i==index?2:1); } }
    void Commit(CalibrationSettings next) { if(saveCalibration!=null)saveCalibration(next); else next.Save(); draft=next; bridge.Calibration=next; enabled.IsChecked=next.Enabled; }
    void Start()
    {
        if(!bridge.PhysicalConnected) throw new InvalidOperationException("Controller disconnected.");
        ClearTests(); capture=new CalibrationCapture(selected==1); bridge.Capture=capture; rotate.IsEnabled=true; finish.IsEnabled=false;
        info.Text="Keep the selected stick released for at least two seconds, then sample rotation."; Refresh();
    }
    void Rotate() { capture!.BeginRotation(); rotate.IsEnabled=false; finish.IsEnabled=true; info.Text="Rotate against the outer gate several times in both directions until all 36 sectors are covered."; Refresh(); }
    void Finish()
    {
        if(!bridge.PhysicalConnected) throw new InvalidOperationException("Controller disconnected.");
        var c=capture!.Finish(); var next=selected==1?draft with { Right=c,Enabled=true }:draft with { Left=c,Enabled=true };
        try { Commit(next); } finally { StopCapture(); }
        info.Text="Calibration saved. Start a new circularity test to verify the result.";
    }
    void Reset() { StopCapture(); Commit(selected==1?draft with { Right=null }:draft with { Left=null }); ClearTests(); info.Text="Selected stick reset."; }
    void StopCapture() { bridge.Capture=null; capture=null; rotate.IsEnabled=finish.IsEnabled=false; Refresh(); }
    void Refresh() { bool idle=capture==null; start.IsEnabled=reset.IsEnabled=enabled.IsEnabled=idle&&!testing; cancel.IsEnabled=!idle; test.IsEnabled=idle; test.Content=testing?"Finish circularity test":"Start circularity test"; }
    void ClearTests() { testing=false; foreach(var v in views)v.Clear(); Refresh(); }
    void ToggleTest()
    {
        if(testing) { testing=false; info.Text="Test finished. Results require 36/36 sectors for each trace."; }
        else { if(!bridge.PhysicalConnected)throw new InvalidOperationException("Controller disconnected."); ClearTests(); testing=true; info.Text="Rotate both sticks slowly along the outer gate. White and red traces are independent of saved calibration samples."; }
        Refresh();
    }
    void Draw()
    {
        if(!bridge.PhysicalConnected) { if(capture!=null)StopCapture(); if(testing){testing=false;Refresh();} info.Text="Controller disconnected."; return; }
        var s=bridge.Latest;
        for(int i=0;i<2;i++)
        {
            double x=i==0?s.X:s.RX,y=i==0?s.Y:s.RY; var c=i==0?draft.Left:draft.Right;
            var v=draft.Enabled&&c!=null?c.Apply(x,y):(x,y);
            views[i].Update(x,y,v.Item1,v.Item2,c,draft.Enabled,testing);
        }
        if(capture!=null) { var p=capture.Progress(); views[selected].Stats.Text += $"\nCenter reports: {p.count} | Sectors: {p.covered}/36"; }
    }
    sealed class StickView
    {
        readonly Canvas plot=new() { Width=300,Height=300,ClipToBounds=true };
        readonly Ellipse raw=new() { Width=7,Height=7,Fill=TextBg }, corrected=new() { Width=11,Height=11,Stroke=Accent,StrokeThickness=2 };
        readonly System.Windows.Shapes.Path rawTrace=new() { Stroke=TextBg,StrokeThickness=1.4 }, correctedTrace=new() { Stroke=Accent,StrokeThickness=1.5 };
        readonly double[] a=new double[36], b=new double[36];
        public readonly TextBlock Stats=new() { TextWrapping=TextWrapping.Wrap,Foreground=Muted,FontSize=12 };
        public UIElement Build(string title)
        {
            var dock=new DockPanel(); var heading=new TextBlock { Text=title,FontWeight=FontWeights.SemiBold,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,6) }; DockPanel.SetDock(heading,Dock.Top);dock.Children.Add(heading);
            DockPanel.SetDock(Stats,Dock.Bottom);dock.Children.Add(Stats);
            var circle=new Ellipse { Width=200,Height=200,Stroke=Muted,StrokeDashArray=new DoubleCollection {4,4} };Canvas.SetLeft(circle,50);Canvas.SetTop(circle,50);plot.Children.Add(circle);
            plot.Children.Add(new Line { X1=5,X2=295,Y1=150,Y2=150,Stroke=Edge });plot.Children.Add(new Line { X1=150,X2=150,Y1=5,Y2=295,Stroke=Edge });
            plot.Children.Add(rawTrace);plot.Children.Add(correctedTrace);plot.Children.Add(raw);plot.Children.Add(corrected);
            dock.Children.Add(new Viewbox { Child=plot,Stretch=Stretch.Uniform, MaxHeight=300 });
            return new Border { Background=PanelBg,BorderBrush=Edge,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Padding=new Thickness(8),Margin=new Thickness(3),Child=dock };
        }
        public void Clear() { Array.Clear(a);Array.Clear(b);rawTrace.Data=null;correctedTrace.Data=null; }
        static void Sample(double[] bins,double x,double y) { double r=Math.Sqrt(x*x+y*y); if(r<0.5)return; int i=(int)Math.Round(StickCalibration.Sector(x,y))%36; bins[i]=Math.Max(bins[i],r); }
        static string Result(double[] bins) { int n=0;double e=0;foreach(double r in bins)if(r>0){n++;e+=Math.Abs(r-1);}return n==36?$"{e/36:P2}":$"{n}/36"; }
        static Geometry Trace(double[] bins)
        {
            var g=new StreamGeometry();using(var ctx=g.Open())for(int i=0;i<36;i++){int j=(i+1)%36;if(bins[i]==0||bins[j]==0)continue;Point P(int k){double t=k*Math.PI/18;return new Point(150+100*bins[k]*Math.Cos(t),150+100*bins[k]*Math.Sin(t));}ctx.BeginFigure(P(i),false,false);ctx.LineTo(P(j),true,false);}g.Freeze();return g;
        }
        static void Place(Ellipse dot,double x,double y) { Canvas.SetLeft(dot,150+100*x-dot.Width/2);Canvas.SetTop(dot,150+100*y-dot.Height/2); }
        public void Update(double x,double y,double u,double v,StickCalibration? c,bool enabled,bool testing)
        {
            Place(raw,x,y);Place(corrected,u,v);
            if(testing){Sample(a,x,y);Sample(b,u,v);rawTrace.Data=Trace(a);correctedTrace.Data=Trace(b);}
            Stats.Text=$"Calibration: {(enabled&&c!=null?"ON":"OFF")} | Raw: {x:F3}, {y:F3}\nCorrected: {u:F3}, {v:F3}\nRadial error — raw: {Result(a)} | corrected: {Result(b)}";
        }
    }
}
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace StickLab;

public sealed class ResponseCurveWindow : UserControl, IDisposable
{
    const double W=480,H=300,X=48,Y=20;
    readonly Canvas graph=new(){Width=550,Height=365,Background=Brushes.Transparent};
    readonly TextBlock info=new(){Margin=new Thickness(4)};
    readonly TextBlock live=new(){Margin=new Thickness(4)};
    readonly double[] points={.25,.5,.75};
    readonly Tuning original;
    readonly Action<ResponseCurve?> preview;
    readonly Func<Bridge.Sample> sample;
    readonly bool right;
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(33)};
    ResponseCurve? curve;
    int drag=-1;
    readonly System.Collections.Generic.Dictionary<string,Button> presetButtons=new();
    string selectedPreset="Exponent";
    readonly TextBlock mode=new(){FontSize=12,FontWeight=FontWeights.SemiBold};
    static Border Card(UIElement child)=>new(){Child=child,Background=B("#181818"),BorderBrush=B("#383838"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(12),Margin=new Thickness(0,0,0,10)};
    static TextBlock Caption(string text)=>new(){Text=text,FontSize=11,FontWeight=FontWeights.SemiBold,Foreground=B("#AAAAAA"),Margin=new Thickness(0,0,0,6)};
    static Brush B(string hex)=>AppTheme.Brush(hex);
    readonly Brush accent=B("#FF3333"), muted=B("#AAAAAA");
    public ResponseCurveWindow(Tuning original,string stick,Action<ResponseCurve?> preview,Func<Bridge.Sample> sample,bool right, Action<bool> finish)
    {
        this.original=original;this.preview=preview;this.sample=sample;this.right=right;
        curve=original.CustomCurve;
        if(curve!=null){points[0]=curve.P25;points[1]=curve.P50;points[2]=curve.P75;}
         
        selectedPreset=curve==null?"Exponent":Matches(.25,.5,.75)?"Linear":Matches(.0625,.25,.5625)?"Precision":Matches(.5,Math.Sqrt(.5),Math.Sqrt(.75))?"Aggressive":"Custom";
        Background=B("#080808");Foreground=B("#F2F2F2");
        var root=new StackPanel{Margin=new Thickness(14)};Content=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        root.Children.Add(new TextBlock{Text="Response Curve",FontSize=23,FontWeight=FontWeights.SemiBold});
        root.Children.Add(new TextBlock{Text=stick+"  /  Fine-tune input response",Foreground=muted,FontSize=12,Margin=new Thickness(0,4,0,14)});
        var presetPanel=new StackPanel();presetPanel.Children.Add(Caption("CURVE PRESETS"));
        var presets=new Grid();for(int i=0;i<4;i++)presets.ColumnDefinitions.Add(new ColumnDefinition());for(int i=0;i<3;i++)presets.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});presetPanel.Children.Add(presets);
        void Preset(string title,string hint,Action action){var b=AppTheme.ActionButton(title,()=>{selectedPreset=title;action();Draw();});b.FontSize=12;b.Padding=new Thickness(5,9,5,9);b.Margin=new Thickness(3);b.ToolTip=hint;int index=presetButtons.Count;Grid.SetRow(b,index/2);Grid.SetColumn(b,index==4?1:(index%2)*2);Grid.SetColumnSpan(b,2);presetButtons.Add(title,b);presets.Children.Add(b);}
        Preset("Exponent","Use the configured exponent",()=>{curve=null;preview(null);});
        Preset("Linear","Equal input and output",()=>Set(.25,.5,.75));
        Preset("Precision","Finer control near the center",()=>Set(.0625,.25,.5625));
        Preset("Aggressive","Faster response near the center",()=>Set(.5,Math.Sqrt(.5),Math.Sqrt(.75)));
        Preset("Custom","Edit the three control points",()=>{if(curve==null)Set(Math.Pow(.25,original.Curve),Math.Pow(.5,original.Curve),Math.Pow(.75,original.Curve));});
        root.Children.Add(Card(presetPanel));
        var plot=new StackPanel();var header=new DockPanel();mode.Foreground=accent;DockPanel.SetDock(mode,Dock.Right);header.Children.Add(mode);header.Children.Add(Caption("CURVE PREVIEW"));plot.Children.Add(header);
        plot.Children.Add(new Viewbox{Child=graph,Stretch=Stretch.Uniform,MaxHeight=365});
        info.FontSize=12;info.TextWrapping=TextWrapping.Wrap;plot.Children.Add(info);
        plot.Children.Add(new TextBlock{Text="Drag the three handles vertically to customize the curve.",TextWrapping=TextWrapping.Wrap,Foreground=muted,FontSize=12,Margin=new Thickness(4)});
        root.Children.Add(Card(plot));
        var monitor=new StackPanel();monitor.Children.Add(Caption("LIVE INPUT"));live.FontSize=12;live.TextWrapping=TextWrapping.Wrap;monitor.Children.Add(live);root.Children.Add(Card(monitor));
        var actions=new StackPanel();var reset=AppTheme.ActionButton("Reset to linear",()=>{selectedPreset="Linear";Set(.25,.5,.75);});reset.Margin=new Thickness(0,0,0,6);actions.Children.Add(reset);
        var buttons=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};buttons.Children.Add(AppTheme.ActionButton("Cancel",()=>finish(false)));buttons.Children.Add(AppTheme.ActionButton("Apply",()=>finish(true),true));actions.Children.Add(buttons);root.Children.Add(actions);
        graph.MouseLeftButtonDown+=(_,e)=>{if(curve==null)return;var p=e.GetPosition(graph);int i=(int)Math.Round((p.X-X)/W*4)-1;if(i<0||i>2||Math.Abs(p.X-(X+W*(i+1)/4))>22||Math.Abs(p.Y-(Y+H*(1-points[i])))>22)return;drag=i;graph.CaptureMouse();Move(p.Y);};
        graph.MouseMove+=(_,e)=>{if(drag>=0&&e.LeftButton==MouseButtonState.Pressed)Move(e.GetPosition(graph).Y);};
        graph.MouseLeftButtonUp+=(_,_)=>{drag=-1;graph.ReleaseMouseCapture();};
        graph.LostMouseCapture+=(_,_)=>drag=-1;
        timer.Tick+=(_,_)=>UpdateLive();timer.Start();Draw();
    }
    public void Dispose() { timer.Stop(); if (graph.IsMouseCaptured) graph.ReleaseMouseCapture(); }
    bool Matches(double a,double b,double c)=>Math.Abs(points[0]-a)<.00001&&Math.Abs(points[1]-b)<.00001&&Math.Abs(points[2]-c)<.00001;
    void Move(double y){selectedPreset="Custom";points[drag]=Math.Clamp(Math.Round((1-(y-Y)/H)*1000)/1000,drag==0?0:points[drag-1],drag==2?1:points[drag+1]);Set(points[0],points[1],points[2]);}
    void Set(double a,double b,double c){curve=new ResponseCurve(a,b,c);points[0]=a;points[1]=b;points[2]=c;preview(curve);Draw();}
    double Eval(double x)=>curve?.Evaluate(x)??Math.Pow(x,original.Curve);
    void Line(double x1,double y1,double x2,double y2,Brush brush,bool dashed=false){var l=new Line{X1=x1,Y1=y1,X2=x2,Y2=y2,Stroke=brush,StrokeThickness=1,IsHitTestVisible=false};if(dashed)l.StrokeDashArray=new DoubleCollection{4,4};graph.Children.Add(l);}
    void Label(string text,double x,double y){var t=new TextBlock{Text=text,Foreground=muted,FontSize=11,IsHitTestVisible=false};Canvas.SetLeft(t,x);Canvas.SetTop(t,y);graph.Children.Add(t);}
    void Draw(){mode.Text=selectedPreset;foreach(var p in presetButtons)p.Value.Background=B(p.Key==selectedPreset?"#681818":"#202020");graph.Children.Clear();for(int i=0;i<=4;i++){double f=i/4.0;Line(X+W*f,Y,X+W*f,Y+H,B("#383838"));Line(X,Y+H*f,X+W,Y+H*f,B("#383838"));Label($"{i*25}%",X+W*f-12,Y+H+5);Label($"{100-i*25}%",3,Y+H*f-7);}Line(X,Y+H,X+W,Y,muted,true);var path=new Polyline{Stroke=accent,StrokeThickness=2.5,IsHitTestVisible=false};for(int i=0;i<=256;i++){double x=i/256.0;path.Points.Add(new Point(X+W*x,Y+H*(1-Eval(x))));}graph.Children.Add(path);if(curve!=null)for(int i=0;i<3;i++){var dot=new Ellipse{Width=12,Height=12,Fill=B("#080808"),Stroke=accent,StrokeThickness=2,IsHitTestVisible=false};Canvas.SetLeft(dot,X+W*(i+1)/4-6);Canvas.SetTop(dot,Y+H*(1-points[i])-6);graph.Children.Add(dot);}Label("INPUT MAGNITUDE",X+W/2-55,Y+H+24);info.Text=curve==null?$"Exponent: {original.Curve:F3}":$"25% → {points[0]:P1}     50% → {points[1]:P1}     75% → {points[2]:P1}";}
    void UpdateLive(){var s=sample();double x=right?s.RX:s.X,y=right?s.RY:s.Y,ox=right?s.ORX:s.OX,oy=right?s.ORY:s.OY;double Mag(double a,double b)=>original.OuterShape=="Circular"?Math.Sqrt(a*a+b*b):Math.Max(Math.Abs(a),Math.Abs(b));live.Text=$"Live raw: {Mag(x,y):P1}   |   Final output: {Mag(ox,oy):P1}";}
}
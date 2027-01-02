using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace StickLab;

public sealed class TriggerCurveWindow : Window
{
    const double X=45,Y=15,W=460,H=230;
    readonly Canvas graph=new(){Width=540,Height=280,Background=Brushes.Transparent};
    readonly TextBlock live=new(), exponentLabel=new();
    readonly Slider exponent=new(){Minimum=.25,Maximum=3,TickFrequency=.05,IsSnapToTickEnabled=true};
    readonly Button[] presets=new Button[4];
    readonly Brush accent,muted,border,selected,control;
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(33)};
    readonly Func<TriggerSample> sample;
    readonly int index;
    readonly Ellipse marker=new(){Width=10,Height=10,IsHitTestVisible=false};
    int drag=-1;
    bool loading;
    public TriggerTuning Result {get;private set;}
    public TriggerCurveWindow(TriggerTuning original,int index,Func<TriggerSample> sample,Brush text,Brush muted,Brush accent,Brush panel,Brush border,Brush selected,Brush control)
    {
        Result=original;this.index=index;this.sample=sample;this.accent=accent;this.muted=muted;this.border=border;this.selected=selected;this.control=control;
        Title="Trigger Response Curve — "+(index==0?"L2 / LT":"R2 / RT"); Width=650;Height=660;MaxHeight=SystemParameters.WorkArea.Height;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;Background=panel;Foreground=text;
        var root=new StackPanel{Margin=new Thickness(18)};Content=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        root.Children.Add(new TextBlock{Text=Title,FontSize=22,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,12)});
        Button ButtonFor(string title,Action action){var b=new Button{Content=title,Foreground=text,Background=control,BorderBrush=border,Padding=new Thickness(8,7,8,7),Margin=new Thickness(3)};b.Click+=(_,__)=>action();return b;}
        var row=new UniformGrid{Columns=4};root.Children.Add(row);
        string[] names={"Linear","Precision","Aggressive","Custom"};double[] exps={1,2,.5};
        for(int i=0;i<4;i++){int k=i;presets[i]=ButtonFor(names[i],()=>{if(k<3)Result=Result with{Exponent=exps[k]==1?null:exps[k],CustomCurve=null};else if(Result.CustomCurve==null)Result=Result with{CustomCurve=new ResponseCurve(Result.EvaluateCurve(.25),Result.EvaluateCurve(.5),Result.EvaluateCurve(.75))};Draw();});row.Children.Add(presets[i]);}
        root.Children.Add(exponentLabel);root.Children.Add(exponent);
        exponent.ValueChanged+=(_,__)=>{if(loading)return;Result=Result with{Exponent=exponent.Value==1?null:exponent.Value,CustomCurve=null};Draw();};
        root.Children.Add(new Viewbox{Child=graph,Stretch=Stretch.Uniform,MaxHeight=300});
        root.Children.Add(new TextBlock{Text="Select Custom and drag the three handles vertically. Preview uses the current deadzones and sensitivity.",Foreground=muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,8)});
        live.Margin=new Thickness(0,4,0,8);root.Children.Add(live);
        root.Children.Add(ButtonFor("Reset Curve",()=>{Result=Result with{Exponent=null,CustomCurve=null};Draw();}));
        var actions=new UniformGrid{Columns=2};root.Children.Add(actions);var cancel=ButtonFor("Cancel",()=>DialogResult=false);cancel.IsCancel=true;actions.Children.Add(cancel);var apply=ButtonFor("Apply",()=>DialogResult=true);apply.IsDefault=true;actions.Children.Add(apply);
        graph.MouseLeftButtonDown+=(_,e)=>{var c=Result.CustomCurve;if(c==null)return;var p=e.GetPosition(graph);int i=(int)Math.Round((p.X-X)/W*4)-1;if(i<0||i>2)return;double v=i==0?c.P25:i==1?c.P50:c.P75;if(Math.Abs(p.X-X-W*(i+1)/4)>20||Math.Abs(p.Y-Y-H*(1-v))>20)return;drag=i;graph.CaptureMouse();Move(p.Y);};
        graph.MouseMove+=(_,e)=>{if(drag>=0&&e.LeftButton==MouseButtonState.Pressed)Move(e.GetPosition(graph).Y);};
        graph.MouseLeftButtonUp+=(_,__)=>{drag=-1;graph.ReleaseMouseCapture();};graph.LostMouseCapture+=(_,__)=>drag=-1;
        timer.Tick+=(_,__)=>UpdateLive();Closed+=(_,__)=>{timer.Stop();if(graph.IsMouseCaptured)graph.ReleaseMouseCapture();};Draw();timer.Start();
    }
    void Move(double y){var c=Result.CustomCurve;if(c==null||drag<0)return;double v=Math.Round(Math.Clamp(1-(y-Y)/H,0,1),3);Result=Result with{CustomCurve=drag==0?new ResponseCurve(Math.Min(v,c.P50),c.P50,c.P75):drag==1?new ResponseCurve(c.P25,Math.Clamp(v,c.P25,c.P75),c.P75):new ResponseCurve(c.P25,c.P50,Math.Max(v,c.P50))};Draw();}
    void Line(double x1,double y1,double x2,double y2,Brush brush,bool dashed=false){var l=new Line{X1=x1,Y1=y1,X2=x2,Y2=y2,Stroke=brush,StrokeThickness=1,IsHitTestVisible=false};if(dashed)l.StrokeDashArray=new DoubleCollection{4,4};graph.Children.Add(l);}
    void Label(string value,double x,double y){var t=new TextBlock{Text=value,Foreground=muted,FontSize=11,IsHitTestVisible=false};Canvas.SetLeft(t,x);Canvas.SetTop(t,y);graph.Children.Add(t);}
    void Draw(){loading=true;exponent.Value=Result.EffectiveExponent;exponentLabel.Text=Result.CustomCurve==null?$"Exponent: {Result.EffectiveExponent:F2}":"Custom curve · move exponent to switch modes";loading=false;int active=Result.CustomCurve!=null?3:Result.EffectiveExponent==1?0:Result.EffectiveExponent==2?1:Result.EffectiveExponent==.5?2:-1;for(int i=0;i<4;i++){presets[i].Background=i==active?selected:control;presets[i].BorderBrush=i==active?accent:border;}
        graph.Children.Clear();for(int i=0;i<=4;i++){double f=i/4.0;Line(X+W*f,Y,X+W*f,Y+H,border);Line(X,Y+H*f,X+W,Y+H*f,border);Label($"{i*25}%",X+W*f-12,Y+H+5);Label($"{100-i*25}%",3,Y+H*f-7);}Line(X,Y+H,X+W,Y,muted,true);
        var path=new Polyline{Stroke=accent,StrokeThickness=2.5,IsHitTestVisible=false};for(int i=0;i<=256;i++){double x=i/256.0;path.Points.Add(new Point(X+W*x,Y+H*(1-Result.EvaluateCurve(x))));}graph.Children.Add(path);
        if(Result.CustomCurve is {} c){double[] points={c.P25,c.P50,c.P75};for(int i=0;i<3;i++){var dot=new Ellipse{Width=13,Height=13,Fill=control,Stroke=accent,StrokeThickness=2,IsHitTestVisible=false};Canvas.SetLeft(dot,X+W*(i+1)/4-6.5);Canvas.SetTop(dot,Y+H*(1-points[i])-6.5);graph.Children.Add(dot);}}
        marker.Fill=accent;marker.Stroke=Brushes.White;graph.Children.Add(marker);UpdateLive();}
    void UpdateLive(){var s=sample();marker.Visibility=s.Available?Visibility.Visible:Visibility.Hidden;if(!s.Available){live.Text="Trigger input unavailable";return;}byte raw=index==0?s.Left:s.Right;double x=Result.BeforeCurve(raw/255.0),y=Result.EvaluateCurve(x);Canvas.SetLeft(marker,X+W*x-5);Canvas.SetTop(marker,Y+H*(1-y)-5);live.Text=$"Physical: {raw/255.0:P1}   |   Curve input: {x:P1}   |   Preview output: {Result.Apply(raw)/255.0:P1}";}
}

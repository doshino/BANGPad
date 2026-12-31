using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace StickLab;

public sealed class ResponseCurveWindow : Window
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
    static Brush B(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    readonly Brush accent=B("#FF963E"), muted=B("#91A5B6");
    public ResponseCurveWindow(Tuning original,string stick,Action<ResponseCurve?> preview,Func<Bridge.Sample> sample,bool right)
    {
        this.original=original;this.preview=preview;this.sample=sample;this.right=right;
        curve=original.CustomCurve;
        if(curve!=null){points[0]=curve.P25;points[1]=curve.P50;points[2]=curve.P75;}
        Title="StickLab X - Response Curve | "+stick; Width=650;Height=650;MinWidth=570;MinHeight=580;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=B("#0C131B");Foreground=B("#E7EEF5");
        var root=new StackPanel{Margin=new Thickness(18)};Content=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        root.Children.Add(new TextBlock{Text="RESPONSE CURVE — "+stick,FontSize=21,FontWeight=FontWeights.SemiBold});
        var presets=new WrapPanel{Margin=new Thickness(0,8,0,8)};root.Children.Add(presets);
        void Add(Panel panel,string title,Action action){var b=new Button{Content=title,Background=B("#1C2C39"),Foreground=Foreground,Padding=new Thickness(10,7,10,7),Margin=new Thickness(3)};b.Click+=(_,_)=>action();panel.Children.Add(b);}
        Add(presets,"Exponent",()=>{curve=null;preview(null);Draw();});
        Add(presets,"Linear",()=>Set(.25,.5,.75));
        Add(presets,"Precision",()=>Set(.0625,.25,.5625));
        Add(presets,"Aggressive",()=>Set(.5,Math.Sqrt(.5),Math.Sqrt(.75)));
        Add(presets,"Custom",()=>{if(curve==null)Set(Math.Pow(.25,original.Curve),Math.Pow(.5,original.Curve),Math.Pow(.75,original.Curve));});
        root.Children.Add(new Viewbox{Child=graph,Stretch=Stretch.Uniform,MaxHeight=365});
        root.Children.Add(info);root.Children.Add(live);
        root.Children.Add(new TextBlock{Text="Drag the three orange points vertically. The curve preserves direction and uses the selected outer shape's magnitude.",TextWrapping=TextWrapping.Wrap,Foreground=muted,Margin=new Thickness(4)});
        var actions=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};root.Children.Add(actions);
        Add(actions,"Reset to linear",()=>Set(.25,.5,.75));
        Add(actions,"Cancel",()=>{DialogResult=false;});
        Add(actions,"Apply",()=>{DialogResult=true;});
        graph.MouseLeftButtonDown+=(_,e)=>{if(curve==null)return;var p=e.GetPosition(graph);int i=(int)Math.Round((p.X-X)/W*4)-1;if(i<0||i>2||Math.Abs(p.X-(X+W*(i+1)/4))>22||Math.Abs(p.Y-(Y+H*(1-points[i])))>22)return;drag=i;graph.CaptureMouse();Move(p.Y);};
        graph.MouseMove+=(_,e)=>{if(drag>=0&&e.LeftButton==MouseButtonState.Pressed)Move(e.GetPosition(graph).Y);};
        graph.MouseLeftButtonUp+=(_,_)=>{drag=-1;graph.ReleaseMouseCapture();};
        graph.LostMouseCapture+=(_,_)=>drag=-1;
        timer.Tick+=(_,_)=>UpdateLive();Closed+=(_,_)=>timer.Stop();timer.Start();Draw();
    }
    void Move(double y){points[drag]=Math.Clamp(Math.Round((1-(y-Y)/H)*1000)/1000,drag==0?0:points[drag-1],drag==2?1:points[drag+1]);Set(points[0],points[1],points[2]);}
    void Set(double a,double b,double c){curve=new ResponseCurve(a,b,c);points[0]=a;points[1]=b;points[2]=c;preview(curve);Draw();}
    double Eval(double x)=>curve?.Evaluate(x)??Math.Pow(x,original.Curve);
    void Line(double x1,double y1,double x2,double y2,Brush brush,bool dashed=false){var l=new Line{X1=x1,Y1=y1,X2=x2,Y2=y2,Stroke=brush,StrokeThickness=1,IsHitTestVisible=false};if(dashed)l.StrokeDashArray=new DoubleCollection{4,4};graph.Children.Add(l);}
    void Label(string text,double x,double y){var t=new TextBlock{Text=text,Foreground=muted,FontSize=11,IsHitTestVisible=false};Canvas.SetLeft(t,x);Canvas.SetTop(t,y);graph.Children.Add(t);}
    void Draw(){graph.Children.Clear();for(int i=0;i<=4;i++){double f=i/4.0;Line(X+W*f,Y,X+W*f,Y+H,B("#304352"));Line(X,Y+H*f,X+W,Y+H*f,B("#304352"));Label($"{i*25}%",X+W*f-12,Y+H+5);Label($"{100-i*25}%",3,Y+H*f-7);}Line(X,Y+H,X+W,Y,muted,true);var path=new Polyline{Stroke=accent,StrokeThickness=2.5,IsHitTestVisible=false};for(int i=0;i<=256;i++){double x=i/256.0;path.Points.Add(new Point(X+W*x,Y+H*(1-Eval(x))));}graph.Children.Add(path);if(curve!=null)for(int i=0;i<3;i++){var dot=new Ellipse{Width=12,Height=12,Fill=B("#0C131B"),Stroke=accent,StrokeThickness=2,IsHitTestVisible=false};Canvas.SetLeft(dot,X+W*(i+1)/4-6);Canvas.SetTop(dot,Y+H*(1-points[i])-6);graph.Children.Add(dot);}Label("INPUT MAGNITUDE",X+W/2-55,Y+H+24);info.Text=curve==null?$"Exponent: {original.Curve:F3}":$"25% → {points[0]:P1}     50% → {points[1]:P1}     75% → {points[2]:P1}";}
    void UpdateLive(){var s=sample();double x=right?s.RX:s.X,y=right?s.RY:s.Y,ox=right?s.ORX:s.OX,oy=right?s.ORY:s.OY;double Mag(double a,double b)=>original.OuterShape=="Circular"?Math.Sqrt(a*a+b*b):Math.Max(Math.Abs(a),Math.Abs(b));live.Text=$"Live raw: {Mag(x,y):P1}   |   Final output: {Mag(ox,oy):P1}";}
}
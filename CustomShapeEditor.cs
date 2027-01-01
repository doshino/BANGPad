using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
namespace StickLab;
public sealed class CustomShapeEditor : StackPanel
{
    const double C=180, R=116;
    readonly Canvas graph=new(){Width=360,Height=360,Background=Brushes.Transparent,ClipToBounds=true};
    readonly TextBox[] fields=new TextBox[8];
    readonly Button[] presets=new Button[5];
    readonly string[] names={"Circle","Square","Octagon","Diamond","Cross"};
    readonly TextBlock status=T("",13,true);
    readonly Action<CustomShape> preview; readonly Action apply;
    double[] radii; string preset; int drag=-1; bool symmetric;
    static Brush B(string hex)=>AppTheme.Brush(hex);
    static TextBlock T(string text,double size=14,bool bold=false,string color="#EEEEEE")=>new(){Text=text,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Foreground=B(color),VerticalAlignment=VerticalAlignment.Center};
    static Border Card(UIElement child)=>new(){Child=child,Background=B("#191919"),BorderBrush=B("#383838"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(14)};
    public CustomShapeEditor(CustomShape initial,Action<CustomShape> preview,Action apply)
    {
        this.preview=preview;this.apply=apply;radii=initial.Radii;preset=initial.Preset;Margin=new Thickness(18);
        var header=new DockPanel{Margin=new Thickness(0,0,0,14)};var logo=AppTheme.Logo(42);DockPanel.SetDock(logo,Dock.Left);logo.Margin=new Thickness(0,0,12,0);header.Children.Add(logo);
        var intro=new StackPanel();intro.Children.Add(T("Shape Studio",25,true));intro.Children.Add(T("Customize the outer boundary of your analog stick.",13,false,"#AAAAAA"));header.Children.Add(intro);Children.Add(header);
        var layout=new Grid();layout.ColumnDefinitions.Add(new(){Width=new GridLength(1.25,GridUnitType.Star)});layout.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});Children.Add(layout);
        var left=new StackPanel();var top=new DockPanel();DockPanel.SetDock(status,Dock.Right);top.Children.Add(status);top.Children.Add(T("BOUNDARY PREVIEW",12,true,"#AAAAAA"));left.Children.Add(top);
        left.Children.Add(new Viewbox{Child=graph,Stretch=Stretch.Uniform,MaxHeight=360,Margin=new Thickness(0,8,0,4)});var hint=T("Drag any handle to adjust its radius.",12,false,"#AAAAAA");hint.HorizontalAlignment=HorizontalAlignment.Center;left.Children.Add(hint);layout.Children.Add(Card(left));
        var controls=new StackPanel();controls.Children.Add(T("DIRECTIONAL RADII",12,true,"#AAAAAA"));
        var sym=AppTheme.ActionButton("Symmetric editing: OFF",()=>{});sym.Margin=new Thickness(0,8,0,8);sym.Click+=(_,_)=>{symmetric=!symmetric;sym.Content="Symmetric editing: "+(symmetric?"ON":"OFF");sym.Background=B(symmetric?"#681818":"#202020");};controls.Children.Add(sym);
        string[] directions={"Up","Upper right","Right","Lower right","Down","Lower left","Left","Upper left"};
        for(int i=0;i<8;i++){int j=i;var row=new DockPanel{Margin=new Thickness(0,3,0,3)};var field=new TextBox{Width=76,Height=29,FontSize=15,TextAlignment=TextAlignment.Center,Foreground=B("#EEEEEE"),Text=radii[i].ToString("F3",CultureInfo.InvariantCulture)};AppTheme.StyleInput(field);field.Padding=new Thickness(4,1,4,1);fields[i]=field;DockPanel.SetDock(field,Dock.Right);row.Children.Add(field);row.Children.Add(T(directions[i]));controls.Children.Add(row);field.LostKeyboardFocus+=(_,_)=>Commit(j);field.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Commit(j);e.Handled=true;}};}
        var right=Card(controls);right.Margin=new Thickness(12,0,0,0);Grid.SetColumn(right,1);layout.Children.Add(right);
        var presetPanel=new StackPanel();presetPanel.Children.Add(T("SHAPE PRESETS",12,true,"#AAAAAA"));var choices=new System.Windows.Controls.Primitives.UniformGrid{Columns=5,Margin=new Thickness(0,6,0,0)};presetPanel.Children.Add(choices);
        for(int i=0;i<names.Length;i++){string n=names[i];var b=AppTheme.ActionButton(n,()=>SelectPreset(n));presets[i]=b;b.Margin=new Thickness(3);b.Padding=new Thickness(5,8,5,8);choices.Children.Add(b);}var presetCard=Card(presetPanel);presetCard.Margin=new Thickness(0,12,0,0);Children.Add(presetCard);
        var actions=new DockPanel{Margin=new Thickness(0,12,0,0)};var reset=AppTheme.ActionButton("Reset",()=>SelectPreset("Circle"));DockPanel.SetDock(reset,Dock.Left);actions.Children.Add(reset);var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};buttons.Children.Add(AppTheme.ActionButton("Cancel",()=>Window.GetWindow(this)?.Close()));buttons.Children.Add(AppTheme.ActionButton("Apply shape",()=>{apply();Window.GetWindow(this)?.Close();},true));actions.Children.Add(buttons);Children.Add(actions);
        graph.MouseLeftButtonDown+=(_,e)=>{var p=e.GetPosition(graph);double a=Math.Atan2(p.X-C,C-p.Y);drag=((int)Math.Round(a*4/Math.PI)+8)%8;graph.CaptureMouse();Move(p);};
        graph.MouseMove+=(_,e)=>{if(drag>=0&&e.LeftButton==MouseButtonState.Pressed)Move(e.GetPosition(graph));};graph.MouseLeftButtonUp+=(_,_)=>{drag=-1;graph.ReleaseMouseCapture();};graph.LostMouseCapture+=(_,_)=>drag=-1;Refresh();
    }
    void SelectPreset(string n){preset=n;double diagonal=n switch{"Square"=>Math.Sqrt(2),"Diamond"=>Math.Sqrt(.5),"Cross"=>.4,_=>1};radii=new[]{1,diagonal,1,diagonal,1,diagonal,1,diagonal};Refresh();}
    void Commit(int i){if(double.TryParse(fields[i].Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double v)&&double.IsFinite(v)){v=Math.Clamp(v,.1,Math.Sqrt(2));if(Math.Abs(v-radii[i])>.00051)Set(i,v);}fields[i].Text=radii[i].ToString("F3",CultureInfo.InvariantCulture);}
    void Move(Point p)=>Set(drag,Math.Clamp(Math.Sqrt(Math.Pow(p.X-C,2)+Math.Pow(p.Y-C,2))/R,.1,Math.Sqrt(2)));
    void Set(int i,double v){preset="Custom";for(int j=0;j<8;j++)if(j==i||(symmetric&&j%2==i%2))radii[j]=v;Refresh();}
    void LineAt(double x,double y,double x2,double y2){graph.Children.Add(new Line{X1=x,Y1=y,X2=x2,Y2=y2,Stroke=B("#383838"),StrokeThickness=1,IsHitTestVisible=false});}
    void Refresh(){var shape=new CustomShape(radii,preset);graph.Children.Clear();status.Text=preset;status.Foreground=B("#FF3333");for(int i=0;i<5;i++)presets[i].Background=B(names[i]==preset?"#681818":"#202020");
        for(int i=1;i<=4;i++){double radius=R*i/4;var circle=new Ellipse{Width=2*radius,Height=2*radius,Stroke=B(i==4?"#777777":"#383838"),StrokeDashArray=i==4?new DoubleCollection{4,4}:null,IsHitTestVisible=false};Canvas.SetLeft(circle,C-radius);Canvas.SetTop(circle,C-radius);graph.Children.Add(circle);}
        for(int i=0;i<8;i++){double a=i*Math.PI/4;LineAt(C,C,C+R*Math.Sqrt(2)*Math.Sin(a),C-R*Math.Sqrt(2)*Math.Cos(a));}
        var poly=new Polygon{Stroke=B("#FF3333"),StrokeThickness=2.5,Fill=B("#23FF3333"),IsHitTestVisible=false};for(int i=0;i<256;i++){double a=i*Math.PI/128,v=shape.Radius(a)*R;poly.Points.Add(new Point(C+v*Math.Sin(a),C-v*Math.Cos(a)));}graph.Children.Add(poly);
        for(int i=0;i<8;i++){double a=i*Math.PI/4,v=shape.Radius(a)*R;var dot=new Ellipse{Width=12,Height=12,Fill=B("#F2F2F2"),Stroke=B("#FF3333"),StrokeThickness=2,IsHitTestVisible=false};Canvas.SetLeft(dot,C-6+v*Math.Sin(a));Canvas.SetTop(dot,C-6-v*Math.Cos(a));graph.Children.Add(dot);fields[i].Text=radii[i].ToString("F3",CultureInfo.InvariantCulture);}preview(shape);}
}
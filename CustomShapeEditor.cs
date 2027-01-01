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
    readonly Canvas graph=new(){Width=300,Height=300,Background=new SolidColorBrush(Color.FromRgb(22,22,22))};
    readonly TextBox[] fields=new TextBox[8];
    readonly CheckBox symmetry=new(){Content="Symmetric editing",Foreground=Brushes.White};
    readonly Action<CustomShape> preview; readonly Action apply;
    double[] radii; string preset; int drag=-1;
    static readonly Brush Red=new SolidColorBrush(Color.FromRgb(255,51,51));
    public CustomShapeEditor(CustomShape initial,Action<CustomShape> preview,Action apply)
    {
        this.preview=preview;this.apply=apply;radii=initial.Radii;preset=initial.Preset;Margin=new Thickness(20);
        Children.Add(new TextBlock{Text="CUSTOM OUTER SHAPE",FontSize=22,Foreground=Brushes.White,Margin=new Thickness(0,0,0,12)});
        var layout=new Grid();layout.ColumnDefinitions.Add(new ColumnDefinition());layout.ColumnDefinitions.Add(new ColumnDefinition());Children.Add(layout);layout.Children.Add(graph);
        var controls=new StackPanel{Margin=new Thickness(12,0,0,0)};Grid.SetColumn(controls,1);layout.Children.Add(controls);controls.Children.Add(symmetry);
        string[] names={"Up","Upper Right","Right","Lower Right","Down","Lower Left","Left","Upper Left"};
        for(int i=0;i<8;i++){int j=i;var row=new DockPanel{Margin=new Thickness(0,4,0,4)};var field=new TextBox{Width=75,Text=radii[i].ToString("F3",CultureInfo.InvariantCulture),Background=new SolidColorBrush(Color.FromRgb(40,40,40)),Foreground=Brushes.White};fields[i]=field;DockPanel.SetDock(field,Dock.Right);row.Children.Add(field);row.Children.Add(new TextBlock{Text=names[i],Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center});controls.Children.Add(row);field.LostKeyboardFocus+=(_,_)=>Commit(j);field.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Commit(j);e.Handled=true;}else if(e.Key==Key.Escape){field.Text=radii[j].ToString("F3",CultureInfo.InvariantCulture);e.Handled=true;}};}
        var buttons=new WrapPanel{Margin=new Thickness(0,12,0,12)};Children.Add(buttons);
        foreach(string name in new[]{"Circle","Square","Octagon","Diamond","Cross","Reset"}){string n=name;Add(buttons,n,()=>{preset=n=="Reset"?"Circle":n;double diagonal=preset switch{"Square"=>Math.Sqrt(2),"Diamond"=>Math.Sqrt(.5),"Cross"=>.4,_=>1};radii=new[]{1,diagonal,1,diagonal,1,diagonal,1,diagonal};Refresh();});}
        var actions=new WrapPanel();Children.Add(actions);Add(actions,"Apply",()=>{apply();Window.GetWindow(this)?.Close();});Add(actions,"Cancel",()=>Window.GetWindow(this)?.Close());
        graph.MouseLeftButtonDown+=(_,e)=>{var p=e.GetPosition(graph);double a=Math.Atan2(p.X-150,150-p.Y);drag=((int)Math.Round(a*4/Math.PI)+8)%8;graph.CaptureMouse();Move(p);};
        graph.MouseMove+=(_,e)=>{if(drag>=0&&e.LeftButton==MouseButtonState.Pressed)Move(e.GetPosition(graph));};graph.MouseLeftButtonUp+=(_,_)=>{drag=-1;graph.ReleaseMouseCapture();};graph.LostMouseCapture+=(_,_)=>drag=-1;
        Refresh();
    }
    void Add(Panel panel,string name,Action action){var b=new Button{Content=name,Padding=new Thickness(12,8,12,8),Margin=new Thickness(3)};b.Click+=(_,_)=>action();panel.Children.Add(b);}
    void Commit(int i){if(double.TryParse(fields[i].Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double v)&&double.IsFinite(v)){v=Math.Clamp(v,.1,Math.Sqrt(2));if(Math.Abs(v-radii[i])>.00051)Set(i,v);}fields[i].Text=radii[i].ToString("F3",CultureInfo.InvariantCulture);}
    void Move(Point p)=>Set(drag,Math.Clamp(Math.Sqrt(Math.Pow(p.X-150,2)+Math.Pow(p.Y-150,2))/100,.1,Math.Sqrt(2)));
    void Set(int i,double v){preset="Custom";for(int j=0;j<8;j++)if(j==i||(symmetry.IsChecked==true&&j%2==i%2))radii[j]=v;Refresh();}
    void Refresh(){var shape=new CustomShape(radii,preset);graph.Children.Clear();for(int i=1;i<=2;i++){var circle=new Ellipse{Width=i*100,Height=i*100,Stroke=Brushes.DimGray};Canvas.SetLeft(circle,150-i*50);Canvas.SetTop(circle,150-i*50);graph.Children.Add(circle);}var poly=new Polygon{Stroke=Red,StrokeThickness=2,Fill=new SolidColorBrush(Color.FromArgb(35,255,51,51))};for(int i=0;i<256;i++){double a=i*Math.PI/128,v=shape.Radius(a)*100;poly.Points.Add(new Point(150+v*Math.Sin(a),150-v*Math.Cos(a)));}graph.Children.Add(poly);for(int i=0;i<8;i++){double a=i*Math.PI/4,v=shape.Radius(a)*100;var dot=new Ellipse{Width=10,Height=10,Fill=Brushes.White,Stroke=Red};Canvas.SetLeft(dot,145+v*Math.Sin(a));Canvas.SetTop(dot,145-v*Math.Cos(a));graph.Children.Add(dot);fields[i].Text=radii[i].ToString("F3",CultureInfo.InvariantCulture);}preview(shape);}
}
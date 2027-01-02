using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace StickLab;
public sealed class ButtonMappingPage : ScrollViewer, IDisposable
{
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(33)};
    readonly Func<Bridge> getBridge;
    readonly Func<string> getModel;
    readonly Brush text,muted,accent,panel,border,control;
    readonly Brush green=new SolidColorBrush(Color.FromRgb(92,210,115));
    readonly Brush cyan=new SolidColorBrush(Color.FromRgb(38,190,215));
    readonly Brush amber=new SolidColorBrush(Color.FromRgb(235,174,65));
    readonly Canvas drawing=new(){Width=500,Height=350};
    readonly UniformGrid tiles=new(){Columns=3};
    readonly TextBlock status,modelTitle;
    readonly WrapPanel controllerPicker=new();
    readonly Func<(string Path,string Model,bool Selected)[]> getControllers;
    readonly Action<string> selectController;
    readonly Func<bool> canSelect;
    string pickerKey="\0";
    readonly Dictionary<PadButton,(Border Card,TextBlock Label)> cards=new();
    readonly Dictionary<PadButton,Shape> shapes=new();
    readonly Dictionary<PadButton,string> names=new();
    readonly List<(Ellipse Dot,double X,double Y)> sticks=new();
    readonly ProgressBar[] axes=new ProgressBar[6];
    readonly TextBlock[] values=new TextBlock[6];
    ControllerArtwork? artwork;
    string currentModel="\0";
    Bridge? previousBridge;
    PadButton selected;
    ButtonSample lastButtons;
    public ButtonMappingPage(Func<Bridge> getBridge,Func<string> getModel,Brush text,Brush muted,Brush accent,Brush panel,Brush border,Brush control, Func<(string Path,string Model,bool Selected)[]> getControllers, Action<string> selectController, Func<bool> canSelect)
    {
        this.getControllers=getControllers;this.selectController=selectController;this.canSelect=canSelect;this.getBridge=getBridge;this.getModel=getModel;this.text=text;this.muted=muted;this.accent=accent;this.panel=panel;this.border=border;this.control=control;
        VerticalScrollBarVisibility=ScrollBarVisibility.Auto;HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
        var root=new StackPanel{Margin=new Thickness(24)};Content=root;
        root.Children.Add(Label("Button Mapping",25,text));
        status=Label("",13,muted);status.Margin=new Thickness(0,5,0,16);root.Children.Add(status);root.Children.Add(controllerPicker);controllerPicker.Margin=new Thickness(0,0,0,12);
        var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3,GridUnitType.Star)});grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});root.Children.Add(grid);
        var left=new StackPanel();var right=new StackPanel{Margin=new Thickness(16,0,0,0)};grid.Children.Add(left);Grid.SetColumn(right,1);grid.Children.Add(right);
        modelTitle=Label("",16,text);left.Children.Add(modelTitle);
        var view=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.Both,Child=drawing,MaxHeight=420};
        left.Children.Add(new Border{Background=panel,BorderBrush=border,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(12),Margin=new Thickness(0,10,0,10),Child=view});
        var legend=new WrapPanel();left.Children.Add(legend);
        foreach(var item in new[]{("Pressed",green),("Analog",cyan),("Trigger",amber)}){var l=Label("● "+item.Item1,12,item.Item2);l.Margin=new Thickness(0,0,12,6);legend.Children.Add(l);}
        
        left.Children.Add(Label("Physical input only · Remapping coming in Alpha 5.3",12,muted));
        right.Children.Add(Label("BUTTON TEST",13,text));right.Children.Add(tiles);
        var heading=Label("AXIS VALUES",13,text);heading.Margin=new Thickness(0,14,0,8);right.Children.Add(heading);
        string[] labels={"LX","LY","RX","RY","LT / L2","RT / R2"};
        for(int i=0;i<6;i++){
            var row=new Grid{Margin=new Thickness(0,3,0,3)};row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(55)});row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(55)});
            row.Children.Add(Label(labels[i],12,muted));axes[i]=new ProgressBar{Minimum=i<4?-1:0,Maximum=1,Height=7,Foreground=i<4?cyan:amber,Background=control,BorderThickness=new Thickness(0),VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(axes[i],1);row.Children.Add(axes[i]);values[i]=Label("0.00",12,text);values[i].TextAlignment=TextAlignment.Right;Grid.SetColumn(values[i],2);row.Children.Add(values[i]);right.Children.Add(row);
        }
        timer.Tick+=Tick;Refresh();timer.Start();
    }
    static TextBlock Label(string s,double size,Brush brush)=>new(){Text=s,FontSize=size,Foreground=brush,VerticalAlignment=VerticalAlignment.Center};
    void Place(UIElement e,double x,double y){Canvas.SetLeft(e,x);Canvas.SetTop(e,y);drawing.Children.Add(e);}
    void Outline(string data){drawing.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(data),Stroke=muted,StrokeThickness=0.85,Fill=panel,StrokeLineJoin=PenLineJoin.Round,IsHitTestVisible=false});}
    void Caption(string s,double x,double y,double w,double h,double size=12){var t=Label(s,size,text);t.Width=w;t.Height=h;t.TextAlignment=TextAlignment.Center;t.IsHitTestVisible=false;Place(t,x,y);}
    void Register(PadButton key,Shape shape,double x,double y,double w,double h,string label){shape.Width=w;shape.Height=h;shape.Stroke=muted;shape.StrokeThickness=0.85;shape.Fill=panel;shape.MouseLeftButtonDown+=(s,e)=>{Select(key);e.Handled=true;};Place(shape,x,y);shapes[key]=shape;if(label.Length>0)Caption(label,x,y,w,h);}
    void Round(PadButton key,double x,double y,double r,string label)=>Register(key,new Ellipse(),x-r,y-r,2*r,2*r,label);
    void Rect(PadButton key,double x,double y,double w,double h,string label)=>Register(key,new Rectangle{RadiusX=5,RadiusY=5},x,y,w,h,label);
    void Stick(PadButton key,double x,double y){Place(new Ellipse{Width=68,Height=68,Stroke=muted,StrokeThickness=1,IsHitTestVisible=false},x-34,y-34);Round(key,x,y,25,"");var dot=new Ellipse{Width=9,Height=9,Fill=cyan,IsHitTestVisible=false};Place(dot,x-4.5,y-4.5);sticks.Add((dot,x,y));}
    void Dpad(double x,double y){Rect(PadButton.DPadUp,x-12,y-36,24,23,"↑");Rect(PadButton.DPadDown,x-12,y+13,24,23,"↓");Rect(PadButton.DPadLeft,x-36,y-12,23,24,"←");Rect(PadButton.DPadRight,x+13,y-12,23,24,"→");}
    void Select(PadButton key){if(!lastButtons.Available||(lastButtons.Supported&key)==0)return;selected=key;UpdateButtons(lastButtons);}
    void Build(string model){
        drawing.Children.Clear();tiles.Children.Clear();cards.Clear();shapes.Clear();names.Clear();sticks.Clear();artwork=null;selected=PadButton.None;
        string m=model.ToLowerInvariant();bool ds3=m.Contains("dualshock 3"),ds4=m.Contains("dualshock 4"),ps5=m.Contains("dualsense"),edge=m.Contains("edge"),xbox=m.Contains("xbox")||m.Contains("xinput"),x360=m.Contains("360");bool nintendo=m.Contains("switch pro"); xbox=xbox||nintendo||m.Contains("stadia")||m.Contains("f310")||m.Contains("logitech");
        string[] labels=xbox?new[]{"A","B","X","Y","LB","RB","LT","RT","LS","RS","↑","↓","←","→","View","Menu","Home","Touchpad"}:new[]{"×","○","□","△","L1","R1","L2","R2","L3","R3","↑","↓","←","→",ds3?"Select":ps5?"Create":"Share",ds3?"Start":"Options","PS","Touchpad"};
        if(nintendo){labels[0]="B";labels[1]="A";labels[2]="Y";labels[3]="X";}
        for(int i=0;i<18;i++){var key=(PadButton)(1u<<i);names[key]=labels[i];var t=Label(labels[i],12,text);t.TextAlignment=TextAlignment.Center;var card=new Border{Child=t,Background=control,BorderBrush=border,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),Margin=new Thickness(3),Padding=new Thickness(3),MinHeight=33,Cursor=System.Windows.Input.Cursors.Arrow};card.MouseLeftButtonDown+=(s,e)=>Select(key);tiles.Children.Add(card);cards[key]=(card,t);}
        drawing.Width=500;drawing.Height=350;
        artwork=new ControllerArtwork(drawing,text,muted,panel,control,cyan,shapes,sticks,Select);
        if(!artwork.Build(model)){Caption(string.IsNullOrEmpty(model)?"Connect a controller":"No dedicated layout",0,120,500,45,18);Caption("Use the button indicators on the right",0,165,500,40);}

    }
    void UpdateButtons(ButtonSample sample){
        foreach(var kv in cards){bool supported=sample.Available&&(sample.Supported&kv.Key)!=0;bool active=supported&&(sample.Pressed&kv.Key)!=0;kv.Value.Card.Opacity=supported?1:.35;kv.Value.Card.BorderBrush=active?green:border;kv.Value.Card.Background=active?green:control;kv.Value.Label.Foreground=active?Brushes.Black:text;kv.Value.Card.ToolTip=supported?(active?"Pressed":"Released"):"Unavailable";if(shapes.TryGetValue(kv.Key,out var shape)){if(artwork!=null && artwork.Original.TryGetValue(kv.Key,out var original)){shape.Fill=active?green:original.Fill;shape.Stroke=active?green:original.Stroke;shape.StrokeThickness=original.Thickness;}}}
        
    }
    void RefreshPicker(){
        var items=getControllers();var key=string.Join("|",System.Linq.Enumerable.Select(items,i=>i.Path+":"+i.Selected));
        if(key!=pickerKey){pickerKey=key;controllerPicker.Children.Clear();foreach(var item in items){var b=new Button{Content=(item.Selected?"✓  ":"")+item.Model,Foreground=item.Selected?accent:text,Background=control,BorderBrush=item.Selected?accent:border,BorderThickness=new Thickness(1),Padding=new Thickness(12,7,12,7),Margin=new Thickness(0,0,6,4),ToolTip=item.Path};b.Click+=(sender,args)=>selectController(item.Path);controllerPicker.Children.Add(b);}}
        controllerPicker.IsEnabled=canSelect();controllerPicker.Visibility=items.Length==0?Visibility.Collapsed:Visibility.Visible;
    }
    void Tick(object? sender,EventArgs e)=>Refresh();
    void Refresh(){RefreshPicker();var bridge=getBridge();bool connected=bridge.PhysicalConnected;string model=connected?getModel():"";if(model!=currentModel||!ReferenceEquals(previousBridge,bridge)){currentModel=model;previousBridge=bridge;Build(model);modelTitle.Text=connected?model:"No controller";}
        var s=connected?bridge.Latest:default;lastButtons=s.Buttons;if(!lastButtons.Available||(lastButtons.Supported&selected)==0)selected=PadButton.None;
        status.Text=!connected?"Waiting for controller":lastButtons.Available?"Physical input · Live":"Button monitoring unavailable for this adapter";UpdateButtons(lastButtons);
        double[] a={s.X,s.Y,s.RX,s.RY,s.Triggers.LeftOutput,s.Triggers.RightOutput};for(int i=0;i<6;i++){double v=double.IsFinite(a[i])?Math.Clamp(a[i],i<4?-1:0,1):0;axes[i].Value=v;values[i].Text=i>=4&&!s.Triggers.Available?"—":v.ToString("0.00");}
        artwork?.MoveSticks(a[0],a[1],a[2],a[3]);
        if(s.Triggers.Available){PaintTrigger(PadButton.LeftTrigger,s.Triggers.LeftOutput);PaintTrigger(PadButton.RightTrigger,s.Triggers.RightOutput);}
    }
    void PaintTrigger(PadButton key,double value){if(!shapes.TryGetValue(key,out var shape)||!double.IsFinite(value)||value<=0)return;shape.Fill=new SolidColorBrush(Color.FromArgb((byte)(Math.Clamp(value,0,1)*255),235,174,65));shape.Stroke=amber;}
    public void Dispose(){timer.Stop();timer.Tick-=Tick;}
}

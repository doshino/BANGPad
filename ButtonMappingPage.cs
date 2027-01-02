using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace StickLab;
public sealed class ButtonMappingPage : ContentControl, IDisposable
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
    readonly Action mappingChanged;
    string pickerKey="\0";
    readonly Dictionary<PadButton,(Border Card,TextBlock Label)> cards=new();
    readonly Dictionary<PadButton,Shape> shapes=new();
    readonly Dictionary<PadButton,string> names=new();
    readonly List<(Ellipse Dot,double X,double Y)> sticks=new();
    readonly ProgressBar[] axes=new ProgressBar[8];
    readonly TextBlock[] values=new TextBlock[8];
    ControllerArtwork? artwork;
    string currentModel="\0";
    Bridge? previousBridge;
    PadButton selected;
    readonly TextBlock outputStatus;
    readonly TextBlock mappingStatus;
    readonly Button applyMapping = new(){Content="Map button"};
    readonly Button resetMapping = new(){Content="Restore selected"};
    readonly Button resetAll = new(){Content="Restore all"};
    readonly Button swapMapping = new(){Content="Swap buttons"};
    readonly Button disableMapping = new(){Content="Disable button"};
    string NameOf(PadButton key)=>key==PadButton.None?"Disabled":names.TryGetValue(key,out var name)?name:key.ToString();
    ButtonSample lastButtons;
    public ButtonMappingPage(Func<Bridge> getBridge,Func<string> getModel,Brush text,Brush muted,Brush accent,Brush panel,Brush border,Brush control, Func<(string Path,string Model,bool Selected)[]> getControllers, Action<string> selectController, Func<bool> canSelect, Action mappingChanged, Action<bool> historyStep)
    {
        this.mappingChanged=mappingChanged;this.getControllers=getControllers;this.selectController=selectController;this.canSelect=canSelect;this.getBridge=getBridge;this.getModel=getModel;this.text=text;this.muted=muted;this.accent=accent;this.panel=panel;this.border=border;this.control=control;
        var dock=new DockPanel{Margin=new Thickness(16,8,16,8)};Content=dock;
        var root=new StackPanel();DockPanel.SetDock(root,Dock.Top);dock.Children.Add(root);
        var header=new DockPanel{Margin=new Thickness(0,0,0,5)};root.Children.Add(header);
        controllerPicker.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(controllerPicker,Dock.Right);header.Children.Add(controllerPicker);
        var titleStack=new StackPanel();header.Children.Add(titleStack);titleStack.Children.Add(Label("Button Mapping",23,text));status=Label("",12,muted);titleStack.Children.Add(status);
        mappingStatus=Label("Select a button",14,accent);mappingStatus.FontWeight=FontWeights.SemiBold;root.Children.Add(mappingStatus);mappingStatus.Margin=new Thickness(0,2,0,5);
        var actions=new WrapPanel(); root.Children.Add(new Border{Background=panel,BorderBrush=border,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Padding=new Thickness(8,8,2,2),Margin=new Thickness(0,0,0,8),Child=actions});
        foreach(var item in new (Button Button,string Icon,string Label)[]{(applyMapping,"\uE8AB","Map button"),(swapMapping,"\uE8CB","Swap buttons"),(disableMapping,"\uE711","Disable button"),(resetMapping,"\uE777","Restore selected"),(resetAll,"\uE72C","Restore all")}) { StyleCommand(item.Button,item.Icon,item.Label);actions.Children.Add(item.Button); }
        applyMapping.BorderBrush=accent;
        applyMapping.Click+=(s,e)=>OpenMapping(false);
        swapMapping.Click+=(s,e)=>OpenMapping(true);
        disableMapping.Click+=(s,e)=>{if(CanEdit()){var bridge=getBridge();bridge.Remapping=bridge.Remapping.With(selected,PadButton.None);mappingChanged();RefreshMapping();UpdateButtons(lastButtons);}};
        resetMapping.Click+=(s,e)=>{if(CanEdit()){var bridge=getBridge();bridge.Remapping=bridge.Remapping.With(selected,selected);mappingChanged();RefreshMapping();}};
        resetAll.Click+=(s,e)=>{getBridge().Remapping=ButtonRemapping.Identity;mappingChanged();RefreshMapping();};
        foreach(var item in new (string Name,string Icon,Action Run)[]{("Undo","\uE7A7",()=>historyStep(false)),("Redo","\uE7A6",()=>historyStep(true))}) { var b=new Button();StyleCommand(b,item.Icon,item.Name);b.Click+=(sender,e)=>{item.Run();RefreshMapping();UpdateButtons(lastButtons);};actions.Children.Add(b); }
        root.Children.Add(Label("Profile mapping · Virtual output required · Physical input stays visible",12,muted));
        var grid=new Grid{Margin=new Thickness(0,6,0,0)};grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3,GridUnitType.Star)});grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});dock.Children.Add(grid);
        var left=new DockPanel();var right=new StackPanel();grid.Children.Add(left);
        var rightCard=new Border{Child=CompactScroll(right),Background=panel,BorderBrush=border,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(10),Margin=new Thickness(10,0,0,0)};Grid.SetColumn(rightCard,1);grid.Children.Add(rightCard);
        modelTitle=Label("",16,text);DockPanel.SetDock(modelTitle,Dock.Top);left.Children.Add(modelTitle);
        var legend=new WrapPanel{Margin=new Thickness(0,6,0,0)};DockPanel.SetDock(legend,Dock.Bottom);left.Children.Add(legend);
        var view=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.Both,Child=drawing};
        left.Children.Add(new Border{Background=panel,BorderBrush=border,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(8),Margin=new Thickness(0,5,0,0),Child=view});
        foreach(var item in new[]{("Pressed",green),("Analog",cyan),("Trigger",amber),("Remapped / swapped",cyan),("Disabled",amber)}){var l=Label("● "+item.Item1,12,item.Item2);l.Margin=new Thickness(0,0,12,6);legend.Children.Add(l);}
        
        right.Children.Add(Label("BUTTON TEST",13,text));right.Children.Add(tiles);
        outputStatus=Label("",12,cyan);outputStatus.TextWrapping=TextWrapping.Wrap;outputStatus.Margin=new Thickness(3,8,3,0);right.Children.Add(outputStatus);
        var heading=Label("AXIS VALUES",13,text);heading.Margin=new Thickness(0,14,0,8);right.Children.Add(heading);
        string[] labels={"LX","LY","RX","RY","L2 input","R2 input","L2 output","R2 output"};
        for(int i=0;i<8;i++){
            if(i==4||i==6){var section=Label(i==4?"PHYSICAL TRIGGERS":"MAPPED OUTPUT (PREVIEW)",12,muted);section.Margin=new Thickness(0,10,0,4);right.Children.Add(section);}
            var row=new Grid{Margin=new Thickness(0,3,0,3)};row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(76)});row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(55)});
            row.Children.Add(Label(labels[i],12,muted));axes[i]=new ProgressBar{Minimum=i<4?-1:0,Maximum=1,Height=7,Foreground=i<4||i>=6?cyan:amber,Background=control,BorderThickness=new Thickness(0),VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(axes[i],1);row.Children.Add(axes[i]);values[i]=Label("0.00",12,text);values[i].TextAlignment=TextAlignment.Right;Grid.SetColumn(values[i],2);row.Children.Add(values[i]);right.Children.Add(row);
        }
        timer.Tick+=Tick;Refresh();timer.Start();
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
    void StyleCommand(Button b,string glyph,string label)
    {
        var content=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        content.Children.Add(new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=14,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,7,0)});
        content.Children.Add(new TextBlock{Text=label,VerticalAlignment=VerticalAlignment.Center});
        b.Content=content;b.ToolTip=label;b.Background=control;b.Foreground=text;b.BorderBrush=border;b.BorderThickness=new Thickness(1);b.FontSize=12;b.FontWeight=FontWeights.SemiBold;b.Padding=new Thickness(10,6,10,6);b.MinHeight=32;b.Margin=new Thickness(0,0,6,6);b.Cursor=System.Windows.Input.Cursors.Hand;
        b.SetValue(System.Windows.Automation.AutomationProperties.NameProperty,label);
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
    void Select(PadButton key){if(!lastButtons.Available||(lastButtons.Supported&key)==0)return;selected=key;RefreshMapping();UpdateButtons(lastButtons);}
    bool CanEdit()=>lastButtons.Available && ButtonRemapping.CanMap(selected) && (lastButtons.Supported&selected)!=0 && getBridge().PhysicalConnected;
    void RefreshMapping(){
        bool enabled=CanEdit(); applyMapping.IsEnabled=resetMapping.IsEnabled=swapMapping.IsEnabled=disableMapping.IsEnabled=enabled;
        resetAll.IsEnabled=getBridge().PhysicalConnected;
        if(!enabled){mappingStatus.Text="Select a supported button";return;}
        var target=getBridge().Remapping.Destination(selected);
        mappingStatus.Text=names[selected]+(target!=selected&&target!=PadButton.None&&getBridge().Remapping.Destination(target)==selected?" ↔ ":" → ")+NameOf(target)+(target==selected?"  ·  Default":target==PadButton.None?"  ·  Disabled":"  ·  Custom");
    }
    void OpenMapping(bool swap){
        if(!CanEdit())return;
        var bridge=getBridge(); var source=selected; var supported=lastButtons.Supported;
        var target=swap?source:bridge.Remapping.Destination(source); if(target==PadButton.None)target=source; bool cancel=false;
        var win=new Window{Title=swap?"Swap buttons":"Map button",Width=680,Height=570,MinWidth=480,MinHeight=420,Background=panel,Foreground=text,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var owner=Window.GetWindow(this);if(owner!=null)win.Owner=owner;
        var root=new DockPanel{Margin=new Thickness(20)};win.Content=root;
        var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        header.Children.Add(Label("Select target button",23,text));
        header.Children.Add(Label("Click a button on the controller. Closing applies your selection.",12,muted));
        var summary=Label("",18,text);header.Children.Add(summary);
        var thresholdLabel=Label("Activation threshold",12,muted);header.Children.Add(thresholdLabel);
        var threshold=new Slider{Minimum=1,Maximum=100,TickFrequency=1,IsSnapToTickEnabled=true,Value=bridge.Remapping.Threshold};header.Children.Add(threshold);
        threshold.ValueChanged+=(s,e)=>thresholdLabel.Text=$"Activation threshold: {threshold.Value:0}%";
        bool IsTrigger(PadButton b)=>b==PadButton.LeftTrigger||b==PadButton.RightTrigger;
        var footer=new StackPanel();DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var choices=new WrapPanel();footer.Children.Add(choices);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};footer.Children.Add(buttons);
        var canvas=new Canvas{Width=500,Height=350};
        var localShapes=new Dictionary<PadButton,Shape>();var localSticks=new List<(Ellipse Dot,double X,double Y)>();
        var choiceButtons=new Dictionary<PadButton,Button>();
        ControllerArtwork? art=null;
        void Paint(){threshold.Visibility=thresholdLabel.Visibility=(IsTrigger(source)&&!IsTrigger(target)||swap&&IsTrigger(target)&&!IsTrigger(source))?Visibility.Visible:Visibility.Collapsed;thresholdLabel.Text=$"Activation threshold: {threshold.Value:0}%";summary.Text=names[source]+(swap?" ↔ ":" → ")+NameOf(target);foreach(var kv in localShapes){if(art!=null&&art.Original.TryGetValue(kv.Key,out var original)){kv.Value.Fill=kv.Key==target?accent:original.Fill;kv.Value.Stroke=kv.Key==target?accent:original.Stroke;kv.Value.Opacity=ButtonRemapping.CanMap(kv.Key)&&(supported&kv.Key)!=0?1:.45;}}foreach(var kv in choiceButtons){kv.Value.BorderBrush=kv.Key==target?accent:border;kv.Value.Foreground=kv.Key==target?accent:text;}}
        void Choose(PadButton key){if(ButtonRemapping.CanMap(key)&&(supported&key)!=0){target=key;Paint();}}
        Button Make(string label){return new Button{Content=label,Background=control,Foreground=text,BorderBrush=border,Padding=new Thickness(12,7,12,7),Margin=new Thickness(3)};}
        art=new ControllerArtwork(canvas,text,muted,panel,control,cyan,localShapes,localSticks,Choose);
        bool hasArt=art.Build(currentModel);
        foreach(var kv in names){if(!ButtonRemapping.CanMap(kv.Key)||(supported&kv.Key)==0)continue;var key=kv.Key;var b=Make(kv.Value);b.Click+=(s,e)=>Choose(key);choices.Children.Add(b);choiceButtons[key]=b;}
        var cancelButton=Make("Cancel");cancelButton.Click+=(s,e)=>{cancel=true;win.Close();};buttons.Children.Add(cancelButton);
        var apply=Make("Apply");apply.IsDefault=true;apply.Click+=(s,e)=>win.Close();buttons.Children.Add(apply);
        if(hasArt)root.Children.Add(new Viewbox{Child=canvas,Stretch=Stretch.Uniform,Margin=new Thickness(0,10,0,10)});else root.Children.Add(Label("Choose a target below",16,muted));
        win.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape){cancel=true;e.Handled=true;win.Close();}};
        Paint();win.ShowDialog();
        if(!cancel&&ReferenceEquals(getBridge(),bridge)&&bridge.PhysicalConnected&&(bridge.Latest.Buttons.Supported&source)!=0&&(bridge.Latest.Buttons.Supported&target)!=0)
        {
            bridge.Remapping=(swap?(source==target?bridge.Remapping:bridge.Remapping.Swap(source,target)):bridge.Remapping.With(source,target)).WithThreshold((int)threshold.Value);
            mappingChanged();
        }
        RefreshMapping();UpdateButtons(lastButtons);
    }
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
        var bridge=getBridge();var map=bridge.Remapping;
        var output=map.Route(sample,bridge.Latest.ProcessedTriggers).Buttons;
        if((output&(PadButton.DPadUp|PadButton.DPadDown))==(PadButton.DPadUp|PadButton.DPadDown))output&=~(PadButton.DPadUp|PadButton.DPadDown);
        if((output&(PadButton.DPadLeft|PadButton.DPadRight))==(PadButton.DPadLeft|PadButton.DPadRight))output&=~(PadButton.DPadLeft|PadButton.DPadRight);
        var activeMappings=new List<string>();
        foreach(var kv in cards){
            var key=kv.Key;bool supported=sample.Available&&(sample.Supported&key)!=0;bool active=supported&&(sample.Pressed&key)!=0;
            var target=map.Destination(key);bool mapped=target!=key;bool disabled=target==PadButton.None;bool swapped=mapped&&!disabled&&map.Destination(target)==key;var mark=disabled?amber:cyan;bool mappedActive=supported&&(output&key)!=0&&!active;
            if(active&&mapped)activeMappings.Add(names[key]+(swapped?" ↔ ":" → ")+NameOf(target));
            kv.Value.Label.Text=names[key]+(mapped?(swapped?" ↔ ":" → ")+NameOf(target):"");
            kv.Value.Card.Opacity=supported?1:.35;kv.Value.Card.BorderBrush=active?green:mappedActive?cyan:key==selected?accent:mapped?mark:border;
            kv.Value.Card.Background=active?green:mappedActive?cyan:control;kv.Value.Label.Foreground=active||mappedActive?Brushes.Black:text;
            kv.Value.Card.ToolTip=supported?(mapped?(disabled?"Disabled":swapped?"Swapped with "+NameOf(target):"Remapped to "+NameOf(target)):active?"Pressed":"Released"):"Unavailable";
            if(shapes.TryGetValue(key,out var shape)&&artwork!=null&&artwork.Original.TryGetValue(key,out var original)){shape.Fill=active?green:mappedActive?cyan:original.Fill;shape.Stroke=active?green:mappedActive?cyan:key==selected?accent:mapped?mark:original.Stroke;shape.StrokeThickness=original.Thickness;}
        }
        outputStatus.Text=(bridge.VirtualConnected?"Mapped output (preview)":"Mapped preview · Virtual output off")+"\n"+(activeMappings.Count==0?"No remapped button pressed":string.Join(" · ",activeMappings));
    }
    void RefreshPicker(){
        var items=getControllers();var key=string.Join("|",System.Linq.Enumerable.Select(items,i=>i.Path+":"+i.Selected));
        if(key!=pickerKey){pickerKey=key;controllerPicker.Children.Clear();foreach(var item in items){var b=new Button{Content=(item.Selected?"✓  ":"")+item.Model,Foreground=item.Selected?accent:text,Background=control,BorderBrush=item.Selected?accent:border,BorderThickness=new Thickness(1),Padding=new Thickness(12,7,12,7),Margin=new Thickness(0,0,6,4),ToolTip=item.Path};b.Click+=(sender,args)=>selectController(item.Path);controllerPicker.Children.Add(b);}}
        controllerPicker.IsEnabled=canSelect();controllerPicker.Visibility=items.Length==0?Visibility.Collapsed:Visibility.Visible;
    }
    void Tick(object? sender,EventArgs e)=>Refresh();
    void Refresh(){RefreshPicker();var bridge=getBridge();bool connected=bridge.PhysicalConnected;string model=connected?getModel():"";if(model!=currentModel||!ReferenceEquals(previousBridge,bridge)){currentModel=model;previousBridge=bridge;Build(model);modelTitle.Text=connected?model:"No controller";}
        var s=connected?bridge.Latest:default;var old=lastButtons;lastButtons=s.Buttons;if(!lastButtons.Available||(lastButtons.Supported&selected)==0)selected=PadButton.None;if(old.Available!=lastButtons.Available||old.Supported!=lastButtons.Supported||selected==PadButton.None)RefreshMapping();
        status.Text=!connected?"Waiting for controller":lastButtons.Available?"Physical input · Live":"Button monitoring unavailable for this adapter";UpdateButtons(lastButtons);
        var map=bridge.Remapping;
        var routed=map.Route(s.Buttons,s.ProcessedTriggers);
        bool outputAvailable=connected&&s.Buttons.Available;
        double left=map.IsIdentity?s.ProcessedTriggers.LeftOutput:routed.Left/255.0;
        double right=map.IsIdentity?s.ProcessedTriggers.RightOutput:routed.Right/255.0;
        double[] a={s.X,s.Y,s.RX,s.RY,s.Triggers.LeftOutput,s.Triggers.RightOutput,left,right};
        for(int i=0;i<8;i++){
            bool available=i<4?connected:i<6?connected&&s.Triggers.Available:outputAvailable&&(s.Triggers.Available||!map.IsIdentity);
            double v=available&&double.IsFinite(a[i])?Math.Clamp(a[i],i<4?-1:0,1):0;
            axes[i].Value=v;values[i].Text=!available?"—":i>=4?v.ToString("P0"):v.ToString("0.00");
        }
        artwork?.MoveSticks(a[0],a[1],a[2],a[3]);
        if(s.Triggers.Available){PaintTrigger(PadButton.LeftTrigger,s.Triggers.LeftOutput);PaintTrigger(PadButton.RightTrigger,s.Triggers.RightOutput);}
        if(outputAvailable&&!map.IsIdentity){PaintMappedTrigger(PadButton.LeftTrigger,left);PaintMappedTrigger(PadButton.RightTrigger,right);}
    }
    void PaintTrigger(PadButton key,double value){if(!shapes.TryGetValue(key,out var shape)||!double.IsFinite(value)||value<=0)return;shape.Fill=new SolidColorBrush(Color.FromArgb((byte)(Math.Clamp(value,0,1)*255),235,174,65));shape.Stroke=amber;}
    void PaintMappedTrigger(PadButton key,double value){if(!shapes.TryGetValue(key,out var shape)||value<=0)return;shape.Stroke=cyan;if((lastButtons.Pressed&key)==0)shape.Fill=new SolidColorBrush(Color.FromArgb((byte)(Math.Clamp(value,0,1)*255),38,190,215));}
    public void Dispose(){timer.Stop();timer.Tick-=Tick;}
}

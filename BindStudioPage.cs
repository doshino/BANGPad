using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
namespace StickLab;

public sealed class BindStudioPage : ContentControl, IDisposable
{
    readonly Brush text, muted, accent, panel, border, control, selected;
    readonly Func<(string Path,string Model,bool Selected)[]> controllers;
    readonly Action<string> selectController;
    readonly Func<bool> canSelect;
    readonly Func<Bridge> getBridge;
    Bridge? testBridge;
    readonly DispatcherTimer timer = new(){Interval=TimeSpan.FromMilliseconds(350)};
    readonly WrapPanel picker = new();
    readonly ContentControl body = new();
    readonly Button[] tabs = new Button[3];
    readonly Dictionary<string,Draft> drafts = new();
    string pickerKey="", sessionKey="", preset="Stall";
    int tab;
    sealed class Draft { public string StallButton="R3", WallButton="R3", StallDirection="Right", WallDirection="None", Mode="While Held"; public double Interval=30; }
    Draft Current { get { if(!drafts.TryGetValue(sessionKey,out var d)) drafts[sessionKey]=d=new Draft(); return d; } }
    public BindStudioPage(Brush text,Brush muted,Brush accent,Brush panel,Brush border,Brush control,Brush selected,Func<(string Path,string Model,bool Selected)[]> controllers,Action<string> selectController,Func<bool> canSelect,Func<Bridge> getBridge)
    {
        this.text=text;this.muted=muted;this.accent=accent;this.panel=panel;this.border=border;this.control=control;this.selected=selected;this.controllers=controllers;this.selectController=selectController;this.canSelect=canSelect;this.getBridge=getBridge;
        var root=new DockPanel{Margin=new Thickness(16,8,16,8)};Content=root;
        var header=new DockPanel{Margin=new Thickness(0,0,0,10)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        DockPanel.SetDock(picker,Dock.Right);header.Children.Add(picker);
        var titles=new StackPanel();titles.Children.Add(Label("Bind Studio",24,text));titles.Children.Add(Label("Configure presets and custom sequences · Preview only",12,muted));header.Children.Add(titles);
        var nav=new UniformGrid{Columns=3,Margin=new Thickness(0,0,0,10)};DockPanel.SetDock(nav,Dock.Top);root.Children.Add(nav);
        string[] names={"Presets","Custom Binds","My Binds"};for(int i=0;i<3;i++){int index=i;tabs[i]=Command(names[i],()=>{testBridge?.CancelBindTest();tab=index;Render();});nav.Children.Add(tabs[i]);}
        root.Children.Add(body);RefreshControllers();Render();timer.Tick+=Tick;timer.Start();
    }
    TextBlock Label(string value,double size,Brush brush)=>new(){Text=value,FontSize=size,Foreground=brush,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,2,0,5)};
    Button Command(string label,Action action,bool active=false)
    {
        var b=new Button{Content=label,Foreground=text,Background=active?selected:control,BorderBrush=active?accent:border,BorderThickness=new Thickness(1),Padding=new Thickness(10,7,10,7),Margin=new Thickness(2),MinHeight=34,Cursor=System.Windows.Input.Cursors.Hand};
        b.Click+=(_,_)=>action();return b;
    }
    Border Card(UIElement child)=>new(){Child=child,Background=panel,BorderBrush=border,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(14),Margin=new Thickness(4)};
    void Tick(object? sender,EventArgs e)=>RefreshControllers();
    void RefreshControllers()
    {
        var list=controllers();string key=string.Join("|",Array.ConvertAll(list,c=>c.Path+":"+c.Selected))+":"+canSelect();
        if(key==pickerKey)return;pickerKey=key;picker.Children.Clear();string next="";
        foreach(var c in list){var path=c.Path;if(c.Selected)next=path;var b=Command((c.Selected?"✓ ":"")+c.Model,()=>{if(canSelect()){selectController(path);RefreshControllers();}},c.Selected);b.IsEnabled=canSelect();picker.Children.Add(b);}
        if(list.Length==0)picker.Children.Add(Label("No controller connected",12,muted));
        if(next!=sessionKey){testBridge?.CancelBindTest();testBridge=null;sessionKey=next;Render();}
    }
    void Choices(StackPanel host,string heading,string[] options,string value,Action<string> change,int columns)
    {
        host.Children.Add(Label(heading,13,muted));var grid=new UniformGrid{Columns=columns,Margin=new Thickness(0,0,0,8)};host.Children.Add(grid);
        foreach(string option in options){string item=option;grid.Children.Add(Command(item,()=>{change(item);Render();},item==value));}
    }
    void Render()
    {
        for(int i=0;i<tabs.Length;i++){tabs[i].Background=i==tab?selected:control;tabs[i].BorderBrush=i==tab?accent:border;}
        var content=new StackPanel();body.Content=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        if(tab!=0){var placeholder=new StackPanel();placeholder.Children.Add(Label(tab==1?"Custom Bind Editor":"My Binds",22,text));placeholder.Children.Add(Label(tab==1?"The sequence editor will be available in a later stage.":"Saved binds and profile integration will be available in a later stage.",14,muted));if(tab==1){placeholder.Children.Add(Label("Digital output test · use joy.cpl, outside games",14,muted));var status=Label("Start virtual output before testing.",12,muted);placeholder.Children.Add(Command("Test sequence: Cross + L1",()=>{testBridge=getBridge();status.Text=testBridge.QueueBindTest(new BindSequence(1200,new BindStep(0,PadButton.FaceSouth,0),new BindStep(300,PadButton.LeftBumper,0),new BindStep(700,0,PadButton.FaceSouth),new BindStep(1000,0,PadButton.LeftBumper)))?"Test requested (supported outputs only).":"Start virtual output first.";}));placeholder.Children.Add(Command("Test analog: LX right + L2 75%",()=>{testBridge=getBridge();status.Text=testBridge.QueueBindTest(new BindSequence(1800,new BindStep(0,0,0,new BindAnalog(LX:1,LY:0,LT:191)),new BindStep(600,PadButton.FaceSouth,0,new BindAnalog(RX:-1,RY:0,RT:128)),new BindStep(1200,0,PadButton.FaceSouth,new BindAnalog())))?"Analog test requested.":"Start virtual output first.";}));placeholder.Children.Add(Command("Cancel test",()=>{testBridge?.CancelBindTest();status.Text="Cancellation requested.";}));placeholder.Children.Add(Label("Activation test · R3 activates Cross (joy.cpl only)",14,muted));
var modes=new ComboBox{ItemsSource=Enum.GetValues<BindActivationMode>(),SelectedIndex=0,Margin=new Thickness(2)};placeholder.Children.Add(modes);
placeholder.Children.Add(Command("Arm activation test",()=>{testBridge=getBridge();status.Text=testBridge.QueueActivationTest(new BindActivation(new BindSequence(600,new BindStep(0,PadButton.FaceSouth,0),new BindStep(300,0,PadButton.FaceSouth)),PadButton.RightStick,(BindActivationMode)modes.SelectedItem,5))?"Armed. Release R3 before testing.":"Start virtual output first.";}));
placeholder.Children.Add(status);}content.Children.Add(Card(placeholder));return;}
        var layout=new Grid();layout.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});layout.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3,GridUnitType.Star)});content.Children.Add(layout);
        var library=new StackPanel();library.Children.Add(Label("SELECT GAME",12,muted));library.Children.Add(Command("Rocket League",()=>{},true));library.Children.Add(Label("AVAILABLE PRESETS",12,muted));
        foreach(var name in new[]{"Stall","Walldash"}){var n=name;var stack=new StackPanel();stack.Children.Add(Label(n=="Stall"?"↻":"ϟ",32,n==preset?accent:muted));stack.Children.Add(Label(n,21,text));stack.Children.Add(Label(n=="Stall"?"Directional aerial preset":"Repeated jump preset",13,muted));var b=Command(n,()=>{preset=n;Render();},n==preset);b.Content=stack;b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Padding=new Thickness(16);library.Children.Add(b);}
        layout.Children.Add(Card(library));var config=new StackPanel();var right=Card(config);Grid.SetColumn(right,1);layout.Children.Add(right);
        var d=Current;bool wall=preset=="Walldash";config.Children.Add(Label(preset+" Configuration",21,text));
        Choices(config,"Activation button",new[]{"L1","R1","L2","R2","L3","R3","Cross / A","Circle / B","Square / X","Triangle / Y","D-Pad Up","D-Pad Down","D-Pad Left","D-Pad Right","Select","Start"},wall?d.WallButton:d.StallButton,v=>{if(wall)d.WallButton=v;else d.StallButton=v;},4);
        Choices(config,wall?"Analog direction (None preserves manual input)":"Stall direction",wall?new[]{"Up Left","Up","Up Right","Left","None","Right","Down Left","Down","Down Right"}:new[]{"Left","Right"},wall?d.WallDirection:d.StallDirection,v=>{if(wall)d.WallDirection=v;else d.StallDirection=v;},wall?3:2);
        if(wall){Choices(config,"Activation mode",new[]{"While Held","Single Sequence"},d.Mode,v=>d.Mode=v,2);var interval=Label($"Repeat speed: {d.Interval:0} CPS ({1000/d.Interval:0.00} ms cycle)",13,muted);config.Children.Add(interval);var slider=new Slider{Minimum=5,Maximum=60,TickFrequency=1,IsSnapToTickEnabled=true,Value=d.Interval,Foreground=accent,Margin=new Thickness(0,0,0,10)};slider.ValueChanged+=(_,e)=>{d.Interval=e.NewValue;interval.Text=$"Repeat speed: {d.Interval:0} CPS ({1000/d.Interval:0.00} ms cycle)";};config.Children.Add(slider);}
        else config.Children.Add(Label("Activation mode: On Press",13,muted));
        var disabled=Command("Enable Bind — unavailable in preview",()=>{});disabled.IsEnabled=false;config.Children.Add(disabled);config.Children.Add(Label("Configuration preview only. No virtual input is generated. Drafts are temporary and are not saved to profiles.",12,muted));
    }
    public void Dispose(){testBridge?.CancelBindTest();timer.Stop();timer.Tick-=Tick;}
}

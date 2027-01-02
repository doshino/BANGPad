using System.Linq;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Markup;
namespace StickLab;

public sealed class BindStudioPage : ContentControl, IDisposable
{
    readonly Brush text, muted, accent, panel, border, control, selected;
    readonly Func<(string Path,string Model,bool Selected)[]> controllers;
    readonly Action<string> selectController;
    readonly Func<bool> canSelect;
    readonly Func<Bridge> getBridge;
    readonly Func<SavedBind[]> getLibrary;
    readonly Action<SavedBind[]> saveLibrary;
    SavedBind? Existing(string name)=>getLibrary().FirstOrDefault(b=>b.Name==name);
    Guid? editingPreset;
    SavedBind? PresetItem()=>editingPreset is Guid id?getLibrary().FirstOrDefault(b=>b.Id==id):Existing(preset);
    void Store(SavedBind item){var list=getLibrary().Where(b=>b.Id!=item.Id).Append(item).ToArray();saveLibrary(list);}
    void Disable(string name){if(Existing(name) is {} b)Store(b with {Enabled=false});presetArmed=false;UpdateEnable();}
    Bridge? testBridge;
    Button? enableButton;
    bool presetArmed;
    bool wasVirtual;
    void Disarm(){testBridge?.CancelBindTest();testBridge=null;}
    void UpdateEnable(){if(enableButton==null)return;enableButton.Content=presetArmed?"Enabled — Disable Bind":"Enable Bind";enableButton.Background=presetArmed?new SolidColorBrush(Color.FromRgb(22,77,48)):control;enableButton.Foreground=presetArmed?new SolidColorBrush(Color.FromRgb(190,255,215)):text;}
    readonly DispatcherTimer timer = new(){Interval=TimeSpan.FromMilliseconds(350)};
    readonly WrapPanel picker = new();
    readonly ContentControl body = new();
    readonly Button[] tabs = new Button[3];
    readonly Dictionary<string,Draft> drafts = new();
    string pickerKey="", sessionKey="", preset="Stall";
    int tab;
    sealed class Draft { public string StallButton="R3", WallButton="R3", StallDirection="Right", WallDirection="None", StallJump="Cross / A", WallJump="Cross / A", Roll="Square / X"; public double Interval=30; }
    Draft Current { get { if(!drafts.TryGetValue(sessionKey,out var d)) drafts[sessionKey]=d=new Draft(); return d; } }
    public BindStudioPage(Brush text,Brush muted,Brush accent,Brush panel,Brush border,Brush control,Brush selected,Func<(string Path,string Model,bool Selected)[]> controllers,Action<string> selectController,Func<bool> canSelect,Func<Bridge> getBridge,Func<SavedBind[]> getLibrary,Action<SavedBind[]> saveLibrary)
    {
        this.text=text;this.muted=muted;this.accent=accent;this.panel=panel;this.border=border;this.control=control;this.selected=selected;this.controllers=controllers;this.selectController=selectController;this.canSelect=canSelect;this.getBridge=getBridge;this.getLibrary=getLibrary;this.saveLibrary=saveLibrary;
        var root=new DockPanel{Margin=new Thickness(16,8,16,8)};Content=root;
        var header=new DockPanel{Margin=new Thickness(0,0,0,10)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        DockPanel.SetDock(picker,Dock.Right);header.Children.Add(picker);
        var titles=new StackPanel();titles.Children.Add(Label("Bind Studio",24,text));titles.Children.Add(Label("Configure presets and custom sequences · Offline training",12,muted));header.Children.Add(titles);
        var nav=new UniformGrid{Columns=3,Margin=new Thickness(0,0,0,10)};DockPanel.SetDock(nav,Dock.Top);root.Children.Add(nav);
        string[] names={"Presets","Custom Binds","My Binds"};for(int i=0;i<3;i++){int index=i;tabs[i]=Command(names[i],()=>{Disarm();tab=index;Render();});nav.Children.Add(tabs[i]);}
        root.Children.Add(body);RefreshControllers();Render();timer.Tick+=Tick;timer.Start();
    }
    TextBlock Label(string value,double size,Brush brush)=>new(){Text=value,FontSize=size,Foreground=brush,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,2,0,5)};
    Button Command(string label,Action action,bool active=false)
    {
        var b=new Button{Content=label,Foreground=text,Background=active?selected:control,BorderBrush=active?accent:border,BorderThickness=new Thickness(1),Padding=new Thickness(10,7,10,7),Margin=new Thickness(2),MinHeight=34,Cursor=System.Windows.Input.Cursors.Hand};
        b.Click+=(_,_)=>action();return b;
    }
    Border Card(UIElement child)=>new(){Child=child,Background=panel,BorderBrush=border,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(14),Margin=new Thickness(4)};
    void Tick(object? sender,EventArgs e){bool live=testBridge?.VirtualConnected==true; wasVirtual=live;RefreshControllers();}
    void RefreshControllers()
    {
        var list=controllers();string key=string.Join("|",Array.ConvertAll(list,c=>c.Path+":"+c.Selected))+":"+canSelect();
        if(key==pickerKey)return;pickerKey=key;picker.Children.Clear();string next="";
        foreach(var c in list){var path=c.Path;if(c.Selected)next=path;var b=Command((c.Selected?"✓ ":"")+c.Model,()=>{if(canSelect()){selectController(path);RefreshControllers();}},c.Selected);b.IsEnabled=canSelect();picker.Children.Add(b);}
        if(list.Length==0)picker.Children.Add(Label("No controller connected",12,muted));
        if(next!=sessionKey){Disarm();sessionKey=next;Render();}
    }
    void Choices(StackPanel host,string heading,string[] options,string value,Action<string> change,int columns)
    {
        host.Children.Add(Label(heading,13,muted));var grid=new UniformGrid{Columns=columns,Margin=new Thickness(0,0,0,8)};host.Children.Add(grid);
        foreach(string option in options){string item=option;grid.Children.Add(Command(item,()=>{Disarm();change(item);Render();},item==value));}
    }
    ComboBox Themed(ComboBox combo)
    {
        combo.Foreground=text;combo.Background=control;combo.BorderBrush=border;combo.MinHeight=34;
        string markup="""
<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ComboBox">
<Grid><ToggleButton Focusable="False" IsChecked="{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}" ClickMode="Press" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" Foreground="{TemplateBinding Foreground}"><ToggleButton.Template><ControlTemplate TargetType="ToggleButton"><Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" CornerRadius="6"><TextBlock Text="⌄" HorizontalAlignment="Right" VerticalAlignment="Center" Margin="0,0,12,0" Foreground="{TemplateBinding Foreground}"/></Border></ControlTemplate></ToggleButton.Template></ToggleButton>
<ContentPresenter IsHitTestVisible="False" Margin="10,4,30,4" VerticalAlignment="Center" Content="{TemplateBinding SelectionBoxItem}" ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"/>
<Popup x:Name="PART_Popup" Placement="Bottom" IsOpen="{TemplateBinding IsDropDownOpen}" AllowsTransparency="True" Focusable="False" PopupAnimation="Fade"><Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" CornerRadius="6" MinWidth="{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}" MaxHeight="300" Padding="3"><ScrollViewer VerticalScrollBarVisibility="Auto"><ItemsPresenter/></ScrollViewer></Border></Popup></Grid></ControlTemplate>
""";
        combo.Template=(ControlTemplate)XamlReader.Parse(markup); combo.Resources[typeof(ScrollBar)]=ScrollStyle();
        var style=new Style(typeof(ComboBoxItem));style.Setters.Add(new Setter(Control.ForegroundProperty,text));style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(9,6,9,6)));
        var template=(ControlTemplate)XamlReader.Parse("""<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="ComboBoxItem"><Border Background="{TemplateBinding Background}" CornerRadius="4" Padding="{TemplateBinding Padding}"><ContentPresenter/></Border></ControlTemplate>""");style.Setters.Add(new Setter(Control.TemplateProperty,template));
        foreach(var prop in new[]{ComboBoxItem.IsHighlightedProperty,ComboBoxItem.IsSelectedProperty}){var trigger=new Trigger{Property=prop,Value=true};trigger.Setters.Add(new Setter(Control.BackgroundProperty,selected));style.Triggers.Add(trigger);}combo.ItemContainerStyle=style;return combo;
    }
    void Dropdown(StackPanel host,string heading,string[] options,string value,Action<string> change)
    {
        host.Children.Add(Label(heading,13,muted));
        var combo=Themed(new ComboBox{ItemsSource=options,SelectedItem=value,Margin=new Thickness(2,0,2,8),MinHeight=32});
        combo.SelectionChanged+=(_,_)=>{if(combo.SelectedItem is string item){Disarm();change(item);}};
        host.Children.Add(combo);
    }
    void Render()
    {
        for(int i=0;i<tabs.Length;i++){tabs[i].Background=i==tab?selected:control;tabs[i].BorderBrush=i==tab?accent:border;}
        var content=new StackPanel();body.Content=Scroll(content); if(tab==1){body.Content=BuildEditor();return;}
        if(tab==2){body.Content=BuildLibrary();return;}
        var layout=new Grid();layout.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});layout.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3,GridUnitType.Star)});content.Children.Add(layout);
        var library=new StackPanel();library.Children.Add(Label("SELECT GAME",12,muted));library.Children.Add(Command("Rocket League",()=>{},true));library.Children.Add(Label("AVAILABLE PRESETS",12,muted));
        foreach(var name in new[]{"Stall","Walldash"}){var n=name;var stack=new StackPanel();stack.Children.Add(Label(n=="Stall"?"↻":"ϟ",32,n==preset?accent:muted));stack.Children.Add(Label(n,21,text));stack.Children.Add(Label(n=="Stall"?"Directional aerial preset":"Repeated jump preset",13,muted));var b=Command(n,()=>{Disarm();editingPreset=null;preset=n;Render();},n==preset);b.Content=stack;b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Padding=new Thickness(16);library.Children.Add(b);}
        layout.Children.Add(Card(library));var config=new StackPanel();var right=Card(config);Grid.SetColumn(right,1);layout.Children.Add(right);
        var d=Current;bool wall=preset=="Walldash";
        var existing=PresetItem();presetArmed=existing?.Enabled==true;
        if(existing?.Preset is {} saved){string direction=saved.Direction==default?"None":(saved.Direction.LY<0?"Up ":saved.Direction.LY>0?"Down ":"")+(saved.Direction.LX<0?"Left":saved.Direction.LX>0?"Right":"");direction=direction.Trim();if(wall){d.WallButton=ButtonName(saved.Activation);d.WallJump=ButtonName(saved.Jump);d.WallDirection=direction;d.Interval=saved.Cps;}else{d.StallButton=ButtonName(saved.Activation);d.StallJump=ButtonName(saved.Jump);d.Roll=ButtonName(saved.Roll);d.StallDirection=direction;}}config.Children.Add(Label(preset+" Configuration",21,text));
        Dropdown(config,"Activation button",new[]{"L1","R1","L3","R3","Cross / A","Circle / B","Square / X","Triangle / Y","D-Pad Up","D-Pad Down","D-Pad Left","D-Pad Right","Select","Start"},wall?d.WallButton:d.StallButton,v=>{if(wall)d.WallButton=v;else d.StallButton=v;});
        Dropdown(config,wall?"Analog direction (None preserves manual input)":"Stall direction",wall?new[]{"Up Left","Up","Up Right","Left","None","Right","Down Left","Down","Down Right"}:new[]{"Left","Right"},wall?d.WallDirection:d.StallDirection,v=>{if(wall)d.WallDirection=v;else d.StallDirection=v;});
        string[] outputs={"Cross / A","Circle / B","Square / X","Triangle / Y","L1","R1","L3","R3","D-Pad Up","D-Pad Down","D-Pad Left","D-Pad Right","Select","Start"};
        Dropdown(config,"Jump button",outputs,wall?d.WallJump:d.StallJump,v=>{if(wall)d.WallJump=v;else d.StallJump=v;});
        if(!wall)Dropdown(config,"Air Roll "+(d.StallDirection=="Left"?"Right":"Left")+" button",outputs,d.Roll,v=>d.Roll=v);
        if(wall){var interval=Label($"Repeat speed: {d.Interval:0} CPS ({1000/d.Interval:0.00} ms cycle)",13,muted);config.Children.Add(interval);var slider=SliderField(5,60,d.Interval);slider.ValueChanged+=(_,e)=>{Disarm();d.Interval=e.NewValue;interval.Text=$"Repeat speed: {d.Interval:0} CPS ({1000/d.Interval:0.00} ms cycle) — re-enable to apply";};config.Children.Add(slider);}
        config.Children.Add(Label(wall?"Activation: While Held":"Activation: Synchronized Hold",13,muted));
        var status=Label("Disabled. Enable before or after starting virtual output.",12,muted);
        enableButton=Command("Enable Bind",()=>{
            if(presetArmed){try{if(PresetItem() is {} item)Store(item with {Enabled=false});presetArmed=false;UpdateEnable();status.Text="Disabled.";}catch(Exception ex){status.Text=ex.Message;}return;}
            var direction=wall?d.WallDirection:d.StallDirection;
            double x=direction.Contains("Left")?-1:direction.Contains("Right")?1:0;
            double y=direction.Contains("Up")?-1:direction.Contains("Down")?1:0;
            if(x!=0&&y!=0){x*=0.7071067811865476;y*=0.7071067811865476;}
            var analog=direction=="None"?default:new BindAnalog(LX:x,LY:y);
            var game=new GameBind(ParseButton(wall?d.WallButton:d.StallButton),ParseButton(wall?d.WallJump:d.StallJump),wall?0:ParseButton(d.Roll),analog,wall?(int)d.Interval:0);
            if(!game.Valid){status.Text="Invalid or conflicting buttons. Use distinct digital buttons.";return;}
            try{Store(new SavedBind(PresetItem()?.Id??Guid.NewGuid(),PresetItem()?.Name??preset,true,game.Activation,BindActivationMode.WhileHeld,1,1000,null,game));presetArmed=true;UpdateEnable();status.Text="Saved and enabled.";}catch(Exception ex){status.Text=ex.Message;}
        });
        config.Children.Add(enableButton);UpdateEnable();
        config.Children.Add(status);config.Children.Add(Label("Enabled configurations are saved immediately to the active profile. Disable before editing.",12,muted));

    }
    UIElement BuildLibrary()
    {
        var root=new DockPanel();var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        var title=new DockPanel();header.Children.Add(title);var add=Command("+ New Bind",()=>{editors[sessionKey]=new EditorDraft();tab=1;Render();});DockPanel.SetDock(add,Dock.Right);title.Children.Add(add);title.Children.Add(Label("My Binds",22,text));
        var all=getLibrary();var stats=new UniformGrid{Columns=3};header.Children.Add(stats);
        foreach(var pair in new[]{(all.Length,"Total binds"),(all.Count(b=>b.Enabled),"Enabled"),(all.Count(b=>!b.Enabled),"Disabled")}){var st=new StackPanel();st.Children.Add(Label(pair.Item1.ToString(),22,text));st.Children.Add(Label(pair.Item2,12,muted));stats.Children.Add(Card(st));}
        var bar=new DockPanel();header.Children.Add(bar);var import=Command("Import",()=>{try{var dlg=new Microsoft.Win32.OpenFileDialog{Filter="Bind JSON|*.json"};if(dlg.ShowDialog()!=true)return;var item=System.Text.Json.JsonSerializer.Deserialize<SavedBind>(System.IO.File.ReadAllText(dlg.FileName))??throw new ArgumentException("Invalid bind file.");Store(item with {Id=Guid.NewGuid(),Enabled=false});Render();}catch(Exception ex){LibraryDialog("Import failed",ex.Message,false);}});DockPanel.SetDock(import,Dock.Right);bar.Children.Add(import);
        var search=Field("");search.ToolTip="Search by name or game";bar.Children.Add(search);var rows=new StackPanel();root.Children.Add(Scroll(rows));
        void Draw(){rows.Children.Clear();foreach(var item in getLibrary().Where(b=>(b.Name+" "+(b.Preset!=null?"Rocket League":"Custom Bind")).Contains(search.Text,StringComparison.OrdinalIgnoreCase))){var row=new DockPanel();var actions=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(actions,Dock.Right);row.Children.Add(actions);
            var toggle=Command(item.Enabled?"Enabled":"Disabled",()=>{try{Store(item with {Enabled=!item.Enabled});Render();}catch(Exception ex){LibraryDialog("Cannot change bind",ex.Message,false);}});if(item.Enabled){toggle.Background=new SolidColorBrush(Color.FromRgb(22,77,48));toggle.Foreground=new SolidColorBrush(Color.FromRgb(190,255,215));}actions.Children.Add(toggle);
            var more=Command("⋮",()=>{});actions.Children.Add(more);var menu=new StackPanel{MinWidth=145};var popup=new Popup{PlacementTarget=more,Placement=PlacementMode.Bottom,AllowsTransparency=true,StaysOpen=false,PopupAnimation=PopupAnimation.Fade,Child=Card(menu)};more.Click+=(_,_)=>popup.IsOpen=!popup.IsOpen;
            void Option(string label,Action action,bool danger=false){var button=Command(label,()=>{popup.IsOpen=false;try{action();}catch(Exception ex){LibraryDialog("Bind operation failed",ex.Message,false);}});button.HorizontalContentAlignment=HorizontalAlignment.Left;if(danger)button.Foreground=new SolidColorBrush(Color.FromRgb(240,90,90));menu.Children.Add(button);}
            Option("Edit",()=>{if(item.Preset is {} game){editingPreset=item.Id;preset=game.Roll==0?"Walldash":"Stall";tab=0;}else{editors[sessionKey]=new EditorDraft{Id=item.Id,Name=item.Name,Activation=ButtonName(item.Activation),Execution=item.Execution,Mode=item.Mode,Count=item.RepeatCount,Duration=item.DurationMs,Steps=item.Steps?.ToList()??new List<BindStep>()};tab=1;}Render();});
            Option("Rename",()=>{var field=Field(item.Name);if(LibraryDialog("Rename bind","Enter a new name.",true,field)){Store(item with {Name=field.Text.Trim()});Render();}});
            Option("Duplicate",()=>{Store(item with {Id=Guid.NewGuid(),Name=item.Name.Length>75?item.Name[..75]+" copy":item.Name+" copy",Enabled=false,Steps=item.Steps?.ToArray()});Render();});
            Option("Export",()=>{var dlg=new Microsoft.Win32.SaveFileDialog{Filter="Bind JSON|*.json",FileName="bind.json"};if(dlg.ShowDialog()==true)System.IO.File.WriteAllText(dlg.FileName,System.Text.Json.JsonSerializer.Serialize(item,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));});
            Option("Delete",()=>{if(LibraryDialog("Delete bind?",item.Name+" will be removed from the active profile.",true,null,true)){saveLibrary(getLibrary().Where(b=>b.Id!=item.Id).ToArray());Render();}},true);
            var details=new StackPanel();details.Children.Add(Label(item.Name,17,text));details.Children.Add(Label((item.Preset!=null?"Rocket League · ":"Custom Bind · ")+ButtonName(item.Activation)+" · "+(item.Preset is {} g?(g.Roll==0?$"Continuous Repeat · {g.Cps} CPS":"Synchronized Hold"):item.Execution),12,muted));row.Children.Add(details);rows.Children.Add(Card(row));}if(rows.Children.Count==0)rows.Children.Add(Label("No matching binds.",13,muted));}
        search.TextChanged+=(_,_)=>Draw();Draw();return root;
    }
    bool LibraryDialog(string title,string message,bool confirm,TextBox? field=null,bool danger=false)
    {
        var win=new Window{Title=title,Width=390,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false};var owner=Window.GetWindow(this);if(owner!=null)win.Owner=owner;
        var content=new StackPanel();content.Children.Add(Label(title,20,text));content.Children.Add(Label(message,13,muted));if(field!=null)content.Children.Add(field);var buttons=new UniformGrid{Columns=confirm?2:1};content.Children.Add(buttons);if(confirm){var cancel=Command("Cancel",()=>win.DialogResult=false);cancel.IsCancel=true;buttons.Children.Add(cancel);}var ok=Command(danger?"Delete":confirm?"Confirm":"OK",()=>win.DialogResult=true);if(danger){ok.Background=new SolidColorBrush(Color.FromRgb(145,38,45));ok.Foreground=Brushes.White;}buttons.Children.Add(ok);win.Content=Card(content);win.PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape){win.DialogResult=false;e.Handled=true;}};return win.ShowDialog()==true;
    }
    Style ScrollStyle()
    {
        var style=(Style)XamlReader.Parse("""
<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ScrollBar"><Setter Property="Width" Value="6"/><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ScrollBar"><Border Background="{TemplateBinding Background}" CornerRadius="3"><Track x:Name="PART_Track" Orientation="Vertical" IsDirectionReversed="True" Minimum="{TemplateBinding Minimum}" Maximum="{TemplateBinding Maximum}" ViewportSize="{TemplateBinding ViewportSize}" Value="{Binding Value, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}"><Track.Thumb><Thumb Background="#777777"><Thumb.Template><ControlTemplate TargetType="Thumb"><Border Background="{TemplateBinding Background}" CornerRadius="3"/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Border></ControlTemplate></Setter.Value></Setter></Style>
""");style.Setters.Add(new Setter(Control.BackgroundProperty,control));return style;
    }
    ScrollViewer Scroll(UIElement child){var v=new ScrollViewer{Content=child,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};v.Resources[typeof(ScrollBar)]=ScrollStyle();return v;}
    TextBox Field(string value){return new TextBox{Text=value,Foreground=text,Background=control,BorderBrush=border,CaretBrush=text,Padding=new Thickness(8,5,8,5),MinHeight=30,Margin=new Thickness(2),Template=(ControlTemplate)XamlReader.Parse("""<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="TextBox"><Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" CornerRadius="5" Padding="{TemplateBinding Padding}"><ScrollViewer x:Name="PART_ContentHost"/></Border></ControlTemplate>""")};}
    Slider SliderField(double min,double max,double value){var s=new Slider{Minimum=min,Maximum=max,Value=value,TickFrequency=1,IsSnapToTickEnabled=true,Foreground=accent,Background=border,Height=26};s.Template=(ControlTemplate)XamlReader.Parse("""<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Slider"><Grid><Border Height="4" Background="{TemplateBinding Background}" CornerRadius="2"/><Track x:Name="PART_Track" Minimum="{TemplateBinding Minimum}" Maximum="{TemplateBinding Maximum}" Value="{Binding Value, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}"><Track.DecreaseRepeatButton><RepeatButton Command="{x:Static Slider.DecreaseLarge}" Opacity="0"/></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command="{x:Static Slider.IncreaseLarge}" Opacity="0"/></Track.IncreaseRepeatButton><Track.Thumb><Thumb Width="14" Height="14" Background="{TemplateBinding Foreground}"><Thumb.Template><ControlTemplate TargetType="Thumb"><Ellipse Fill="{TemplateBinding Background}"/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate>""");return s;}
    sealed class EditorDraft { public Guid? Id; public string Name="My Custom Bind", Activation="R3", Execution="Timed Sequence"; public BindActivationMode Mode=BindActivationMode.OnPress; public int Count=5; public List<BindStep> Steps=new(); public int Duration=1000; }
    readonly Dictionary<string,EditorDraft> editors=new();
    UIElement BuildEditor()
    {
        if(!editors.TryGetValue(sessionKey,out var d))editors[sessionKey]=d=new EditorDraft();
        var root=new DockPanel();var footer=new StackPanel();DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var info=Label("Offline training · temporary draft",12,muted);footer.Children.Add(info);
        var layout=new Grid();root.Children.Add(layout);foreach(double w in new[]{1.0,1.35,1.15})layout.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w,GridUnitType.Star)});
        var left=new StackPanel();var middle=new StackPanel();var right=new StackPanel();int col=0;foreach(var p in new[]{left,middle,right}){var card=Card(Scroll(p));Grid.SetColumn(card,col++);layout.Children.Add(card);}
        left.Children.Add(Label("Bind Configuration",18,text));middle.Children.Add(Label("Action Sequence",18,text));right.Children.Add(Label("Action Properties",18,text));
        string[] buttons={"Cross / A","Circle / B","Square / X","Triangle / Y","L1","R1","L3","R3","D-Pad Up","D-Pad Down","D-Pad Left","D-Pad Right","Select","Start"};
        TextBox AddField(StackPanel p,string title,string value){p.Children.Add(Label(title,12,muted));var f=Field(value);p.Children.Add(f);return f;}
        var name=AddField(left,"Bind name",d.Name);name.TextChanged+=(_,_)=>d.Name=name.Text;
        Dropdown(left,"Activation button",buttons,d.Activation,v=>d.Activation=v);
        Dropdown(left,"Execution mode",new[]{"Timed Sequence","Synchronized Hold","Continuous Repeat"},d.Execution,v=>{d.Execution=v;Render();});
        left.Children.Add(Label("Activation mode",12,muted));var mode=Themed(new ComboBox{ItemsSource=Enum.GetValues<BindActivationMode>(),SelectedItem=d.Execution=="Timed Sequence"?d.Mode:BindActivationMode.WhileHeld,IsEnabled=d.Execution=="Timed Sequence"});left.Children.Add(mode);mode.SelectionChanged+=(_,_)=>{Disarm();if(mode.SelectedItem is BindActivationMode m)d.Mode=m;};
        var duration=AddField(left,"Duration / cycle (ms)",d.Duration.ToString());duration.TextChanged+=(_,_)=>{Disarm();if(int.TryParse(duration.Text,out int n))d.Duration=n;};
        var count=AddField(left,"Repeat count (RepeatCount only)",d.Count.ToString());count.TextChanged+=(_,_)=>{Disarm();if(int.TryParse(count.Text,out int n))d.Count=n;};
        var rows=new StackPanel();middle.Children.Add(rows);int chosen=-1;PadButton mask=0;
        var kind=Themed(new ComboBox{ItemsSource=new[]{"Press","Release","Analog","Release analog","Wait"},SelectedIndex=0});right.Children.Add(kind);
        var at=AddField(right,"Action time (ms)","0");var buttonsPanel=new UniformGrid{Columns=2};right.Children.Add(buttonsPanel);var picks=new Dictionary<PadButton,Button>();
        void Paint(){foreach(var kv in picks){kv.Value.Background=(mask&kv.Key)!=0?selected:control;kv.Value.BorderBrush=(mask&kv.Key)!=0?accent:border;}}
        foreach(var label in buttons){var bit=ParseButton(label);var btn=Command(label,()=>{mask^=bit;Paint();});picks.Add(bit,btn);buttonsPanel.Children.Add(btn);}
        var analogPanel=new StackPanel();right.Children.Add(analogPanel);var values=new Slider[6];var use=new CheckBox[6];string[] axes={"LX","LY","RX","RY","L2 pressure","R2 pressure"};
        for(int i=0;i<6;i++){int j=i;var line=new DockPanel();use[i]=new CheckBox{Content=axes[i],Foreground=text,VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(use[i],Dock.Left);line.Children.Add(use[i]);var val=Label("0%",12,accent);DockPanel.SetDock(val,Dock.Right);line.Children.Add(val);analogPanel.Children.Add(line);values[i]=SliderField(i<4?-100:0,100,0);values[i].ValueChanged+=(_,_)=>val.Text=$"{values[j].Value:0}%";analogPanel.Children.Add(values[i]);}
        void VisibilityForKind(){buttonsPanel.Visibility=kind.SelectedIndex<2?Visibility.Visible:Visibility.Collapsed;analogPanel.Visibility=kind.SelectedIndex==2?Visibility.Visible:Visibility.Collapsed;}
        kind.SelectionChanged+=(_,_)=>VisibilityForKind();VisibilityForKind();
        void Load(BindStep s){at.Text=s.AtMs.ToString();mask=s.Press|s.Release;kind.SelectedIndex=s.Press!=0?0:s.Release!=0?1:s.Analog is {} a0?(a0==default?3:2):4;var a=s.Analog??default;double?[] v={a.LX*100,a.LY*100,a.RX*100,a.RY*100,a.LT*100.0/255,a.RT*100.0/255};for(int i=0;i<6;i++){use[i].IsChecked=v[i].HasValue;values[i].Value=v[i]??0;}Paint();}
        void Refresh(){rows.Children.Clear();if(d.Steps.Count==0)rows.Children.Add(Label("No actions yet. Add an action using the properties panel.",12,muted));for(int i=0;i<d.Steps.Count;i++){int j=i;var s=d.Steps[i];var title=s.Press!=0?"Press: "+s.Press:s.Release!=0?"Release: "+s.Release:s.Analog.HasValue?"Analog action":"Wait";var btn=Command($"{i+1:00}  ·  {s.AtMs} ms\n{title}",()=>{chosen=j;Load(d.Steps[j]);Refresh();},chosen==j);btn.HorizontalContentAlignment=HorizontalAlignment.Left;rows.Children.Add(btn);}}
        BindStep Read(){if(!int.TryParse(at.Text,out int t)||t<0)throw new ArgumentException("Invalid time");int k=kind.SelectedIndex;if(k<2&&mask==0)throw new ArgumentException("Select at least one button");double? V(int i)=>use[i].IsChecked==true?values[i].Value/100:null;byte? T(int i)=>V(i) is double v?(byte)Math.Round(v*255):null;BindAnalog? a=k==2?new BindAnalog(V(0),V(1),V(2),V(3),T(4),T(5)):k==3?new BindAnalog():null;return new BindStep(t,k==0?mask:0,k==1?mask:0,a);}
        void Edit(Action action){try{Disarm();action();Refresh();info.Text="Draft updated.";}catch(Exception ex){info.Text=ex.Message;}}
        right.Children.Add(Command("Add Action",()=>Edit(()=>{d.Steps.Add(Read());chosen=d.Steps.Count-1;})));right.Children.Add(Command("Apply Action",()=>Edit(()=>{if(chosen>=0)d.Steps[chosen]=Read();})));
        var tools=new UniformGrid{Columns=2};middle.Children.Add(tools);tools.Children.Add(Command("Duplicate",()=>Edit(()=>{if(chosen>=0){d.Steps.Insert(chosen+1,d.Steps[chosen]);chosen++;}})));tools.Children.Add(Command("Delete",()=>Edit(()=>{if(chosen>=0){d.Steps.RemoveAt(chosen);chosen=-1;}})));tools.Children.Add(Command("Move up",()=>Edit(()=>{if(chosen>0){(d.Steps[chosen-1],d.Steps[chosen])=(d.Steps[chosen],d.Steps[chosen-1]);chosen--;}})));tools.Children.Add(Command("Move down",()=>Edit(()=>{if(chosen>=0&&chosen+1<d.Steps.Count){(d.Steps[chosen+1],d.Steps[chosen])=(d.Steps[chosen],d.Steps[chosen+1]);chosen++;}})));
        void Run(bool arm){try{Disarm();if(!int.TryParse(duration.Text,out int ms)||!int.TryParse(count.Text,out int n)||n<1||n>50)throw new ArgumentException("Invalid duration or count");var steps=d.Steps.ToArray();if(d.Execution=="Synchronized Hold"){if(steps.Any(s=>s.AtMs!=0||s.Release!=0))throw new ArgumentException("Hold requires actions at 0 ms without releases");ms=1000;}var seq=new BindSequence(ms,steps);var activation=ParseButton(d.Activation);if(steps.Any(s=>((s.Press|s.Release)&activation)!=0))throw new ArgumentException("Activation conflicts with output");testBridge=getBridge();bool ok;if(arm){var id=d.Id??Guid.NewGuid();Store(new SavedBind(id,d.Name,true,activation,d.Mode,n,ms,steps,null,d.Execution));d.Id=id;ok=true;}else ok=testBridge.QueueBindTest(seq);presetArmed=arm&&ok;wasVirtual=testBridge.VirtualConnected;UpdateEnable();info.Text=ok?"Enabled / requested · offline training":"Connect controller; tests require virtual output.";}catch(Exception ex){info.Text=ex.Message;}}
        enableButton=Command("Enable Bind",()=>{if(presetArmed){try{if(getLibrary().FirstOrDefault(b=>b.Id==d.Id) is {} item)Store(item with {Enabled=false});presetArmed=false;UpdateEnable();info.Text="Disabled.";}catch(Exception ex){info.Text=ex.Message;}}else Run(true);});left.Children.Add(enableButton);presetArmed=getLibrary().Any(b=>b.Id==d.Id&&b.Enabled);UpdateEnable();left.Children.Add(Command("Apply Bind",()=>Run(true)));left.Children.Add(Command("Test Bind",()=>Run(false)));Refresh();return root;
    }
    static string ButtonName(PadButton b)=>new[]{"Cross / A","Circle / B","Square / X","Triangle / Y","L1","R1","L3","R3","D-Pad Up","D-Pad Down","D-Pad Left","D-Pad Right","Select","Start"}.FirstOrDefault(n=>ParseButton(n)==b)??"R3";
    static PadButton ParseButton(string value)=>value switch {
        "Cross / A"=>PadButton.FaceSouth,"Circle / B"=>PadButton.FaceEast,"Square / X"=>PadButton.FaceWest,"Triangle / Y"=>PadButton.FaceNorth,
        "L1"=>PadButton.LeftBumper,"R1"=>PadButton.RightBumper,"L3"=>PadButton.LeftStick,"R3"=>PadButton.RightStick,
        "D-Pad Up"=>PadButton.DPadUp,"D-Pad Down"=>PadButton.DPadDown,"D-Pad Left"=>PadButton.DPadLeft,"D-Pad Right"=>PadButton.DPadRight,"Select"=>PadButton.Select,"Start"=>PadButton.Start,_=>0};
    public void Dispose(){testBridge?.CancelBindTest();timer.Stop();timer.Tick-=Tick;}
}

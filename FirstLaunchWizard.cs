using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace StickLab;

internal sealed class FirstLaunchWizard : Grid
{
    readonly StackPanel body = new();
    readonly StackPanel header = new();
    readonly Button back, next;
    readonly Border[] bars = new Border[4];
    readonly string[] states = { "Not checked", "Not checked", "Not checked", "Not checked" };
    readonly TextBlock?[] labels = new TextBlock?[4];
    readonly Button?[] downloads = new Button?[4];
    readonly AppSettings original;
    readonly Func<AppSettings, Task> apply;
    AppSettings draft;
    Button? refresh;
    int step;
    bool checking, finishing, committed;
    static readonly string[] Steps = { "Welcome", "Drivers", "Personalize", "Finish" };
    static Brush Fixed(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    static Brush Theme(string hex) => AppTheme.Brush(hex);

    internal FirstLaunchWizard(AppSettings settings, Func<AppSettings, Task> applySettings)
    {
        original = draft = settings;
        apply = applySettings;
        Margin = new Thickness(26,12,26,16);
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var steps = new UniformGrid { Columns = 4, Margin = new Thickness(0,0,0,12) };
        for(int i=0;i<4;i++)
        {
            var cell = new StackPanel { Margin = new Thickness(3,0,3,0) };
            bars[i] = new Border { Height = 5, CornerRadius = new CornerRadius(3), Margin = new Thickness(0,0,0,5) };
            cell.Children.Add(bars[i]); cell.Children.Add(Text($"0{i+1}  {Steps[i]}",11)); steps.Children.Add(cell);
        }
        header.Children.Add(steps); Children.Add(header);
        SetRow(body,1); Children.Add(body);
        var footer = new DockPanel { Margin = new Thickness(0,8,0,0), LastChildFill = false };
        back = AppTheme.ActionButton("Back", () => { if(step>0 && !finishing) { step--; Render(); } });
        next = AppTheme.ActionButton("Get started", () => { _ = Advance(); }, true);
        next.MinWidth = 145; back.MinWidth = 95;
        DockPanel.SetDock(back,Dock.Left); DockPanel.SetDock(next,Dock.Right);
        footer.Children.Add(back); footer.Children.Add(next); SetRow(footer,2); Children.Add(footer);
        Loaded += (_,_) => { var window = Window.GetWindow(this); if(window!=null) { window.Closing += (_,e) => { if(finishing) e.Cancel=true; }; window.Closed += (_,_) => { if(!committed) AppTheme.Apply(original); }; } };
        Render();
    }

    static TextBlock Text(string value,double size=13,bool strong=false) => new()
    { Text=value, FontSize=size, FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal, Foreground=Theme(strong?"#F2F2F2":"#AAAAAA"), TextWrapping=TextWrapping.Wrap };
    static Border Card(UIElement child, double padding=12) => new() { Child=child, Padding=new Thickness(padding), Margin=new Thickness(0,0,0,6), Background=Theme("#202020"), BorderBrush=Theme("#383838"), BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(10) };
    void Heading(string title,string description)
    {
        var h=Text(title,27,true); h.Margin=new Thickness(0,0,0,4); body.Children.Add(h);
        var d=Text(description); d.Margin=new Thickness(0,0,0,10); body.Children.Add(d);
    }
    void UpdateProgress()
    {
        for(int i=0;i<4;i++) bars[i].Background=i<=step?new SolidColorBrush(AppTheme.Accent(draft)):Theme("#383838");
    }
    void Render()
    {
        body.Children.Clear(); Array.Clear(labels); Array.Clear(downloads); refresh=null;
        UpdateProgress();
        back.Visibility=step==0?Visibility.Collapsed:Visibility.Visible;
        next.Content=step==0?"Get started":step==3?"Finish setup":"Continue";
        if(step==0)
        {
            var hero=new StackPanel { HorizontalAlignment=HorizontalAlignment.Center, Margin=new Thickness(0,8,0,16) };
            hero.Children.Add(AppTheme.Logo(105));
            var title=Text("Welcome to BANGPad",34,true); title.TextAlignment=TextAlignment.Center; hero.Children.Add(title);
            var subtitle=Text("Precision without compromise",17); subtitle.TextAlignment=TextAlignment.Center; hero.Children.Add(subtitle); body.Children.Add(hero);
            var cards=new UniformGrid { Columns=3 };
            foreach(var item in new[]{("01  Connect","Set up virtual output and controller drivers."),("02  Personalize","Choose the colors and appearance that suit you."),("03  Play","Keep your existing profiles and start playing.")})
            { var p=new StackPanel(); p.Children.Add(Text(item.Item1,17,true)); var d=Text(item.Item2); d.Margin=new Thickness(0,8,0,0); p.Children.Add(d); var c=Card(p,16); c.Margin=new Thickness(4); cards.Children.Add(c); }
            body.Children.Add(cards);
        }
        else if(step==1)
        {
            Heading("Controller drivers","Required for full functionality. Optional drivers are only needed for DualShock 3.");
            body.Children.Add(Text("REQUIRED",11,true));
            AddDriver(0); AddDriver(1);
            body.Children.Add(Text("OPTIONAL  /  PLAYSTATION 3",11,true));
            AddDriver(2); AddDriver(3);
            refresh=AppTheme.ActionButton("Check again",()=>{_=Check();}); refresh.Padding=new Thickness(12,5,12,5); refresh.HorizontalAlignment=HorizontalAlignment.Right; refresh.IsEnabled=!checking; body.Children.Add(refresh); _=Check();
        }
        else if(step==2)
        {
            Heading("Make it yours","Choose your appearance. Changes are previewed now and saved when you finish.");
            body.Children.Add(Text("APPEARANCE",11,true));
            var modes=new UniformGrid { Columns=2, Margin=new Thickness(0,4,0,12) };
            foreach(var mode in new[]{"Dark","Light"}) modes.Children.Add(AppTheme.ActionButton(mode,()=>{draft=draft with{Mode=mode}; Preview();},draft.Mode==mode)); body.Children.Add(modes);
            body.Children.Add(Text("ACCENT COLOR",11,true));
            var colors=new UniformGrid { Columns=3, Margin=new Thickness(0,4,0,10) };
            for(int i=0;i<AppTheme.Colors.Length;i++)
            { int index=i; string name=AppTheme.Names[i]; var b=AppTheme.ActionButton(name,()=>{draft=draft with{Theme=AppTheme.Names[index]}; Preview();},draft.Theme==name); var p=new StackPanel { Orientation=Orientation.Horizontal }; p.Children.Add(new Border{Width=15,Height=15,CornerRadius=new CornerRadius(8),Background=Fixed(AppTheme.Colors[i]),Margin=new Thickness(0,0,7,0)}); p.Children.Add(Text(name,12,true)); b.Content=p; colors.Children.Add(b); } body.Children.Add(colors);
            var customButton=AppTheme.ActionButton("Custom",()=>OpenColorPicker(),draft.Theme=="Custom");
            var customContent=new StackPanel { Orientation=Orientation.Horizontal };
            customContent.Children.Add(new Border { Width=15,Height=15,CornerRadius=new CornerRadius(8),Background=Fixed(draft.CustomAccent),Margin=new Thickness(0,0,7,0) });
            customContent.Children.Add(Text("Custom",12,true)); customButton.Content=customContent;
            colors.Children.Add(customButton);
            var preview=new StackPanel { HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,8,0,0) };
            preview.Children.Add(AppTheme.Logo(100));
            var previewLabel=Text("Accent preview",12); previewLabel.TextAlignment=TextAlignment.Center; preview.Children.Add(previewLabel); body.Children.Add(preview);
        }
        else
        {
            Heading("You're all set","Review your setup and choose how BANGPad should behave.");
            var summary=new UniformGrid { Columns=2, Margin=new Thickness(0,0,0,4) };
            for(int i=0;i<4;i++)
            {
                var row=new DockPanel();
                var status=Text(Status(i),11,true); status.Foreground=StatusBrush(i);
                DockPanel.SetDock(status,Dock.Right); row.Children.Add(status);
                row.Children.Add(Text(DependencyManager.Drivers[i].Name,12,true));
                var c=Card(row,8); c.Margin=new Thickness(2); summary.Children.Add(c);
            }
            body.Children.Add(Text("SETUP SUMMARY",11,true)); body.Children.Add(summary);
            var appearance=new DockPanel();
            var swatch=new Border { Width=12,Height=12,CornerRadius=new CornerRadius(6),Background=new SolidColorBrush(AppTheme.Accent(draft)),Margin=new Thickness(0,0,7,0),VerticalAlignment=VerticalAlignment.Center };
            DockPanel.SetDock(swatch,Dock.Left); appearance.Children.Add(swatch);
            appearance.Children.Add(Text($"{draft.Mode}  /  {draft.Theme}",12,true));
            body.Children.Add(Card(appearance,8));
            var heading=Text("APPLICATION PREFERENCES",11,true); heading.Margin=new Thickness(0,5,0,5); body.Children.Add(heading);
            var preferences=new StackPanel();
            AddPreference(preferences,"Close to tray","Keep running when the window is closed.",draft.CloseToTray,v=>draft=draft with { CloseToTray=v });
            AddPreference(preferences,"Minimize to tray","Hide the window in the notification area.",draft.MinimizeToTray,v=>draft=draft with { MinimizeToTray=v });
            AddPreference(preferences,"Auto reconnect controller","Reconnect after an unexpected disconnection.",draft.AutoReconnect,v=>draft=draft with { AutoReconnect=v });
            body.Children.Add(Card(preferences,4));
            body.Children.Add(Text("Preferences can be changed in Settings. Pending drivers may limit functionality.",11));
        }
    }
    void AddPreference(StackPanel parent,string name,string description,bool enabled,Action<bool> change)
    {
        if(parent.Children.Count>0) parent.Children.Add(new Border { Height=1,Background=Theme("#383838"),Margin=new Thickness(8,0,8,0) });
        var toggle=new ToggleButton { IsChecked=enabled,Background=new SolidColorBrush(AppTheme.Accent(draft)),Foreground=Theme("#F2F2F2"),BorderBrush=Theme("#383838"),Cursor=System.Windows.Input.Cursors.Hand,HorizontalContentAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(9,6,9,6) };
        System.Windows.Automation.AutomationProperties.SetName(toggle,name);
        toggle.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(AppTheme.Markup("""
<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ToggleButton">
  <Border x:Name="row" Background="Transparent" CornerRadius="7" BorderThickness="1" BorderBrush="Transparent" Padding="{TemplateBinding Padding}">
    <Grid><Grid.ColumnDefinitions><ColumnDefinition Width="*"/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>
      <ContentPresenter VerticalAlignment="Center"/>
      <Border x:Name="track" Grid.Column="1" Width="40" Height="22" CornerRadius="11" Background="#383838" Margin="12,0,0,0" VerticalAlignment="Center">
        <Ellipse x:Name="thumb" Width="16" Height="16" Fill="#AAAAAA" HorizontalAlignment="Left" Margin="3,0"><Ellipse.RenderTransform><TranslateTransform/></Ellipse.RenderTransform></Ellipse>
      </Border>
    </Grid>
  </Border>
  <ControlTemplate.Triggers>

    <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="row" Property="Background" Value="#282828"/></Trigger>
    <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="row" Property="BorderBrush" Value="{Binding Background, RelativeSource={RelativeSource TemplatedParent}}"/></Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>
"""));
        var info=new StackPanel(); info.Children.Add(Text(name,13,true));
        var detail=Text(description,11); detail.Margin=new Thickness(0,2,0,0); info.Children.Add(detail);
        toggle.Content=info;
        void UpdateSwitch(bool animate)
        {
            toggle.ApplyTemplate();
            if(toggle.Template.FindName("track",toggle) is not Border track ||
               toggle.Template.FindName("thumb",toggle) is not System.Windows.Shapes.Ellipse thumb) return;
            bool on=toggle.IsChecked==true;
            var target=on?AppTheme.Accent(draft):((SolidColorBrush)Theme("#383838")).Color;
            var thumbTarget=on?Colors.White:((SolidColorBrush)Theme("#AAAAAA")).Color;
            var duration=new Duration(TimeSpan.FromMilliseconds(180));
            var ease=new CubicEase { EasingMode=EasingMode.EaseOut };
            void MoveColor(Brush current,Color color,Action<Brush> assign)
            {
                var brush=new SolidColorBrush(animate && current is SolidColorBrush previous?previous.Color:color);
                assign(brush);
                if(animate) brush.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(color,duration) { EasingFunction=ease });
            }
            MoveColor(track.Background,target,b=>track.Background=b);
            MoveColor(thumb.Fill,thumbTarget,b=>thumb.Fill=b);
            var transform=new TranslateTransform(animate && thumb.RenderTransform is TranslateTransform previousTransform?previousTransform.X:(on?18:0),0);
            thumb.RenderTransform=transform;
            if(animate) transform.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(on?18:0,duration) { EasingFunction=ease });
        }
        toggle.Loaded+=(_,_)=>UpdateSwitch(false);
        toggle.Click+=(_,_)=>{ change(toggle.IsChecked==true); UpdateSwitch(true); };
        parent.Children.Add(toggle);
    }
    static string Hex(Color c)=>$"#{c.R:X2}{c.G:X2}{c.B:X2}";
    void OpenColorPicker()
    {
        var before=draft;
        var selected=(Color)ColorConverter.ConvertFromString(draft.CustomAccent);
        var picker=new Window { Title="Custom accent color",Owner=Window.GetWindow(this),Width=430,Height=490,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Theme("#141414"),Foreground=Theme("#F2F2F2"),ShowInTaskbar=false };
        var panel=new StackPanel { Margin=new Thickness(20) }; picker.Content=panel;
        panel.Children.Add(Text("Choose your color",23,true));
        var wheel=new Canvas { Width=300,Height=220,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,12,0,8),Background=Brushes.Transparent,ClipToBounds=true };
        panel.Children.Add(wheel);
        // A hexagonal palette: angle selects hue, distance selects saturation.
        const double cx=150,cy=110,radius=103;
        double hue=0,saturation=0,lightness=0.5;
        var marker=new System.Windows.Shapes.Ellipse { Width=14,Height=14,Stroke=Brushes.White,StrokeThickness=2,Fill=Brushes.Transparent,IsHitTestVisible=false };
        double Edge(double angle)=>radius*Math.Cos(Math.PI/6)/Math.Cos((angle+Math.PI/6)%(Math.PI/3)-Math.PI/6);
        Color Hsl(double h,double sat,double l){double c=(1-Math.Abs(2*l-1))*sat,x=c*(1-Math.Abs(h/60%2-1)),m=l-c/2;var (r,g,b)=h<60?(c,x,0.0):h<120?(x,c,0.0):h<180?(0.0,c,x):h<240?(0.0,x,c):h<300?(x,0.0,c):(c,0.0,x);byte B(double v)=>(byte)Math.Clamp(Math.Round((v+m)*255),0,255);return Color.FromRgb(B(r),B(g),B(b));}
        var image=new Image { Width=300,Height=220,IsHitTestVisible=false }; wheel.Children.Add(image);wheel.Children.Add(marker);
        void Paint(){var pixels=new byte[300*220*4];for(int y=0;y<220;y++)for(int x=0;x<300;x++){double dx=x-cx,dy=y-cy,angle=(Math.Atan2(dy,dx)+2*Math.PI)%(2*Math.PI),sat=Math.Sqrt(dx*dx+dy*dy)/Edge(angle);if(sat>1)continue;var c=Hsl(angle*180/Math.PI,sat,lightness);int i=(y*300+x)*4;pixels[i]=c.B;pixels[i+1]=c.G;pixels[i+2]=c.R;pixels[i+3]=255;}image.Source=System.Windows.Media.Imaging.BitmapSource.Create(300,220,96,96,PixelFormats.Bgra32,null,pixels,1200);}
        var brightness=new Slider { Minimum=0,Maximum=1,Margin=new Thickness(0,3,0,8) }; panel.Children.Add(Text("Lightness",12));panel.Children.Add(brightness);
        var row=new DockPanel { Margin=new Thickness(0,4,0,8) };var swatch=new Border { Width=44,Height=32,CornerRadius=new CornerRadius(6),Margin=new Thickness(0,0,10,0) };DockPanel.SetDock(swatch,Dock.Left);row.Children.Add(swatch);
        var input=new TextBox { Foreground=Theme("#F2F2F2"),MaxLength=7 };AppTheme.StyleInput(input);row.Children.Add(input);panel.Children.Add(Text("HEX color",12));panel.Children.Add(row);
        bool syncing=false,accepted=false;
        void Update(bool repaint,bool writeHex){syncing=true;try{selected=Hsl(hue,saturation,lightness);if(writeHex)input.Text=Hex(selected);swatch.Background=new SolidColorBrush(selected);double angle=hue*Math.PI/180;Canvas.SetLeft(marker,cx+Math.Cos(angle)*Edge(angle)*saturation-7);Canvas.SetTop(marker,cy+Math.Sin(angle)*Edge(angle)*saturation-7);brightness.Value=lightness;if(repaint)Paint();draft=draft with{Theme="Custom",CustomAccent=Hex(selected)};AppTheme.Apply(draft);UpdateProgress();}finally{syncing=false;}}
        void Read(Color c){double r=c.R/255.0,g=c.G/255.0,b=c.B/255.0,max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b)),d=max-min;lightness=(max+min)/2;saturation=d==0?0:d/(1-Math.Abs(2*lightness-1));hue=d==0?0:((max==r?(g-b)/d:max==g?(b-r)/d+2:(r-g)/d+4)*60+360)%360;}
        void Pick(Point point){double dx=point.X-cx,dy=point.Y-cy,angle=(Math.Atan2(dy,dx)+2*Math.PI)%(2*Math.PI);hue=angle*180/Math.PI;saturation=Math.Clamp(Math.Sqrt(dx*dx+dy*dy)/Edge(angle),0,1);Update(false,true);}
        wheel.MouseLeftButtonDown+=(_,e)=>{wheel.CaptureMouse();Pick(e.GetPosition(wheel));};wheel.MouseMove+=(_,e)=>{if(wheel.IsMouseCaptured&&e.LeftButton==System.Windows.Input.MouseButtonState.Pressed)Pick(e.GetPosition(wheel));};wheel.MouseLeftButtonUp+=(_,_)=>wheel.ReleaseMouseCapture();
        brightness.ValueChanged+=(_,_)=>{if(!syncing){lightness=brightness.Value;Update(true,true);}};
        input.TextChanged+=(_,_)=>{if(!syncing&&AppTheme.ValidHex(input.Text)){Read((Color)ColorConverter.ConvertFromString(input.Text));Update(true,false);}};
        var actions=new UniformGrid { Columns=2 };actions.Children.Add(AppTheme.ActionButton("Cancel",()=>picker.Close()));actions.Children.Add(AppTheme.ActionButton("Apply",()=>{if(!AppTheme.ValidHex(input.Text)){MessageBox.Show("Enter a valid #RRGGBB color.");return;}accepted=true;picker.Close();},true));panel.Children.Add(actions);
        Read(selected);Update(true,true);picker.ShowDialog();if(!accepted)draft=before;Preview();
    }
    void Preview(){AppTheme.Apply(draft); Render();}
    bool Ready(int i)=>states[i].StartsWith("Installed",StringComparison.Ordinal)||states[i].StartsWith("Registered",StringComparison.Ordinal);
    string Status(int i)=>checking?"Checking…":Ready(i)?"Ready":states[i]=="Unable to verify"?"Unable to verify":"Pending";
    Brush StatusBrush(int i)=>checking?Theme("#AAAAAA"):Ready(i)?Fixed(AppTheme.Light?"#16734B":"#35D399"):Fixed(AppTheme.Light?"#A85B00":"#FFAA44");
    void AddDriver(int i)
    {
        var driver=DependencyManager.Drivers[i]; var row=new DockPanel();
        var get=AppTheme.ActionButton("Get driver",()=>{try{DependencyManager.Open(driver);}catch(Exception ex){MessageBox.Show(ex.Message);}}); get.Padding=new Thickness(12,5,12,5); get.VerticalAlignment=VerticalAlignment.Center; downloads[i]=get; DockPanel.SetDock(get,Dock.Right); row.Children.Add(get);
        var info=new StackPanel(); var top=new StackPanel { Orientation=Orientation.Horizontal }; top.Children.Add(Text(driver.Name,15,true)); var label=Text(Status(i),12,true); label.Margin=new Thickness(0,0,0,0); labels[i]=label; info.Children.Add(top); info.Children.Add(label); info.Children.Add(Text(driver.Description,11)); row.Children.Add(info); body.Children.Add(Card(row,7)); UpdateDriver(i);
    }
    void UpdateDriver(int i){if(labels[i]!=null){labels[i]!.Text=Status(i);labels[i]!.Foreground=StatusBrush(i);labels[i]!.ToolTip=states[i];} if(downloads[i]!=null) downloads[i]!.Visibility=!checking&&!Ready(i)&&states[i]!="Unable to verify"&&states[i]!="Not checked"?Visibility.Visible:Visibility.Collapsed;}
    async Task Check(){if(checking)return;checking=true;if(refresh!=null)refresh.IsEnabled=false;for(int i=0;i<4;i++)UpdateDriver(i);try{var result=await DependencyManager.CheckAsync();Array.Copy(result,states,4);}catch{Array.Fill(states,"Unable to verify");}finally{checking=false;if(refresh!=null)refresh.IsEnabled=true;for(int i=0;i<4;i++)UpdateDriver(i);if(step==3)Render();}}
    async Task Advance(){if(finishing)return;if(step<3){step++;Render();return;} finishing=true;back.IsEnabled=next.IsEnabled=false;try{await apply(draft);FirstLaunchState.Complete();committed=true;finishing=false;Window.GetWindow(this)?.Close();}catch(Exception ex){MessageBox.Show(ex.Message,"BANGPad - Setup");}finally{finishing=false;back.IsEnabled=next.IsEnabled=true;}}
}

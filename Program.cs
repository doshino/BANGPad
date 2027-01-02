using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace StickLab;

public class Program : Application
{
    [STAThread]
    public static void Main(string[] args)
    {
        try
        {
            if (Array.Exists(args, a => a == "--self-test"))
            {
                Environment.ExitCode = ControllerSelfTests.Run();
                return;
            }
            bool firstLaunch = FirstLaunchState.ShouldShow();
            var app=new Program(); AppTheme.Apply(AppSettings.Load()); app.Run(new MainWindow(firstLaunch));
        }
        catch (Exception ex)
        {
            string? log = null;
            try
            {
                var folder = System.IO.Path.Combine(AppStorage.Folder, "Logs");
                Directory.CreateDirectory(folder);
                var path = System.IO.Path.Combine(folder, "crash.log");
                File.WriteAllText(path, AppVersion.Display + Environment.NewLine + DateTimeOffset.Now + Environment.NewLine + ex);
                log = path;
            }
            catch { }
            Environment.ExitCode = 1;

            MessageBox.Show(
                ex.Message + (log == null ? "" : "\n\nCrash log: " + log),
                "BANGPad - Error"
            );
        }
    }
}

public class MainWindow : Window
{
    // ==========================================
    // COLORS
    // ==========================================

    static SolidColorBrush RGB(string hex)=>AppTheme.Brush(hex);

    static readonly Brush BackgroundColor = RGB("#080808");
    static readonly Brush PanelColor = RGB("#131313");
    static readonly Brush ControlColor = RGB("#202020");
    static readonly Brush SelectedColor = RGB("#681818");
    static readonly Brush BorderColor = RGB("#383838");
    static readonly Brush AccentColor = RGB("#FF3333");
    static readonly Brush TextColor = RGB("#F2F2F2");
    static readonly Brush MutedColor = RGB("#AAAAAA");
    static readonly Brush GreenColor = RGB("#56D49B");
    static readonly Brush GridColor = RGB("#292929");
    static readonly Brush AxisColor = RGB("#777777");
    static readonly Brush ZoneColor = RGB("#55FF3333");

    // ==========================================
    // VARIABLES
    // ==========================================

    readonly Bridge idleBridge = new();
    readonly PerformanceHistory idleHistory = new();
    readonly ControllerSessionManager sessions = new();
    readonly Dictionary<ControllerSession,VirtualOutput> outputs = new();
    Bridge bridge => sessions.Selected?.Bridge ?? idleBridge;
    PerformanceHistory history => sessions.Selected?.History ?? idleHistory;
    static readonly Brush VirtualOnBackground = new SolidColorBrush(Color.FromRgb(22,77,48));
    static readonly Brush VirtualOnLightBackground = new SolidColorBrush(Color.FromRgb(187,247,208));
    static readonly Brush VirtualOnLightForeground = new SolidColorBrush(Color.FromRgb(22,101,52));
    static readonly Brush VirtualOnForeground = new SolidColorBrush(Color.FromRgb(86,212,155));
    Button outputButton = null!, outputTypeButton = null!;
    VirtualOutput? virtualOutput => sessions.Selected is { } selected && outputs.TryGetValue(selected,out var output) ? output : null;
    readonly ContentControl pageHost = new();
    readonly ContentControl tuningHost = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    readonly List<Button> tuningTabs = new();
    UniformGrid? stickTabs;
    TextBlock? tuningModeTitle;
    Button? precisionModeButton, triggerModeButton;
    TriggerPage? embeddedTriggers;
    readonly Dictionary<int, Button> rotationButtons = new();
    void SetTuningContent(UIElement content, int tab)
    {
        if (embeddedTriggers != null && !ReferenceEquals(content, embeddedTriggers)) { embeddedTriggers.Dispose(); embeddedTriggers = null; }
        bool triggers = content is TriggerPage;
        if (stickTabs != null) stickTabs.Visibility = triggers ? Visibility.Collapsed : Visibility.Visible;
        if (tuningModeTitle != null) tuningModeTitle.Text = triggers ? "TRIGGER TUNING" : "PRECISION TUNING";
        if (precisionModeButton != null && triggerModeButton != null) {
            precisionModeButton.Background = triggers ? ControlColor : SelectedColor;
            precisionModeButton.BorderBrush = triggers ? BorderColor : AccentColor;
            triggerModeButton.Background = triggers ? SelectedColor : ControlColor;
            triggerModeButton.BorderBrush = triggers ? AccentColor : BorderColor;
        }
        tuningHost.Content = content;
        if (content is ScrollViewer scroll) scroll.ScrollToTop();
        for (int i = 0; i < tuningTabs.Count; i++)
        {
            tuningTabs[i].Background = i == tab ? SelectedColor : ControlColor;
            tuningTabs[i].BorderBrush = i == tab ? AccentColor : BorderColor;
        }
    }
    Grid dashboard = null!;
    StackPanel dashboardSelectors = null!;
    string dashboardSelectorKey = "";
    void RefreshDashboardSelectors()
    {
        var connected = sessions.Sessions.Where(s => s.Bridge.PhysicalConnected).Take(4).ToArray();
        var key = string.Join("|", connected.Select(s => s.Path)) + "|selected:" + sessions.Selected?.Path + "|" + settings.Mode + "|" + settings.Theme;
        if (key != dashboardSelectorKey)
        {
            dashboardSelectorKey = key;
            dashboardSelectors.Children.Clear();
            foreach (var session in connected)
            {
                var model = ControllerRegistry.Resolve(session.Path).Model;
                var name = model.StartsWith("DualShock 4", StringComparison.OrdinalIgnoreCase) ? "DualShock 4" :
                    model.StartsWith("DualShock 3", StringComparison.OrdinalIgnoreCase) ? "DualShock 3" :
                    model.StartsWith("DualSense", StringComparison.OrdinalIgnoreCase) ? "DualSense" :
                    model.StartsWith("Xbox", StringComparison.OrdinalIgnoreCase) ? "Xbox" : model;
                var button = FlatMenuButton((session == sessions.Selected ? "✓  " : "") + name, () => SelectSession(session.Path), adaptive:true);
                button.FontSize = 13; button.Padding = new Thickness(12,7,12,7);
                button.Background = SelectedColor;
                button.Foreground = session == sessions.Selected ? AccentColor : TextColor;
                button.ToolTip = model + " | " + ControllerRegistry.Resolve(session.Path).Connection + " | " + session.Path;
                dashboardSelectors.Children.Add(button);
            }
        }
        dashboardSelectors.Visibility = connected.Length > 0 && ReferenceEquals(pageHost.Content, dashboard) ? Visibility.Visible : Visibility.Collapsed;
        dashboardSelectors.IsEnabled = !starting && !stopping;
    }
    StackPanel stickTuning = null!;
    StackPanel advancedTuning = null!;
    ScrollViewer stickScroll = null!, advancedScroll = null!;
    Border sidebar = null!;
    Action? leavePage;
    Action? leaveCurve;
    bool stopping, starting, menuOpen, discovering;
    Border menuShade = null!;
    readonly TranslateTransform menuSlide = new(-330, 0);
    void SetMenu(bool open)
    {
        menuOpen = open;
        sidebar.Visibility = Visibility.Visible;
        menuShade.Visibility = Visibility.Visible;
        var duration = TimeSpan.FromMilliseconds(230);
        var slide = new System.Windows.Media.Animation.DoubleAnimation(open ? 0 : -330, duration) { EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } };
        slide.Completed += (_,_) => { if (!menuOpen) { sidebar.Visibility = Visibility.Collapsed; menuShade.Visibility = Visibility.Collapsed; } };
        menuSlide.BeginAnimation(TranslateTransform.XProperty, slide);
        sidebar.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(open ? 1 : 0, duration));
        menuShade.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(open ? .45 : 0, duration));
    }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    static void UseDarkCaption(Window window)
    {
        void RefreshCaption()
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(window).Handle;
            int enabled = AppTheme.Light ? 0 : 1;
            if (DwmSetWindowAttribute(hwnd, 20, ref enabled, sizeof(int)) != 0)
                DwmSetWindowAttribute(hwnd, 19, ref enabled, sizeof(int));
            int caption = AppTheme.Light ? 0x00F9F4F1 : 0x00080808, text = AppTheme.Light ? 0x00402C20 : 0x00F2F2F2;
            DwmSetWindowAttribute(hwnd, 35, ref caption, sizeof(int));
            DwmSetWindowAttribute(hwnd, 36, ref text, sizeof(int));
        }
        window.SourceInitialized += (_, _) => RefreshCaption();
        AppTheme.Changed += RefreshCaption;
        window.Closed += (_,_)=>AppTheme.Changed -= RefreshCaption;
    }

    Button FlatMenuButton(string label, Action action, bool close = false, bool adaptive = false)
    {
        const string markup = """
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
            <Grid Background="Transparent">
                <Border x:Name="Highlight" Background="#A0681818" CornerRadius="9" Opacity="0"/>
                <ContentPresenter Margin="{TemplateBinding Padding}" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="Center" RecognizesAccessKey="True"/>
            </Grid>
            <ControlTemplate.Triggers>
                <Trigger Property="IsMouseOver" Value="True">
                    <Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName="Highlight" Storyboard.TargetProperty="Opacity" To="1" Duration="0:0:0.18"/></Storyboard></BeginStoryboard></Trigger.EnterActions>
                    <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName="Highlight" Storyboard.TargetProperty="Opacity" To="0" Duration="0:0:0.18"/></Storyboard></BeginStoryboard></Trigger.ExitActions>
                </Trigger>
                <Trigger Property="IsKeyboardFocused" Value="True"><Setter Property="Foreground" Value="#FF7777"/></Trigger>
                <Trigger Property="IsPressed" Value="True"><Setter Property="Foreground" Value="#FFAAAA"/></Trigger>
            </ControlTemplate.Triggers>
        </ControlTemplate>
        """;
        var templateMarkup = adaptive ? markup.Replace("Background=\"#A0681818\"", "Background=\"{TemplateBinding Background}\"") : markup;
        var b = new Button { Content=label, Template=(ControlTemplate)XamlReader.Parse(AppTheme.Markup(templateMarkup)), Background=Brushes.Transparent, BorderThickness=new Thickness(0), Foreground=TextColor, FontSize=close?23:17, Padding=close?new Thickness(0):new Thickness(16,13,16,13), HorizontalContentAlignment=close?HorizontalAlignment.Center:HorizontalAlignment.Left, Cursor=System.Windows.Input.Cursors.Hand, Margin=close?new Thickness(0):new Thickness(2,3,2,3) };
        if(close) {
            b.Width=36; b.Height=36; b.ToolTip="Close";
            b.Content=new System.Windows.Shapes.Path { Data=Geometry.Parse("M 1,1 L 15,15 M 15,1 L 1,15"), Stroke=TextColor, StrokeThickness=1.8, StrokeStartLineCap=PenLineCap.Round, StrokeEndLineCap=PenLineCap.Round, Width=16, Height=16, Stretch=Stretch.Uniform, HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center };
            System.Windows.Automation.AutomationProperties.SetName(b,"Close");
        }
        b.Click += (_,_)=>action();
        return b;
    }

    void ShowAux(string title, UIElement content, double width=720, double height=560)
    {
        var window = new Window { Title=title, Owner=this, Width=width, Height=height, MaxHeight=SystemParameters.WorkArea.Height, WindowStartupLocation=WindowStartupLocation.CenterOwner, WindowStyle=WindowStyle.None, AllowsTransparency=true, ResizeMode=ResizeMode.NoResize, Background=Brushes.Transparent, Foreground=TextColor, ShowInTaskbar=false };
        var frame = new Border { Margin=new Thickness(12), CornerRadius=new CornerRadius(16), Background=RGB("#141414"), BorderBrush=RGB("#494040"), BorderThickness=new Thickness(1), Effect=new System.Windows.Media.Effects.DropShadowEffect { BlurRadius=20, ShadowDepth=2, Opacity=.45 } };
        var layout=new DockPanel(); frame.Child=layout;
        var header=new DockPanel { Margin=new Thickness(18,10,12,8) }; DockPanel.SetDock(header,Dock.Top); layout.Children.Add(header);
        var close=FlatMenuButton("×",window.Close,true); DockPanel.SetDock(close,Dock.Right); header.Children.Add(close);
        var caption=Text(title,16,TextColor,true); header.Children.Add(caption);
        caption.MouseLeftButtonDown+=(_,e)=>{if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed) window.DragMove();};
        var separator=new Border { Height=1, Background=BorderColor, Margin=new Thickness(16,0,16,0) }; DockPanel.SetDock(separator,Dock.Top); layout.Children.Add(separator);
        layout.Children.Add(content is SettingsPage or FirstLaunchWizard ? content : Scroll(content)); window.Content=frame;
        window.PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape){window.Close();e.Handled=true;}};
        window.ShowDialog();
    }
    AppSettings settings=AppSettings.Load();
    System.Windows.Forms.NotifyIcon? tray;
    bool exitRequested;
    readonly Line aimLine=new(){X1=200,Y1=200,Stroke=AccentColor,StrokeThickness=1.5,IsHitTestVisible=false};
    readonly Polyline trail=new(){Stroke=AccentColor,StrokeThickness=1,Opacity=.55,IsHitTestVisible=false};
    int trailStick=-1;
    void OpenSettings()=>ShowAux("BANGPad - Settings",new SettingsPage(settings,ApplySettings,OpenFirstLaunch),940,690);
    void OpenFirstLaunch()
    {
        ShowAux("BANGPad - First Launch Setup", new FirstLaunchWizard(settings, ApplySettings), 900, 680);
    }
    async Task ApplySettings(AppSettings next){if(next.StartWithWindows!=settings.StartWithWindows)await AppSettings.Startup(next.StartWithWindows);next.Save();settings=next;AppTheme.Apply(settings);if(Content is FrameworkElement root)AppTheme.ScaleRoot(root);Topmost=settings.AlwaysOnTop;if(!settings.AutoReconnect)reconnectWanted=false;if(!settings.RememberController){rememberedPath=null;try{File.Delete(ControllerPreferencePath);}catch{}}}
    void RestoreTray(){if(closingApp)return;Show();WindowState=WindowState.Normal;Activate();if(tray!=null)tray.Visible=false;}
    void HideTray(){if(closingApp||tray==null)return;tray.Visible=true;Hide();if(settings.Notifications)tray.ShowBalloonTip(1500,"BANGPad","Running in the background",System.Windows.Forms.ToolTipIcon.Info);}
    void InitTray(){tray=new System.Windows.Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!)??System.Drawing.SystemIcons.Application,Text="BANGPad"};var menu=new System.Windows.Forms.ContextMenuStrip();menu.Items.Add("Open BANGPad",null,(_,_)=>Dispatcher.Invoke(RestoreTray));menu.Items.Add("Exit",null,(_,_)=>Dispatcher.Invoke(()=>{if(closingApp)return;exitRequested=true;Close();}));tray.ContextMenuStrip=menu;tray.DoubleClick+=(_,_)=>Dispatcher.Invoke(RestoreTray);}
    void SaveBounds(){if(!settings.RememberWindow)return;var b=RestoreBounds;if(b.IsEmpty||!double.IsFinite(b.X)||!double.IsFinite(b.Y)||b.Width<MinWidth||b.Height<MinHeight)return;try{settings=settings with{X=b.X,Y=b.Y,Width=b.Width,Height=b.Height};settings.Save();}catch{}}
    async Task CheckRelease(){try{using var http=new System.Net.Http.HttpClient{Timeout=TimeSpan.FromSeconds(8)};http.DefaultRequestHeaders.UserAgent.ParseAdd("BANGPad/" + AppVersion.Package);using var doc=JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/Doshino/BANGPad/releases?per_page=100"));foreach(var release in doc.RootElement.EnumerateArray()){if(release.GetProperty("draft").GetBoolean())continue;var tag=release.GetProperty("tag_name").GetString()??"";if(AppVersion.IsNewerRelease(tag)&&!closingApp&&settings.CheckUpdates){MessageBox.Show("New release available: "+tag+"\nhttps://github.com/Doshino/BANGPad/releases","BANGPad");break;}}}catch{}}
    void OpenAbout() {
        var panel=new StackPanel{Margin=new Thickness(24)};
        var hero=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};hero.Children.Add(AppTheme.Logo(88));
        var title=Text("BANGPad",30,AccentColor,true);title.HorizontalAlignment=HorizontalAlignment.Center;hero.Children.Add(title);
        var version=Text(AppVersion.Display + " | " + AppStorage.Edition,13,MutedColor);version.HorizontalAlignment=HorizontalAlignment.Center;hero.Children.Add(version);panel.Children.Add(hero);
        var info=new StackPanel();info.Children.Add(Text("Precision without compromise",19,TextColor,true));info.Children.Add(new TextBlock{Text="Controller customization, directional deadzones, calibration, response curves and virtual output.",Foreground=MutedColor,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,12)});info.Children.Add(Text("Developed by Doshino  •  HIDMaestro & HidHide",13,MutedColor));
        panel.Children.Add(new Border{Child=info,Background=RGB("#191919"),BorderBrush=RGB("#383838"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(18),Margin=new Thickness(0,18,0,12)});
        var links=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};links.Children.Add(AppTheme.ActionButton("↗  GitHub",()=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://github.com/Doshino/BANGPad"){UseShellExecute=true});}catch(Exception ex){MessageBox.Show(ex.Message);}}));links.Children.Add(AppTheme.ActionButton("♧  Community / Discord",OpenCommunity));panel.Children.Add(links);ShowAux("About BANGPad",panel,620,490);
    }
    void CloseTuning() { CloseCurve(); var close=leaveTuning; leaveTuning=null; close?.Invoke(); }
    Action? leaveTuning;
    void OpenCleanup() { CloseTuning(); if(!bridge.PhysicalConnected) { SetTuningContent(stickScroll, 0); MessageBox.Show("Connect a controller first."); return; } var panel=new CalibrationWindow(bridge, SaveSelectedCalibration); leaveTuning=panel.Dispose; SetTuningContent(panel, 3); }

    void CloseCurve() { var close = leaveCurve; leaveCurve = null; close?.Invoke(); }
    UIElement TuningNavigation()
    {
        var row=new UniformGrid { Columns=2, Margin=new Thickness(0,4,0,8) };
        precisionModeButton=MakeButton("Precision Tuning", () => { if(embeddedTriggers != null) { CloseTuning(); SetTuningContent(stickScroll, 0); } });
        triggerModeButton=MakeButton("Trigger Tuning", OpenTriggers);
        foreach(var button in new[]{precisionModeButton,triggerModeButton}) { button.FontWeight=FontWeights.SemiBold; button.Padding=new Thickness(5,6,5,6); button.MinHeight=34; row.Children.Add(button); }
        return row;
    }
    void OpenTriggers()
    {
        if (!ReferenceEquals(pageHost.Content, dashboard)) ShowDashboard();
        SetMenu(false);
        if (embeddedTriggers != null) return;
        CloseTuning();
        embeddedTriggers = new TriggerPage(() => bridge, TextColor, MutedColor, AccentColor, PanelColor, BorderColor, (i,t) => { bridge.SetTunings(TriggerSynchronization.Edit(bridge.Tunings,i,t,linkTriggers)); RefreshProfileStatus(); }, () => HistoryStep(false), () => HistoryStep(true), SelectedColor, ControlColor, () => linkTriggers, source => { bridge.SetTunings(TriggerSynchronization.Copy(bridge.Tunings,source)); RefreshProfileStatus(); }, source => { linkTriggers = !linkTriggers; if(linkTriggers) { bridge.SetTunings(TriggerSynchronization.Copy(bridge.Tunings,source)); RefreshProfileStatus(); } });
        SetTuningContent(embeddedTriggers, -1);
    }
    void OpenButtonMapping() { var panel = new ButtonMappingPage(() => bridge, () => physicalModel, TextColor, MutedColor, AccentColor, PanelColor, BorderColor, ControlColor, () => sessions.Sessions.Where(s => s.Bridge.PhysicalConnected).Take(4).Select(s => (s.Path, ControllerRegistry.Resolve(s.Path).Model, s == sessions.Selected)).ToArray(), SelectSession, () => !starting && !stopping && !closingApp, RefreshProfileStatus, HistoryStep); ShowPage(panel, panel.Dispose); }
    void OpenVibration()
    {
        var target=bridge;
        if(!target.VibrationAvailable){MessageBox.Show("Connect a supported DualShock 4 first.");return;}
        var panel=new StackPanel{Margin=new Thickness(20,12,20,12)};
        Border Card(UIElement child)=>new(){Child=child,Background=PanelColor,BorderBrush=BorderColor,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(14),Margin=new Thickness(0,0,0,10)};
        StackPanel Section(string title){var s=new StackPanel();s.Children.Add(Text(title,17,TextColor,true));return s;}
        Slider Gain(int value,int min=0,int max=100,int step=1)=>new(){Minimum=min,Maximum=max,Value=value,TickFrequency=step,IsSnapToTickEnabled=true,Margin=new Thickness(0,5,0,5)};
        Button VButton(string name,Action action){var b=MakeButton(name,action);b.Margin=new Thickness(3);b.Padding=new Thickness(8,7,8,7);return b;}
        var header=new DockPanel{Margin=new Thickness(0,0,0,12)};
        var initial=target.MotorTuning;
        var enabled=VButton("",()=>{});DockPanel.SetDock(enabled,Dock.Right);header.Children.Add(enabled);
        var title=Section("Vibration Tuning");title.Children.Add(Text("Customize game rumble and test your physical motors",12,MutedColor));header.Children.Add(title);panel.Children.Add(header);
        bool active=initial.Enabled,linked=false,editing=false;
        var device=Section(physicalModel);var battery=Text("",13,MutedColor);device.Children.Add(Text(physicalConnection,13,MutedColor));device.Children.Add(battery);var profileLabel=Text("",13,MutedColor);device.Children.Add(profileLabel);panel.Children.Add(Card(device));
        var motors=new UniformGrid{Columns=2};panel.Children.Add(motors);
        var gainL=Gain(initial.Left);var gainR=Gain(initial.Right);
        var rings=new System.Windows.Shapes.Path[2];var values=new TextBlock[2];
        for(int i=0;i<2;i++){
            var s=new StackPanel();var dial=new Grid{Width=104,Height=104,HorizontalAlignment=HorizontalAlignment.Center};
            dial.Children.Add(new System.Windows.Shapes.Ellipse{Stroke=ControlColor,StrokeThickness=7,Margin=new Thickness(6)});
            var arc=new System.Windows.Shapes.Path{Stroke=AccentColor,StrokeThickness=7,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};rings[i]=arc;dial.Children.Add(arc);
            var value=Text("",23,TextColor,true);value.HorizontalAlignment=HorizontalAlignment.Center;value.VerticalAlignment=VerticalAlignment.Center;values[i]=value;dial.Children.Add(value);s.Children.Add(dial);
            var label=Text(i==0?"Left Motor":"Right Motor",15,TextColor,true);label.HorizontalAlignment=HorizontalAlignment.Center;s.Children.Add(label);
            var sub=Text(i==0?"Low Frequency":"High Frequency",12,MutedColor);sub.HorizontalAlignment=HorizontalAlignment.Center;s.Children.Add(sub);s.Children.Add(i==0?gainL:gainR);
            var card=Card(s);card.Margin=new Thickness(i==0?0:5,0,i==0?5:0,10);motors.Children.Add(card);
        }
        var presetButtons=new List<(Button Button,int Value)>();
        var options=new DockPanel();var link=VButton("",()=>{});DockPanel.SetDock(link,Dock.Left);options.Children.Add(link);var reset=VButton("Restore Defaults",()=>Preset(100,true));DockPanel.SetDock(reset,Dock.Right);options.Children.Add(reset);panel.Children.Add(options);
        var presets=new UniformGrid{Columns=4,Margin=new Thickness(0,5,0,10)};
        foreach(var pair in new[]{("Off",0),("Light",25),("Medium",50),("Full",100)}){int v=pair.Item2;var btn=VButton($"{pair.Item1} · {v}%",()=>Preset(v));presets.Children.Add(btn);presetButtons.Add((btn,v));}panel.Children.Add(presets);
        void Apply(){if(editing)return;target.MotorTuning=new(active,(int)gainL.Value,(int)gainR.Value);if(target==bridge)RefreshProfileStatus();enabled.Content=active?"Game Vibration: Enabled":"Game Vibration: Disabled";enabled.Background=active?SelectedColor:ControlColor;link.Content=linked?"Link Motors: ON":"Link Motors: OFF";link.Background=linked?SelectedColor:ControlColor;
            for(int i=0;i<2;i++){int v=(int)(i==0?gainL.Value:gainR.Value);values[i].Text=v+"%";double angle=Math.Min(359.99,active?v*3.6:0)*Math.PI/180;var g=new StreamGeometry();using(var ctx=g.Open()){ctx.BeginFigure(new Point(52,6),false,false);if(angle>0)ctx.ArcTo(new Point(52+46*Math.Sin(angle),52-46*Math.Cos(angle)),new Size(46,46),0,angle>Math.PI,SweepDirection.Clockwise,true,false);}g.Freeze();rings[i].Data=g;}
            foreach(var item in presetButtons)item.Button.Background=gainL.Value==item.Value&&gainR.Value==item.Value?SelectedColor:ControlColor;
        }
        void Change(bool left){if(editing)return;editing=true;if(linked){if(left)gainR.Value=gainL.Value;else gainL.Value=gainR.Value;}editing=false;Apply();}
        void Preset(int v,bool restore=false){editing=true;gainL.Value=gainR.Value=v;if(restore){active=true;linked=false;}editing=false;Apply();}
        gainL.ValueChanged+=(_,_)=>Change(true);gainR.ValueChanged+=(_,_)=>Change(false);enabled.Click+=(_,_)=>{active=!active;Apply();};link.Click+=(_,_)=>{linked=!linked;Change(true);};
        var live=Section("Live Rumble Preview");var meters=new UniformGrid{Columns=2};live.Children.Add(meters);var meterText=new TextBlock[4];var bars=new Border[4];
        for(int i=0;i<4;i++){var s=new StackPanel{Margin=new Thickness(0,4,10,4)};meterText[i]=Text("",12,MutedColor);s.Children.Add(meterText[i]);var track=new Grid{Height=7};track.Children.Add(new Border{Background=ControlColor,CornerRadius=new CornerRadius(4)});var fill=new Border{Background=i<2?MutedColor:AccentColor,CornerRadius=new CornerRadius(4),HorizontalAlignment=HorizontalAlignment.Left,Width=0};bars[i]=fill;track.Children.Add(fill);s.Children.Add(track);meters.Children.Add(s);}panel.Children.Add(Card(live));
        void RefreshRumble(){if(target==bridge){var current=target.MotorTuning;if(current!=new VibrationTuning(active,(int)gainL.Value,(int)gainR.Value)){editing=true;active=current.Enabled;gainL.Value=current.Left;gainR.Value=current.Right;linked=false;editing=false;Apply();}profileLabel.Text=profiles==null?"Profile unavailable":$"Active Profile: {profiles.Active.Name} · {(profiles.Active.Pair==bridge.Tunings?"Saved":"Unsaved")}";}var p=target.MotorPreview;int P(byte v)=>(v*100+127)/255;int[] vals={P(p.InputLeft),P(p.InputRight),P(p.OutputLeft),P(p.OutputRight)};string[] names={"Left game input","Right game input","Left tuned output","Right tuned output"};for(int i=0;i<4;i++){int v=target.VibrationAvailable?vals[i]:0;meterText[i].Text=$"{names[i]} · {v}%";if(bars[i].Parent is Grid track)bars[i].Width=track.ActualWidth*v/100;}battery.Text=target.VibrationAvailable?target.Battery.Display:"Controller disconnected";}
        var manual=Section("Manual Vibration Test");manual.Children.Add(Text("Independent of game tuning",12,MutedColor));
        Slider TestSlider(string name,int value,int min,int max,int step,string unit){var s=Gain(value,min,max,step);var label=Text(name+" · "+value+unit,13,TextColor);manual.Children.Add(label);manual.Children.Add(s);s.ValueChanged+=(_,_)=>label.Text=name+" · "+(int)s.Value+unit;return s;}
        var left=TestSlider("Left motor",100,0,100,1,"%");var right=TestSlider("Right motor",100,0,100,1,"%");var duration=TestSlider("Duration",1000,500,3000,500," ms");var feedback=Text("Ready",13,MutedColor);int revision=0;
        async Task Run(bool l,bool r){int id=++revision;try{feedback.Text="Testing...";await target.TestVibration(l?(int)left.Value:0,r?(int)right.Value:0,(int)duration.Value);if(id==revision)feedback.Text="Finished";}catch(Exception ex){if(id==revision)feedback.Text=ex.Message;}}
        var actions=new UniformGrid{Columns=2};actions.Children.Add(VButton("Test Left Motor",()=>{_=Run(true,false);}));actions.Children.Add(VButton("Test Right Motor",()=>{_=Run(false,true);}));actions.Children.Add(VButton("Test Both Motors",()=>{_=Run(true,true);}));actions.Children.Add(VButton("Stop Vibration",()=>{revision++;target.StopVibration();feedback.Text="Stopped";}));manual.Children.Add(actions);manual.Children.Add(feedback);panel.Children.Add(Card(manual));
        var alerts=Section("Battery Notifications");var alertToggle=VButton(settings.LowBatteryAlerts?"Low Battery Alert: ON":"Low Battery Alert: OFF",()=>{});alerts.Children.Add(alertToggle);var threshold=Gain(Math.Clamp(settings.LowBatteryThreshold,5,50),5,50,5);var thresholdLabel=Text($"Battery Threshold · {(int)threshold.Value}%",13,TextColor);alerts.Children.Add(thresholdLabel);alerts.Children.Add(threshold);threshold.IsEnabled=settings.LowBatteryAlerts;void SaveAlerts(bool on,int level){try{var next=settings with {LowBatteryAlerts=on,LowBatteryThreshold=level};next.Save();settings=next;alertToggle.Content=on?"Low Battery Alert: ON":"Low Battery Alert: OFF";threshold.IsEnabled=on;thresholdLabel.Text=$"Battery Threshold · {level}%";if(!on)batteryAlerted.Clear();}catch(Exception ex){MessageBox.Show(ex.Message);}}alertToggle.Click+=(_,_)=>SaveAlerts(!settings.LowBatteryAlerts,(int)threshold.Value);threshold.ValueChanged+=(_,_)=>SaveAlerts(settings.LowBatteryAlerts,(int)threshold.Value);panel.Children.Add(Card(alerts));
        var rumbleTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};rumbleTimer.Tick+=(_,_)=>RefreshRumble();Apply();RefreshRumble();ShowPage(Scroll(panel),()=>{rumbleTimer.Stop();revision++;target.StopVibration();});rumbleTimer.Start();
    }
    void OpenBindStudio() { var page = new BindStudioPage(TextColor, MutedColor, AccentColor, PanelColor, BorderColor, ControlColor, SelectedColor, () => sessions.Sessions.Where(s => s.Bridge.PhysicalConnected).Take(4).Select(s => (s.Path, ControllerRegistry.Resolve(s.Path).Model, s == sessions.Selected)).ToArray(), SelectSession, () => !starting && !stopping && !closingApp, () => bridge, () => profiles?.Active.Binds ?? Array.Empty<SavedBind>(), value => { if(profiles==null || sessions.Selected==null)throw new InvalidOperationException("Connect a controller first."); profiles.SaveBinds(value); bridge.SetBindLibrary(profiles.Active.Binds); }); ShowPage(page, page.Dispose); }
    void ShowDashboard() { LeavePage(); pageHost.Content = dashboard; }
    void LeavePage() { CloseTuning(); var close = leavePage; leavePage = null; close?.Invoke(); pageHost.Content = null; if (stickTuning != null) SetTuningContent(stickScroll, 0); }
    void ShowPage(UIElement page, Action? cleanup = null) { LeavePage(); pageHost.Content = page; leavePage = cleanup; SetMenu(false); }

    void OpenCalibration() { if (!bridge.PhysicalConnected) { MessageBox.Show("Connect a controller first."); return; } var panel = new CalibrationWindow(bridge, SaveSelectedCalibration); ShowPage(panel, panel.Dispose); }
    void OpenCommunity() { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://discord.gg/My2Dyr3SbV") { UseShellExecute = true }); } catch (Exception ex) { MessageBox.Show(ex.Message); } }

    ProfileManager? idleProfiles;
    readonly Dictionary<ControllerSession,ControllerConfiguration> configurations = new();
    ControllerConfiguration? selectedConfiguration => sessions.Selected is {} selected && configurations.TryGetValue(selected,out var config) ? config : null;
    ProfileManager? profiles => selectedConfiguration?.Profiles ?? idleProfiles;
    void SaveSelectedCalibration(CalibrationSettings next) { if(selectedConfiguration is {} config) config.SaveCalibration(next); else next.Save(); }
    Button? quickProfiles;
    Popup? profilePopup;
    Popup? outputPopup;
    readonly List<StickPair> idleUndo=new(), idleRedo=new();
    List<StickPair> undoHistory => selectedConfiguration?.Undo ?? idleUndo;
    List<StickPair> redoHistory => selectedConfiguration?.Redo ?? idleRedo;
    StickPair? historyPair;
    bool historyBusy;
    bool linkSticks;
    bool linkTriggers;
    Button? linkSticksButton;
    void SetStickTuning(int stick, Tuning tuning)
    {
        bridge.SetTunings(StickSynchronization.Edit(bridge.Tunings, stick, tuning, linkSticks));
    }
    void CopyStick(int source)
    {
        bridge.SetTunings(StickSynchronization.Copy(bridge.Tunings, source));
        Load(); RefreshProfileStatus();
    }
    void ToggleStickLink()
    {
        linkSticks = !linkSticks;
        if (linkSticks) CopyStick(selectedStick);
        else RefreshButtons();
    }

    Button? undoButton, redoButton;
    void TrackHistory() {
        var now=bridge.Tunings;
        if(!historyBusy && historyPair!=null && historyPair!=now) { undoHistory.Add(historyPair); if(undoHistory.Count>100) undoHistory.RemoveAt(0); redoHistory.Clear(); }
        historyPair=now;
        if(undoButton!=null) undoButton.IsEnabled=undoHistory.Count>0;
        if(redoButton!=null) redoButton.IsEnabled=redoHistory.Count>0;
    }
    void HistoryStep(bool redo) {
        CloseTuning(); var from=redo?redoHistory:undoHistory; var to=redo?undoHistory:redoHistory;
        if(from.Count==0)return; historyBusy=true;
        try { to.Add(bridge.Tunings); var next=from[^1]; from.RemoveAt(from.Count-1); bridge.SetTunings(next); if (next.Left != next.Right) linkSticks = false; if(next.LeftTrigger != next.RightTrigger) linkTriggers = false; Load(); RefreshProfileStatus(); }
        finally { historyBusy=false; }
    }
    void RefreshQuickProfiles() {
        if(profiles==null || quickProfiles==null)return;
        var label=profiles.Active.Name + (profiles.Active.Pair != bridge.Tunings ? " *" : "");
        if(quickProfiles.Content is not Grid grid)
        {
            grid=new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(18)});
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(18)});
            var name=new TextBlock{TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
            Grid.SetColumn(name,1); grid.Children.Add(name);
            var arrow=new TextBlock{Text="▾",HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            Grid.SetColumn(arrow,2); grid.Children.Add(arrow);
            quickProfiles.Content=grid;
        }
        ((TextBlock)grid.Children[0]).Text=label;
        quickProfiles.ToolTip=profiles.Active.Name + (profiles.Active.Pair != bridge.Tunings ? " (unsaved)" : "");
    }
    void OpenQuickProfiles() {
        if(profiles==null || quickProfiles==null)return;
        if(profilePopup?.IsOpen==true){profilePopup.IsOpen=false;return;}
        var list=new StackPanel();
        list.Children.Add(new TextBlock{Text="SWITCH PROFILE",Foreground=MutedColor,FontSize=11,Margin=new Thickness(14,8,8,8)});
        foreach(var p in System.Linq.Enumerable.ThenBy(System.Linq.Enumerable.OrderByDescending(profiles.Data.Profiles,p=>profiles.IsFavorite(p.Id)),p=>p.Name)) {
            var row=FlatMenuButton((p.Id==profiles.Active.Id?"✓  ":"    ")+(profiles.IsFavorite(p.Id)?"★  ":"")+p.Name,()=>{if(profilePopup!=null)profilePopup.IsOpen=false;try{if(p.Id!=profiles.Active.Id)ActivateProfile(p.Id);}catch(Exception ex){MessageBox.Show(ex.Message);}finally{RefreshQuickProfiles();}});
            row.FontSize=14; row.ToolTip=p.Name;
            row.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            var content=new Grid();
            content.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(32)});
            content.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            content.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(32)});
            var active=new TextBlock{Text=p.Id==profiles.Active.Id?"✓":"",VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            content.Children.Add(active);
            var name=new TextBlock{Text=p.Name,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
            Grid.SetColumn(name,1);content.Children.Add(name);
            var favorite=new TextBlock{Text=profiles.IsFavorite(p.Id)?"★":"",VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            Grid.SetColumn(favorite,2);content.Children.Add(favorite);
            row.Content=content;
            list.Children.Add(row);
        }
        list.Children.Add(new Border{Height=1,Background=BorderColor,Margin=new Thickness(10,5,10,5)});
        list.Children.Add(FlatMenuButton("Manage profiles  →",()=>{if(profilePopup!=null)profilePopup.IsOpen=false;LoadProfile();}));
        profilePopup=new Popup{PlacementTarget=quickProfiles,Placement=PlacementMode.Top,VerticalOffset=-7,AllowsTransparency=true,PopupAnimation=PopupAnimation.Fade,StaysOpen=false,Child=new Border{Width=280,Padding=new Thickness(8),CornerRadius=new CornerRadius(12),Background=RGB("#F51A1718"),BorderBrush=RGB("#503033"),BorderThickness=new Thickness(1),Child=new ScrollViewer{Content=list,MaxHeight=420,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}}};
        profilePopup.IsOpen=true;
    }

    readonly TextBlock curveStatus = new();
    string physicalModel = "";
    string physicalConnection = "";



    readonly Canvas plot = new()
    {
        Width = 400,
        Height = 400,
        ClipToBounds = true
    };

    readonly Canvas geometryLayer = new()
    {
        Width = 400,
        Height = 400,
        IsHitTestVisible = false
    };

    readonly Ellipse rawDot = new()
    {
        Width = 8,
        Height = 8,
        Fill = TextColor,
        IsHitTestVisible = false
    };

    readonly Ellipse outputDot = new()
    {
        Width = 13,
        Height = 13,
        Stroke = AccentColor,
        StrokeThickness = 2,
        Fill = Brushes.Transparent,
        IsHitTestVisible = false
    };

    readonly TextBlock status = new();
    readonly TextBlock calibrationStatus = new();
    readonly TextBlock metrics = new();
    long lastPerformanceRefresh;
    readonly TextBlock rawValues = new();
    readonly TextBlock outputValues = new();

    readonly Dictionary<string, Slider> sliders = new();
    readonly Dictionary<string, TextBox> values = new();
    readonly Dictionary<string, Button> outerButtons = new();
    readonly Dictionary<string, Button> innerButtons = new();

    readonly Dictionary<string, Grid> sliderRows = new();

    Button leftStickButton = null!;
    Button rightStickButton = null!;

    Button advancedYButton = null!;
    Button advancedXButton = null!;
    Button invertXButton = null!, invertYButton = null!;

    int selectedStick = 0;

    bool loading = true;

    bool advancedY = false;
    bool advancedX = false;

    string selectedOuter = "Default";
    Button? customEditButton;
    string selectedInner = "Disabled";

    Tuning? lastGeometry;

    readonly DispatcherTimer timer = new()
    {
        Interval = TimeSpan.FromMilliseconds(16)
    };

    Tuning Current =>
        selectedStick == 0
            ? bridge.Left
            : bridge.Right;

    // ==========================================
    // WINDOW
    // ==========================================

    public MainWindow(bool firstLaunch = false)
    {
        Title = "BANGPad - " + AppVersion.Display;
        UseDarkCaption(this);
        Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/BANGPad.png"));

        Width = 1450;
        Height = 850;

        MinWidth = 1100;
        MinHeight = 700;

        WindowStartupLocation =
            WindowStartupLocation.CenterScreen;

        Background = BackgroundColor;
        Foreground = TextColor;

        FontFamily = new FontFamily("Segoe UI");
        FontSize = 13;

        try { bridge.Calibration = CalibrationSettings.Load(); }
        catch (Exception ex) { MessageBox.Show("Calibration ignored: " + ex.Message); }
        try { idleProfiles = new ProfileManager(); bridge.SetTunings(idleProfiles.Active.Pair); }
        catch (Exception ex) { MessageBox.Show("Profiles unavailable: " + ex.Message); }
        CreateStyles();
        CreateInterface();

        Load();
        Topmost=settings.AlwaysOnTop;
        if(settings.RememberWindow && settings.Width is double w && settings.Height is double h && settings.X is double x && settings.Y is double y && double.IsFinite(w)&&double.IsFinite(h)&&double.IsFinite(x)&&double.IsFinite(y)&&w>=MinWidth&&h>=MinHeight&&x<SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-80&&y<SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-80&&x+w>SystemParameters.VirtualScreenLeft+80&&y+h>SystemParameters.VirtualScreenTop+80){WindowStartupLocation=WindowStartupLocation.Manual;Width=w;Height=h;Left=x;Top=y;}
        InitTray();StateChanged+=(_,_)=>{if(WindowState==WindowState.Minimized&&settings.MinimizeToTray)HideTray();};

        timer.Tick += (_, _) => Draw();

        timer.Start();

        Loaded += (_, _) => { if(firstLaunch){firstLaunch=false;OpenFirstLaunch();} if(settings.RememberController)LoadControllerPreference(); reconnectTimer.Tick += async (_, _) => { CheckBatteryAlerts(); await ReconnectSessions(); }; reconnectTimer.Start(); if(settings.AutoConnect)Connect(null,true); if(settings.StartMinimized){WindowState=WindowState.Minimized;} if(settings.CheckUpdates)_=CheckRelease(); };

        Closing += async (_, e) =>
        {
            if(closingApp){e.Cancel=!shutdownComplete;return;}
            if(settings.CloseToTray&&!exitRequested){e.Cancel=true;SaveBounds();HideTray();return;}
            CloseCurve();
            if (!ConfirmProfileChanges() || configurations.Any(kv => kv.Key != sessions.Selected && !ConfirmDeviceChanges(kv.Key, kv.Value))) { e.Cancel = true; exitRequested=false; return; }
            SaveBounds();tray?.Dispose();
            closingApp = true; reconnectWanted = false; reconnectTimer.Stop();
            LeavePage();
            timer.Stop();
            e.Cancel=true;
            while(starting || stopping) await Task.Delay(50);
            foreach(var output in outputs.Values) output.Dispose();
            await sessions.StopAllAsync();
            outputs.Clear();
            configurations.Clear();
            // Always defer the final Close until the original Closing event has returned.
            // StopAllAsync can complete synchronously (for example, with no sessions).
            _ = Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() =>
            {
                shutdownComplete = true;
                Close();
            }));
        };
    }

    // ==========================================
    // XAML STYLES
    // ==========================================

    void CreateStyles()
    {
        const string xaml = """
        <ResourceDictionary
            xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

            <Style TargetType="{x:Type Button}">

                <Setter Property="Background" Value="#202020"/>
                <Setter Property="Foreground" Value="#F2F2F2"/>
                <Setter Property="BorderBrush" Value="#383838"/>
                <Setter Property="BorderThickness" Value="1"/>
                <Setter Property="Padding" Value="12,9"/>
                <Setter Property="Cursor" Value="Hand"/>
                <Setter Property="HorizontalContentAlignment" Value="Center"/>
                <Setter Property="VerticalContentAlignment" Value="Center"/>

                <Setter Property="Template">
                    <Setter.Value>

                        <ControlTemplate TargetType="{x:Type Button}">

                            <Border
                                x:Name="ButtonBorder"
                                Background="{TemplateBinding Background}"
                                BorderBrush="{TemplateBinding BorderBrush}"
                                BorderThickness="{TemplateBinding BorderThickness}"
                                CornerRadius="5"
                                Padding="{TemplateBinding Padding}">

                                <ContentPresenter
                                    HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"
                                    VerticalAlignment="{TemplateBinding VerticalContentAlignment}"/>

                            </Border>

                            <ControlTemplate.Triggers>

                                <Trigger Property="IsMouseOver" Value="True">
                                    <Setter
                                        TargetName="ButtonBorder"
                                        Property="Opacity"
                                        Value="0.8"/>
                                </Trigger>

                                <Trigger Property="IsPressed" Value="True">
                                    <Setter
                                        TargetName="ButtonBorder"
                                        Property="Opacity"
                                        Value="0.6"/>
                                </Trigger>

                                <Trigger Property="IsEnabled" Value="False">
                                    <Setter Property="Opacity" Value="0.4"/>
                                </Trigger>

                            </ControlTemplate.Triggers>

                        </ControlTemplate>

                    </Setter.Value>
                </Setter>

            </Style>

            <Style x:Key="SliderDecreaseStyle"
                   TargetType="{x:Type RepeatButton}">

                <Setter Property="Focusable" Value="False"/>

                <Setter Property="Template">
                    <Setter.Value>

                        <ControlTemplate TargetType="{x:Type RepeatButton}">

                            <Grid Background="Transparent">

                                <Border
                                    Height="4"
                                    Background="#FF3333"
                                    CornerRadius="2"
                                    VerticalAlignment="Center"/>

                            </Grid>

                        </ControlTemplate>

                    </Setter.Value>
                </Setter>

            </Style>

            <Style x:Key="SliderIncreaseStyle"
                   TargetType="{x:Type RepeatButton}">

                <Setter Property="Focusable" Value="False"/>

                <Setter Property="Template">
                    <Setter.Value>

                        <ControlTemplate TargetType="{x:Type RepeatButton}">

                            <Grid Background="Transparent">

                                <Border
                                    Height="4"
                                    Background="#383838"
                                    CornerRadius="2"
                                    VerticalAlignment="Center"/>

                            </Grid>

                        </ControlTemplate>

                    </Setter.Value>
                </Setter>

            </Style>

            <Style TargetType="{x:Type Slider}">

                <Setter Property="Height" Value="28"/>

                <Setter Property="Template">
                    <Setter.Value>

                        <ControlTemplate TargetType="{x:Type Slider}">

                            <Grid Background="Transparent">

                                <Track
                                    x:Name="PART_Track"
                                    Orientation="{TemplateBinding Orientation}"
                                    Minimum="{TemplateBinding Minimum}"
                                    Maximum="{TemplateBinding Maximum}"
                                    Value="{Binding Value,
                                        RelativeSource={RelativeSource TemplatedParent},
                                        Mode=TwoWay}"
                                    IsDirectionReversed="{TemplateBinding IsDirectionReversed}">

                                    <Track.DecreaseRepeatButton>

                                        <RepeatButton
                                            Command="{x:Static Slider.DecreaseLarge}"
                                            Style="{StaticResource SliderDecreaseStyle}"/>

                                    </Track.DecreaseRepeatButton>

                                    <Track.Thumb>

                                        <Thumb
                                            Width="18"
                                            Height="18"
                                            Cursor="Hand">

                                            <Thumb.Template>

                                                <ControlTemplate TargetType="{x:Type Thumb}">

                                                    <Ellipse
                                                        Fill="#080808"
                                                        Stroke="#FF3333"
                                                        StrokeThickness="2"/>

                                                </ControlTemplate>

                                            </Thumb.Template>

                                        </Thumb>

                                    </Track.Thumb>

                                    <Track.IncreaseRepeatButton>

                                        <RepeatButton
                                            Command="{x:Static Slider.IncreaseLarge}"
                                            Style="{StaticResource SliderIncreaseStyle}"/>

                                    </Track.IncreaseRepeatButton>

                                </Track>

                            </Grid>

                        </ControlTemplate>

                    </Setter.Value>
                </Setter>

            </Style>

        </ResourceDictionary>
        """;

        Resources.MergedDictionaries.Add(
            (ResourceDictionary)XamlReader.Parse(AppTheme.Markup(xaml))
        );
    }

    // ==========================================
    // UI HELPERS
    // ==========================================

    TextBlock Text(
        string content,
        double size = 13,
        Brush? color = null,
        bool bold = false)
    {
        return new TextBlock
        {
            Text = content,
            FontSize = size,
            Foreground = color ?? TextColor,

            FontWeight = bold
                ? FontWeights.SemiBold
                : FontWeights.Normal,

            VerticalAlignment =
                VerticalAlignment.Center
        };
    }

    Border Card(UIElement child)
    {
        return new Border
        {
            Background = PanelColor,
            BorderBrush = BorderColor,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Child = child
        };
    }

    Button MakeButton(
        string content,
        Action action)
    {
        var button = new Button
        {
            Content = content,
            Margin = new Thickness(3)
        };

        button.Click += (_, _) => action();

        return button;
    }

    void Heading(Panel panel, string title)
    {
        panel.Children.Add(new Border
        {
            Background = ControlColor,
            CornerRadius = new CornerRadius(5),

            Padding = new Thickness(9, 5, 9, 5),

            Margin = new Thickness(0, 8, 0, 4),

            Child = Text(title, 13, TextColor, true)
        });
    }

    ScrollViewer Scroll(UIElement content)
    {
        var viewer = new ScrollViewer
        {
            Content = content,

            VerticalScrollBarVisibility =
                ScrollBarVisibility.Auto,

            HorizontalScrollBarVisibility =
                ScrollBarVisibility.Disabled
        };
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
        viewer.Resources[typeof(ScrollBar)] = (Style)XamlReader.Parse(AppTheme.Markup(scrollStyle));
        return viewer;
    }

    // ==========================================
    // MAIN INTERFACE
    // ==========================================

    void CreateInterface()
    {
        var root = new DockPanel
        {
            Margin = new Thickness(16)
        };

        var shell = new Grid(); shell.Children.Add(root); Content = shell; AppTheme.ScaleRoot(shell);

        // HEADER

        var header = new Grid
        {
            Margin = new Thickness(0, 0, 0, 8)
        };

        DockPanel.SetDock(header, Dock.Top);

        root.Children.Add(header);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal
        };

        actions.HorizontalAlignment = HorizontalAlignment.Right;
        actions.VerticalAlignment = VerticalAlignment.Center;

        header.Children.Add(actions);

        var nav = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
        header.Children.Add(nav);
        nav.Children.Add(MakeButton("☰", () => SetMenu(!menuOpen)));
        var homeButton = FlatMenuButton("Home", () =>
        {
            if (profilePopup != null) profilePopup.IsOpen = false;
            if (menuOpen) SetMenu(false);
            if (!ReferenceEquals(pageHost.Content, dashboard)) ShowDashboard();
        }, true);
        homeButton.Content = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M 2,9 L 10,2 L 18,9 M 4,8 L 4,18 L 8,18 L 8,12 L 12,12 L 12,18 L 16,18 L 16,8"),
            Stroke = TextColor, StrokeThickness = 1.7,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round, Width = 20, Height = 20, Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        homeButton.ToolTip = "Home / Dashboard";
        homeButton.Margin = new Thickness(2,0,6,0);
        System.Windows.Automation.AutomationProperties.SetName(homeButton, "Home / Dashboard");
        nav.Children.Add(homeButton);
        quickProfiles=FlatMenuButton("Profile  ▾",OpenQuickProfiles);
        quickProfiles.FontSize=14; quickProfiles.FontWeight=FontWeights.SemiBold;
        quickProfiles.Width=172; quickProfiles.Padding=new Thickness(10,9,10,9);
        quickProfiles.HorizontalContentAlignment=HorizontalAlignment.Stretch;

        undoButton=MakeButton("↶",()=>HistoryStep(false)); undoButton.ToolTip="Undo"; actions.Children.Add(undoButton);
        redoButton=MakeButton("↷",()=>HistoryStep(true)); redoButton.ToolTip="Redo"; actions.Children.Add(redoButton);

        var virtualButton = MakeButton(
            "Start",
            () => { }
        );

        virtualButton.IsEnabled = false;

        outputButton=virtualButton;
        outputButton.Click+=(_,_)=>ToggleSelectedOutput();

        outputTypeButton = MakeButton("Automatic (Native)  ▾", OpenOutputTypes);
        outputTypeButton.ToolTip = "Virtual controller type";
        actions.Children.Add(outputTypeButton);
        actions.Children.Add(virtualButton);


        // Centered branding shares the toolbar row.
        var branding = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        var logo = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        var logoMark = AppTheme.Logo(40); logoMark.Margin = new Thickness(0,0,10,0); logo.Children.Add(logoMark);
        logo.Children.Add(Text("BANG",32,AccentColor,true));
        logo.Children.Add(Text("Pad",32,TextColor,true));
        branding.Children.Add(logo);
        header.Children.Insert(0,branding);
        status.Text = "Searching for physical controller..."; status.Foreground = MutedColor;
        var connectionRow = new DockPanel { Margin = new Thickness(4,0,4,8), LastChildFill = true };
        dashboardSelectors = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        DockPanel.SetDock(dashboardSelectors,Dock.Right); connectionRow.Children.Add(dashboardSelectors);
        status.VerticalAlignment = VerticalAlignment.Center; status.TextTrimming = TextTrimming.CharacterEllipsis; connectionRow.Children.Add(status);
        DockPanel.SetDock(connectionRow,Dock.Top); root.Children.Add(connectionRow);

        // FOOTER: metrics and calibration left, profile right, version below.
        var footer = new DockPanel { Margin = new Thickness(4,8,4,0) };
        DockPanel.SetDock(footer,Dock.Bottom); root.Children.Add(footer);
        var version = Text(AppVersion.Display.ToUpperInvariant(),11,MutedColor);
        version.HorizontalAlignment = HorizontalAlignment.Right;
        DockPanel.SetDock(version,Dock.Bottom); footer.Children.Add(version);
        var footerRight = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        DockPanel.SetDock(footerRight,Dock.Right); footer.Children.Add(footerRight);
        var profileActions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        profileActions.Children.Add(quickProfiles);
        profileActions.Children.Add(MakeButton("Save Profile", () => { CloseCurve(); SaveProfile(); }));
        footerRight.Children.Add(profileActions);
        metrics.Foreground = MutedColor; metrics.TextWrapping = TextWrapping.Wrap;
        var footerLeft = new StackPanel { Margin = new Thickness(0,0,12,0) };
        metrics.Margin = new Thickness(0);
        footerLeft.Children.Add(metrics);
        calibrationStatus.Foreground = MutedColor;
        calibrationStatus.TextAlignment = TextAlignment.Left;
        calibrationStatus.Margin = new Thickness(0,4,0,0);
        footerLeft.Children.Add(calibrationStatus);
        footer.Children.Add(footerLeft);
        RefreshProfileStatus();

        // COLUMNS

        var columns = new Grid();

        columns.ColumnDefinitions.Add(
            new ColumnDefinition
            {
                Width = new GridLength(
                    1.1,
                    GridUnitType.Star
                )
            }
        );

        columns.ColumnDefinitions.Add(
            new ColumnDefinition
            {
                Width = new GridLength(165)
            }
        );

        columns.ColumnDefinitions.Add(
            new ColumnDefinition
            {
                Width = new GridLength(
                    1.25,
                    GridUnitType.Star
                )
            }
        );

        dashboard = columns;
        var body = new Grid(); root.Children.Add(body);
        body.Children.Add(pageHost); pageHost.Content = dashboard;
        var menu = new StackPanel();
        menuShade = new Border { Background=Brushes.Black, Opacity=0, Visibility=Visibility.Collapsed }; shell.Children.Add(menuShade); menuShade.MouseLeftButtonDown += (_,_)=>SetMenu(false);
        sidebar = new Border { Child=Scroll(menu), Background=AppTheme.SidebarGradient(), BorderBrush=RGB("#664444"), BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(18), Margin=new Thickness(12), Width=310, Opacity=0, HorizontalAlignment=HorizontalAlignment.Left, VerticalAlignment=VerticalAlignment.Stretch, Padding=new Thickness(16), Visibility=Visibility.Collapsed, RenderTransform=menuSlide };
        shell.Children.Add(sidebar);
        var menuHeader = new Grid { Margin=new Thickness(4,4,4,12), Height=36 };
        var menuClose = FlatMenuButton("×",()=>SetMenu(false),true);
        menuClose.HorizontalAlignment=HorizontalAlignment.Right; menuClose.VerticalAlignment=VerticalAlignment.Center; menuHeader.Children.Add(menuClose);
        menu.Children.Add(menuHeader);
        menu.Children.Add(new Border { Height=1, Background=RGB("#554F3030"), Margin=new Thickness(10,0,10,10) });
        void Nav(string label, Action action) { menu.Children.Add(FlatMenuButton(label,()=>{SetMenu(false);action();})); }
        Nav("⌂   Dashboard",ShowDashboard); Nav("▤   Presets / Profiles",LoadProfile);
        Nav("◇   Controller", OpenControllers);
        Nav("▦   Button Mapping", OpenButtonMapping);
        Nav("⚡   Bind Studio", OpenBindStudio);
        Nav("≋   Vibration", OpenVibration);
        Nav("◎   Calibration",OpenCalibration); Nav("∿   Performance",OpenPerformance); Nav("⚙   Settings",OpenSettings); Nav("♧   Community",OpenCommunity); Nav("ⓘ   About",OpenAbout);
        PreviewKeyDown += (_,e)=>{if(menuOpen && e.Key==System.Windows.Input.Key.Escape){SetMenu(false);e.Handled=true;}};


        // ======================================
        // LEFT PANEL
        // ======================================

        var visualPanel = new DockPanel();

        var visualTitle = Text(
            "DEADZONE VISUALIZER",
            15,
            TextColor,
            true
        );

        visualTitle.HorizontalAlignment =
            HorizontalAlignment.Center;

        DockPanel.SetDock(visualTitle, Dock.Top); visualPanel.Children.Add(visualTitle);

        var stickButtons = new UniformGrid
        {
            Columns = 2,
            Margin = new Thickness(0, 16, 0, 14)
        };

        leftStickButton = MakeButton(
            "LEFT STICK",
            () => SelectStick(0)
        );

        rightStickButton = MakeButton(
            "RIGHT STICK",
            () => SelectStick(1)
        );

        stickButtons.Children.Add(leftStickButton);
        stickButtons.Children.Add(rightStickButton);

        DockPanel.SetDock(stickButtons, Dock.Top); visualPanel.Children.Add(stickButtons);

        plot.Children.Add(geometryLayer);
        plot.Children.Add(trail);
        plot.Children.Add(aimLine);
        plot.Children.Add(rawDot);
        plot.Children.Add(outputDot);

        var plotContainer = new Border
        {
            Background = BackgroundColor,
            BorderBrush = BorderColor,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(5),

            Child = new Viewbox
            {
                Stretch = Stretch.Uniform,
                Child = plot
            }
        };



        var inputGrid = new UniformGrid
        {
            Columns = 2,
            Margin = new Thickness(0, 14, 0, 0)
        };

        var rawPanel = new StackPanel();

        rawPanel.Children.Add(
            Text("RAW INPUT", 11, MutedColor, true)
        );

        rawValues.Foreground = TextColor;
        rawValues.FontFamily = new FontFamily("Consolas");

        rawPanel.Children.Add(rawValues);

        var outPanel = new StackPanel();

        outPanel.Children.Add(
            Text("MODIFIED OUTPUT", 11, MutedColor, true)
        );

        outputValues.Foreground = AccentColor;
        outputValues.FontFamily = new FontFamily("Consolas");

        outPanel.Children.Add(outputValues);

        inputGrid.Children.Add(rawPanel);
        inputGrid.Children.Add(outPanel);

        DockPanel.SetDock(inputGrid, Dock.Bottom); visualPanel.Children.Add(inputGrid);
        visualPanel.Children.Add(plotContainer);

        var visualCard = Card(visualPanel);

        Grid.SetColumn(visualCard, 0);

        columns.Children.Add(visualCard);

        // ======================================
        // MIDDLE PANEL - OUTER SHAPE
        // ======================================

        var outerLayout = new DockPanel();
        var outerPanel = new UniformGrid { Rows=4, Columns=1 };

        var outerTitle = Text(
            "DEADZONE SHAPE",
            13,
            TextColor,
            true
        );

        outerTitle.HorizontalAlignment =
            HorizontalAlignment.Center;

        DockPanel.SetDock(outerTitle,Dock.Top); outerLayout.Children.Add(outerTitle); outerLayout.Children.Add(outerPanel);

        AddOuterShape(
            outerPanel,
            "Default",
            "Default"
        );

        AddOuterShape(
            outerPanel,
            "Circular",
            "Circular"
        );

        AddOuterShape(
            outerPanel,
            "Square",
            "Square"
        );

        var customShape = MakeButton("Custom Shape", () => { selectedOuter = "Custom"; RefreshButtons(); Update(); });
        var customContent=new StackPanel(); customContent.Children.Add(AppTheme.Logo(64));
        customContent.Children.Add(Text("Custom Shape",13,TextColor,true));
        customShape.Content=new Viewbox { Child=customContent, Stretch=Stretch.Uniform, StretchDirection=StretchDirection.DownOnly }; outerButtons["Custom"]=customShape; customShape.ToolTip="Activate custom outer shape";
        customShape.Margin=new Thickness(0);
        var customTile = new Grid { Margin=new Thickness(0,8,0,0) };
        customTile.Children.Add(customShape);
        var customEdit = FlatMenuButton("…", EditCustomShape, true, true);
        customEditButton = customEdit;
        customEdit.Background = RGB(selectedOuter == "Custom" ? "#A0808080" : "#A0681818");
        var dots = new StackPanel { Orientation=Orientation.Horizontal, HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center };
        for (int i=0; i<3; i++)
            dots.Children.Add(new System.Windows.Shapes.Ellipse { Width=4, Height=4, Fill=TextColor, Margin=new Thickness(i==0?0:3,0,0,0) });
        customEdit.Content = dots;
        customEdit.Width=32; customEdit.Height=30;
        customEdit.HorizontalAlignment=HorizontalAlignment.Right;
        customEdit.VerticalAlignment=VerticalAlignment.Top;
        customEdit.Margin=new Thickness(0,5,5,0);
        customEdit.ToolTip="Configure custom shape";
        System.Windows.Automation.AutomationProperties.SetName(customEdit,"Configure custom shape");
        customTile.Children.Add(customEdit);
        outerPanel.Children.Add(customTile);
        var outerCard = Card(outerLayout);

        outerCard.Margin =
            new Thickness(12, 0, 12, 0);

        Grid.SetColumn(outerCard, 1);

        columns.Children.Add(outerCard);

        // ======================================
        // RIGHT PANEL - PRECISION TUNING
        // ======================================

        var tuningLayout = new DockPanel();
        StackPanel tuningPanel;

        var tuningTitle = Text(
            "PRECISION TUNING",
            15,
            TextColor,
            true
        );

        tuningTitle.HorizontalAlignment =
            HorizontalAlignment.Center;

        DockPanel.SetDock(tuningTitle, Dock.Top);
        tuningLayout.Children.Add(tuningTitle);
        tuningModeTitle = tuningTitle;
        var tuningNavigation=TuningNavigation(); DockPanel.SetDock(tuningNavigation,Dock.Top); tuningLayout.Children.Add(tuningNavigation);

        var tabs = new UniformGrid { Columns = 4, Margin = new Thickness(0, 10, 0, 0) };
        stickTabs = tabs;
        DockPanel.SetDock(tabs, Dock.Top);
        tuningLayout.Children.Add(tabs);
        tabs.Children.Add(MakeButton("Stick Tuning", () => { CloseTuning(); SetTuningContent(stickScroll, 0); }));
        tabs.Children.Add(MakeButton("Advanced", () => { CloseTuning(); SetTuningContent(advancedScroll, 1); }));
        tabs.Children.Add(MakeButton("Response Curve", EditCurve));
        tabs.Children.Add(MakeButton("Stick Clean-up", OpenCleanup));
        foreach(Button tab in tabs.Children) {
            tuningTabs.Add(tab);
            string label=tab.Content?.ToString() ?? "";
            tab.FontSize=14; tab.FontWeight=FontWeights.SemiBold;
            tab.Padding=new Thickness(5,6,5,6); tab.Margin=new Thickness(2); tab.MinHeight=34;
            tab.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            tab.Content=new Viewbox { Stretch=Stretch.Uniform, StretchDirection=StretchDirection.DownOnly, Child=new TextBlock { Text=label, FontSize=14, FontWeight=FontWeights.SemiBold, TextWrapping=TextWrapping.NoWrap, TextAlignment=TextAlignment.Center } };
            tab.ToolTip=label;
            System.Windows.Automation.AutomationProperties.SetName(tab,label);
        }
        tuningLayout.Children.Add(tuningHost);
        stickTuning = new StackPanel(); advancedTuning = new StackPanel();
        tuningPanel = stickTuning;
        Heading(tuningPanel, "Directional Deadzones");

        // Y AXIS

        advancedYButton = AddAxisHeader(
            tuningPanel,
            "Y Axis",
            ToggleAdvancedY
        );

        AddSlider(
            tuningPanel,
            "Y",
            "Width",
            0,
            0.95
        );

        AddSlider(
            tuningPanel,
            "Up",
            "Upper Width",
            0,
            0.95
        );

        AddSlider(
            tuningPanel,
            "Down",
            "Lower Width",
            0,
            0.95
        );

        // X AXIS

        advancedXButton = AddAxisHeader(
            tuningPanel,
            "X Axis",
            ToggleAdvancedX
        );

        AddSlider(
            tuningPanel,
            "X",
            "Width",
            0,
            0.95
        );

        AddSlider(
            tuningPanel,
            "Left",
            "Left Width",
            0,
            0.95
        );

        AddSlider(
            tuningPanel,
            "Right",
            "Right Width",
            0,
            0.95
        );

        // INNER DEADZONE

        Heading(tuningPanel, "Inner Deadzone");

        var innerGrid = new UniformGrid
        {
            Columns = 5
        };

        AddInnerShape(
            innerGrid,
            "Disabled",
            "Disabled"
        );

        AddInnerShape(
            innerGrid,
            "Circular",
            "Circular"
        );

        AddInnerShape(
            innerGrid,
            "Quadrada",
            "Square"
        );

        AddInnerShape(
            innerGrid,
            "Cruz",
            "Cross"
        );

        AddInnerShape(
            innerGrid,
            "X",
            "X Shape"
        );

        tuningPanel.Children.Add(innerGrid);

        AddSlider(
            tuningPanel,
            "Center",
            "Inner Size",
            0,
            0.95
        );

        // OUTER DEADZONE

        Heading(tuningPanel, "Outer Deadzone");

        AddSlider(
            tuningPanel,
            "Outer",
            "Outer Threshold",
            0,
            0.95
        );

        // RESPONSE CURVE

        tuningPanel = advancedTuning;
        Heading(tuningPanel, "Stick Synchronization");
        var copyRow = new Grid();
        copyRow.ColumnDefinitions.Add(new ColumnDefinition());
        copyRow.ColumnDefinitions.Add(new ColumnDefinition());
        var copyLeft = MakeButton("Copy L → R", () => CopyStick(0));
        var copyRight = MakeButton("Copy R → L", () => CopyStick(1));
        Grid.SetColumn(copyRight, 1);
        copyRow.Children.Add(copyLeft); copyRow.Children.Add(copyRight);
        tuningPanel.Children.Add(copyRow);
        linkSticksButton = MakeButton("Link Sticks: OFF", ToggleStickLink);
        linkSticksButton.ToolTip = "Link both sticks using the currently selected stick. Calibration stays independent.";
        tuningPanel.Children.Add(linkSticksButton);
        Heading(tuningPanel, "Response Exponent");

        AddSlider(
            tuningPanel,
            "Curve",
            "Response Exponent",
            0.2,
            3
        );

        tuningPanel.Children.Add(curveStatus);
        

        Heading(tuningPanel, "Axis Sensitivity");
        AddSlider(tuningPanel, "SensitivityX", "Horizontal (X) %", 0, 200);
        AddSlider(tuningPanel, "SensitivityY", "Vertical (Y) %", 0, 200);
        tuningPanel.Children.Add(MakeButton("Reset Sensitivity", () => {
            var t = Current with { SensitivityX = 1, SensitivityY = 1 };
            SetStickTuning(selectedStick, t);
            Load(); RefreshProfileStatus();
        }));
        Heading(tuningPanel, "Axis Inversion");
        invertXButton = MakeButton("Invert X Axis", () => ToggleInversion(true));
        invertYButton = MakeButton("Invert Y Axis", () => ToggleInversion(false));
        var inversionRow = new Grid();
        inversionRow.ColumnDefinitions.Add(new ColumnDefinition());
        inversionRow.ColumnDefinitions.Add(new ColumnDefinition());
        Grid.SetColumn(invertYButton, 1);
        inversionRow.Children.Add(invertXButton);
        inversionRow.Children.Add(invertYButton);
        tuningPanel.Children.Add(inversionRow);
        Heading(tuningPanel, "Stick Rotation");
        AddSlider(tuningPanel, "Rotation", "Rotation Angle (°)", -180, 180);
        var rotationPresets = new Grid();
        foreach (int angle in new[] { -90, -45, 0, 45, 90 })
        {
            int column = rotationPresets.ColumnDefinitions.Count;
            rotationPresets.ColumnDefinitions.Add(new ColumnDefinition());
            var preset = MakeButton($"{angle}°", () => sliders["Rotation"].Value = angle);
            preset.Padding = new Thickness(2, 5, 2, 5);
            Grid.SetColumn(preset, column);
            rotationPresets.Children.Add(preset);
            rotationButtons[angle] = preset;
        }
        tuningPanel.Children.Add(rotationPresets);
        tuningPanel.Children.Add(MakeButton("Reset Rotation", () => sliders["Rotation"].Value = 0));
        Heading(tuningPanel, "Input Smoothing");
        AddSlider(tuningPanel, "Smoothing", "Smoothing Strength (%)", 0, 100);
        sliders["Smoothing"].ToolTip = "0% disables filtering. Higher values reduce oscillation but delay movement response.";
        var smoothingPresets = new Grid();
        foreach (var preset in new[] { ("Off", 0), ("Low", 20), ("Medium", 50), ("High", 80) })
        {
            int column = smoothingPresets.ColumnDefinitions.Count;
            smoothingPresets.ColumnDefinitions.Add(new ColumnDefinition());
            var button = MakeButton(preset.Item1, () => sliders["Smoothing"].Value = preset.Item2);
            button.Padding = new Thickness(2, 5, 2, 5);
            Grid.SetColumn(button, column);
            smoothingPresets.Children.Add(button);
        }
        tuningPanel.Children.Add(smoothingPresets);
        tuningPanel.Children.Add(MakeButton("Reset Smoothing", () => sliders["Smoothing"].Value = 0));
        tuningPanel.Children.Add(
            MakeButton("Reset Settings", ResetSettings)
        );

        foreach (var panel in new[] { stickTuning, advancedTuning })
        {
            void Compact(Panel p) { foreach (UIElement child in p.Children) { if (child is Button b) { b.Padding = new Thickness(6,4,6,4); b.Margin = new Thickness(2); } else if (child is Panel nested) Compact(nested); } }
            Compact(panel);
        }
        stickScroll = Scroll(stickTuning); advancedScroll = Scroll(advancedTuning);
        SetTuningContent(stickScroll, 0);
        var tuningCard = Card(tuningLayout);

        Grid.SetColumn(tuningCard, 2);

        columns.Children.Add(tuningCard);
    }

    // ==========================================
    // OUTER SHAPE BUTTONS
    // ==========================================

    void AddOuterShape(
        Panel panel,
        string key,
        string title)
    {
        var content = new StackPanel
        {
            HorizontalAlignment =
                HorizontalAlignment.Center
        };

        var preview = new Canvas
        {
            Width = 76,
            Height = 76,
            Margin = new Thickness(0, 0, 0, 8)
        };

        Shape outline;

        if (key == "Square")
        {
            outline = new Rectangle
            {
                Width = 60,
                Height = 60,
                Stroke = AccentColor,
                StrokeThickness = 2
            };
        }
        else
        {
            outline = new Ellipse
            {
                Width = 60,
                Height = 60,
                Stroke = key == "Default"
                    ? MutedColor
                    : AccentColor,

                StrokeThickness = 2
            };

            if (key == "Default")
            {
                outline.StrokeDashArray =
                    new DoubleCollection { 3, 3 };
            }
        }

        Canvas.SetLeft(outline, 8);
        Canvas.SetTop(outline, 8);

        preview.Children.Add(outline);

        preview.Children.Add(new Line
        {
            X1 = 38,
            Y1 = 4,
            X2 = 38,
            Y2 = 72,
            Stroke = GridColor
        });

        preview.Children.Add(new Line
        {
            X1 = 4,
            Y1 = 38,
            X2 = 72,
            Y2 = 38,
            Stroke = GridColor
        });

        content.Children.Add(preview);

        var label = Text(title, 13, TextColor, true);

        label.HorizontalAlignment =
            HorizontalAlignment.Center;

        content.Children.Add(label);

        var button = new Button
        {
            Content = new Viewbox { Child=content, Stretch=Stretch.Uniform, StretchDirection=StretchDirection.DownOnly },
            Margin = new Thickness(0, 8, 0, 0)
        };

        button.Click += (_, _) =>
        {
            selectedOuter = key;

            RefreshButtons();
            Update();
        };

        outerButtons[key] = button;

        panel.Children.Add(button);
    }

    // ==========================================
    // INNER SHAPE BUTTONS
    // ==========================================

    void AddInnerShape(
        Panel panel,
        string key,
        string title)
    {
        var button = MakeButton(title, () =>
        {
            selectedInner = key;

            RefreshButtons();
            RefreshVisibility();
            Update();
        });

        innerButtons[key] = button;

        panel.Children.Add(button);
    }

    // ==========================================
    // ADVANCED AXIS CONTROLS
    // ==========================================

    Button AddAxisHeader(
        Panel panel,
        string title,
        Action action)
    {
        var row = new DockPanel
        {
            Margin = new Thickness(0, 8, 0, 0)
        };

        var button = MakeButton(
            "Advanced",
            action
        );

        button.FontSize = 13;

        button.Padding =
            new Thickness(9, 5, 9, 5);

        DockPanel.SetDock(button, Dock.Right);

        row.Children.Add(button);

        row.Children.Add(
            Text(title, 14, TextColor, true)
        );

        panel.Children.Add(row);

        return button;
    }

    void ToggleAdvancedY()
    {
        loading = true;

        advancedY = !advancedY;

        if (advancedY)
        {
            sliders["Up"].Value =
                sliders["Y"].Value;

            sliders["Down"].Value =
                sliders["Y"].Value;
        }
        else
        {
            sliders["Y"].Value =
                (sliders["Up"].Value +
                 sliders["Down"].Value) / 2;
        }

        loading = false;

        RefreshVisibility();
        RefreshButtons();
        Update();
    }

    void ToggleAdvancedX()
    {
        loading = true;

        advancedX = !advancedX;

        if (advancedX)
        {
            sliders["Left"].Value =
                sliders["X"].Value;

            sliders["Right"].Value =
                sliders["X"].Value;
        }
        else
        {
            sliders["X"].Value =
                (sliders["Left"].Value +
                 sliders["Right"].Value) / 2;
        }

        loading = false;

        RefreshVisibility();
        RefreshButtons();
        Update();
    }

    // ==========================================
    // SLIDERS
    // ==========================================

    void AddSlider(
        Panel panel,
        string key,
        string title,
        double minimum,
        double maximum)
    {
        var container = new Grid { Margin = new Thickness(0, 3, 0, 3) };
        container.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(135) });
        container.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        container.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var number = new TextBox
        {
            Text = "0.000",
            Foreground = AccentColor,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 13,
            Width = 78,
            Background = ControlColor,
            BorderBrush = BorderColor,
            Padding = new Thickness(4),
            TextAlignment = TextAlignment.Right
        };

        AppTheme.StyleInput(number);
        number.Width=82;number.MinHeight=27;number.FontSize=15;number.Padding=new Thickness(3,1,3,1);number.TextAlignment=TextAlignment.Center;
        Grid.SetColumn(number, 2);
        number.Margin = new Thickness(8,0,0,0);
        container.Children.Add(number);
        var sliderLabel = Text(title, 12);
        sliderLabel.TextWrapping = TextWrapping.Wrap;
        container.Children.Add(sliderLabel);

        var slider = new Slider
        {
            Minimum = minimum,
            Maximum = maximum,
            TickFrequency = (key.StartsWith("Sensitivity") || (key == "Rotation" || key == "Smoothing")) ? 1 : 0.001,
            SmallChange = (key.StartsWith("Sensitivity") || (key == "Rotation" || key == "Smoothing")) ? 1 : 0.005,
            LargeChange = (key.StartsWith("Sensitivity") || (key == "Rotation" || key == "Smoothing")) ? 10 : 0.05,
            IsSnapToTickEnabled = (key == "Rotation" || key == "Smoothing"),
            IsMoveToPointEnabled = true
        };

        sliders[key] = slider;
        values[key] = number;
        sliderRows[key] = container;

        slider.ValueChanged += (_, _) =>
        {
            if (key == "Rotation") foreach (var entry in rotationButtons) { entry.Value.Background = entry.Key == slider.Value ? SelectedColor : ControlColor; entry.Value.BorderBrush = entry.Key == slider.Value ? AccentColor : BorderColor; }
            number.Text =
                slider.Value.ToString((key.StartsWith("Sensitivity") || key == "Rotation" || key == "Smoothing") ? "F0" : "F3", System.Globalization.CultureInfo.InvariantCulture);

            Update();
        };

        void CommitNumber() {
            string input = number.Text.Trim().Replace(',', '.');
            if (double.TryParse(input, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) && double.IsFinite(v))
                slider.Value = Math.Clamp(Math.Round(v, (key == "Rotation" || key == "Smoothing") ? 0 : 3), minimum, maximum);
            number.Text = slider.Value.ToString((key.StartsWith("Sensitivity") || key == "Rotation" || key == "Smoothing") ? "F0" : "F3", System.Globalization.CultureInfo.InvariantCulture);
        }
        number.LostKeyboardFocus += (_, _) => CommitNumber();
        number.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { CommitNumber(); e.Handled = true; } else if (e.Key == System.Windows.Input.Key.Escape) { number.Text = slider.Value.ToString((key.StartsWith("Sensitivity") || key == "Rotation" || key == "Smoothing") ? "F0" : "F3", System.Globalization.CultureInfo.InvariantCulture); e.Handled = true; } };
        Grid.SetColumn(slider, 1);
        slider.VerticalAlignment = VerticalAlignment.Center;
        container.Children.Add(slider);

        panel.Children.Add(container);
    }

    // ==========================================
    // VISIBILITY
    // ==========================================

    void RefreshVisibility()
    {
        sliderRows["Y"].Visibility =
            advancedY
                ? Visibility.Collapsed
                : Visibility.Visible;

        sliderRows["Up"].Visibility =
            advancedY
                ? Visibility.Visible
                : Visibility.Collapsed;

        sliderRows["Down"].Visibility =
            advancedY
                ? Visibility.Visible
                : Visibility.Collapsed;

        sliderRows["X"].Visibility =
            advancedX
                ? Visibility.Collapsed
                : Visibility.Visible;

        sliderRows["Left"].Visibility =
            advancedX
                ? Visibility.Visible
                : Visibility.Collapsed;

        sliderRows["Right"].Visibility =
            advancedX
                ? Visibility.Visible
                : Visibility.Collapsed;

        sliderRows["Center"].Visibility =
            selectedInner == "Disabled"
                ? Visibility.Collapsed
                : Visibility.Visible;

        advancedYButton.Content =
            advancedY
                ? "Advanced ▲"
                : "Advanced ▼";

        advancedXButton.Content =
            advancedX
                ? "Advanced ▲"
                : "Advanced ▼";
    }

    void ToggleInversion(bool horizontal)
    {
        var t = Current;
        t = horizontal ? t with { InvertX = !t.InvertX } : t with { InvertY = !t.InvertY };
        SetStickTuning(selectedStick, t);
        Load(); RefreshProfileStatus();
    }

    void RefreshButtons()
    {
        if (sliders.TryGetValue("Rotation", out var rotation)) foreach (var entry in rotationButtons) { entry.Value.Background = entry.Key == rotation.Value ? SelectedColor : ControlColor; entry.Value.BorderBrush = entry.Key == rotation.Value ? AccentColor : BorderColor; }
        if (linkSticksButton != null)
        {
            linkSticksButton.Content = linkSticks ? "Link Sticks: ON" : "Link Sticks: OFF";
            linkSticksButton.Background = linkSticks ? SelectedColor : ControlColor;
            linkSticksButton.BorderBrush = linkSticks ? AccentColor : BorderColor;
        }
        if (invertXButton != null && invertYButton != null)
        {
            var t = Current;
            invertXButton.Content = t.InvertX ? "Invert X: ON" : "Invert X: OFF";
            invertYButton.Content = t.InvertY ? "Invert Y: ON" : "Invert Y: OFF";
            invertXButton.Background = t.InvertX ? SelectedColor : ControlColor;
            invertYButton.Background = t.InvertY ? SelectedColor : ControlColor;
            invertXButton.BorderBrush = t.InvertX ? AccentColor : BorderColor;
            invertYButton.BorderBrush = t.InvertY ? AccentColor : BorderColor;
        }
        if (customEditButton != null) customEditButton.Background = RGB(selectedOuter == "Custom" ? "#A0808080" : "#A0681818");
        leftStickButton.Background =
            selectedStick == 0
                ? SelectedColor
                : ControlColor;

        rightStickButton.Background =
            selectedStick == 1
                ? SelectedColor
                : ControlColor;

        advancedYButton.Background =
            advancedY
                ? SelectedColor
                : ControlColor;

        advancedXButton.Background =
            advancedX
                ? SelectedColor
                : ControlColor;

        foreach (var item in outerButtons)
        {
            bool selected =
                item.Key == selectedOuter;

            item.Value.Background =
                selected
                    ? SelectedColor
                    : ControlColor;

            item.Value.BorderBrush =
                selected
                    ? AccentColor
                    : BorderColor;
        }

        foreach (var item in innerButtons)
        {
            bool selected =
                item.Key == selectedInner;

            item.Value.Background =
                selected
                    ? SelectedColor
                    : ControlColor;

            item.Value.BorderBrush =
                selected
                    ? AccentColor
                    : BorderColor;
        }
    }

    // ==========================================
    // SETTINGS
    // ==========================================

    void SelectStick(int index)
    {
        if (selectedStick == index) return;
        if (embeddedTriggers != null) { selectedStick = index; Load(); return; }
        bool curve = leaveCurve != null, cleanup = leaveTuning != null;
        bool advanced = ReferenceEquals(tuningHost.Content, advancedScroll);
        CloseTuning();
        selectedStick = index;
        Load();
        if (curve) EditCurve();
        else if (cleanup) OpenCleanup();
        else SetTuningContent(advanced ? advancedScroll : stickScroll, advanced ? 1 : 0);
    }

    void Load()
    {
        loading = true;

        var t = Current;

        selectedOuter = t.OuterShape;

        selectedInner =
            t.Center == 0
                ? "Disabled"
                : t.Shape;

        advancedY =
            t.AdvancedY ||
            Math.Abs(t.Up - t.Down) > 0.00001;

        advancedX =
            t.AdvancedX ||
            Math.Abs(t.Left - t.Right) > 0.00001;

        sliders["Y"].Value =
            (t.Up + t.Down) / 2;

        sliders["X"].Value =
            (t.Left + t.Right) / 2;

        sliders["Up"].Value = t.Up;
        sliders["Down"].Value = t.Down;

        sliders["Left"].Value = t.Left;
        sliders["Right"].Value = t.Right;

        sliders["Center"].Value = t.Center;
        sliders["Outer"].Value = t.Outer;
        sliders["Curve"].Value = t.Curve;
        sliders["SensitivityX"].Value = t.SensitivityX * 100;
        sliders["SensitivityY"].Value = t.SensitivityY * 100;
        sliders["Rotation"].Value = t.Rotation;
        sliders["Smoothing"].Value = t.Smoothing;
        RefreshCurveStatus();

        foreach (var item in sliders)
        {
            values[item.Key].Text =
                item.Value.Value.ToString((item.Key.StartsWith("Sensitivity") || item.Key == "Rotation" || item.Key == "Smoothing") ? "F0" : "F3", System.Globalization.CultureInfo.InvariantCulture);
        }

        RefreshButtons();
        RefreshVisibility();

        lastGeometry = null;

        loading = false;
    }

    void Update()
    {
        if (loading ||
            !sliders.ContainsKey("Y") ||
            !sliders.ContainsKey("Up") ||
            !sliders.ContainsKey("Down") ||
            !sliders.ContainsKey("X") ||
            !sliders.ContainsKey("Left") ||
            !sliders.ContainsKey("Right") ||
            !sliders.ContainsKey("Center") ||
            !sliders.ContainsKey("Outer") ||
            !sliders.ContainsKey("Curve") ||
            !sliders.ContainsKey("SensitivityX") ||
            !sliders.ContainsKey("SensitivityY") ||
            !sliders.ContainsKey("Rotation") ||
            !sliders.ContainsKey("Smoothing"))
            return;

        double V(string key) =>
            sliders[key].Value;

        double up =
            advancedY ? V("Up") : V("Y");

        double down =
            advancedY ? V("Down") : V("Y");

        double left =
            advancedX ? V("Left") : V("X");

        double right =
            advancedX ? V("Right") : V("X");

        var tuning = new Tuning(
            Shape: selectedInner,
            Center: V("Center"),
            Up: up,
            Down: down,
            Left: left,
            Right: right,
            Outer: V("Outer"),
            Curve: V("Curve"),
            OuterShape: selectedOuter,
            AdvancedY: advancedY,
            AdvancedX: advancedX,
            CustomCurve: Current.CustomCurve,
            CustomBoundary: Current.CustomBoundary,
            SensitivityX: V("SensitivityX") / 100,
            SensitivityY: V("SensitivityY") / 100,
            InvertX: Current.InvertX,
            InvertY: Current.InvertY,
            Rotation: V("Rotation"),
            Smoothing: V("Smoothing")
        );

        SetStickTuning(selectedStick, tuning);
        RefreshProfileStatus();
    }

    void RefreshCurveStatus()
    {
        bool custom = Current.CustomCurve != null;
        curveStatus.Text = custom ? "Custom curve active" : "Exponent curve active";
        curveStatus.Foreground = AccentColor;
        sliders["Curve"].IsEnabled = !custom;
        values["Curve"].IsEnabled = !custom;
    }

    void EditCustomShape()
    {
        CloseTuning();
        var original=Current; int stick=selectedStick; bool applied=false;
        void Set(Tuning t) { SetStickTuning(stick, t); lastGeometry=null; RefreshProfileStatus(); }
        var editor=new CustomShapeEditor(original.CustomBoundary ?? CustomShape.Circle,
            shape=>Set(original with { OuterShape="Custom", CustomBoundary=shape }),
            ()=>applied=true);
        ShowAux("Custom Shape — "+(stick==0?"Left Stick":"Right Stick"),editor,900,760);
        if(!applied) Set(original);
        Load();
    }

    void EditCurve()
    {
        var original = Current;
        int stick = selectedStick;
        void Preview(ResponseCurve? curve)
        {
            var t = (stick == 0 ? bridge.Left : bridge.Right) with { CustomCurve = curve };
            SetStickTuning(stick, t);
            RefreshProfileStatus();
        }
        CloseTuning();
        original = Current;
        ResponseCurveWindow? editor = null;
        void Finish(bool apply) { leaveCurve = null; editor?.Dispose(); if (!apply) { var t = stick == 0 ? bridge.Left : bridge.Right; t = t with { CustomCurve = original.CustomCurve }; SetStickTuning(stick, t); } Load(); SetTuningContent(stickScroll, 0); }
        editor = new ResponseCurveWindow(original, stick == 0 ? "Left Stick" : "Right Stick", Preview, () => bridge.Latest, stick == 1, Finish);
        leaveCurve = () => Finish(false);
        SetTuningContent(editor, 2);
    }

    void ResetSettings()
    {
        var tuning = new Tuning(
            Shape: "Disabled",
            OuterShape: "Default"
        );

        SetStickTuning(selectedStick, tuning);

        Load();
        RefreshProfileStatus();
    }

    // ==========================================
    // PROFILES
    // ==========================================

    void RefreshProfileStatus()
    {
        TrackHistory(); RefreshQuickProfiles();
    }

    bool ConfirmDeviceChanges(ControllerSession session, ControllerConfiguration config)
    {
        if(config.Profiles.Active.Pair == session.Bridge.Tunings) return true;
        var result = MessageBox.Show(this, "Save changes for " + ControllerRegistry.Resolve(session.Path).Model + "?", "Profiles", MessageBoxButton.YesNoCancel);
        if(result == MessageBoxResult.Cancel) return false;
        try { if(result == MessageBoxResult.Yes) config.Profiles.Save(session.Bridge.Tunings); return true; } catch(Exception ex) { MessageBox.Show(ex.Message); return false; }
    }
    bool ConfirmProfileChanges()
    {
        if (profiles == null || profiles.Active.Pair == bridge.Tunings) return true;
        var result = MessageBox.Show(this, "Save changes to the active profile?", "Profiles", MessageBoxButton.YesNoCancel);
        if (result == MessageBoxResult.Cancel) return false;
        if (result == MessageBoxResult.No) return true;
        try { profiles.Save(bridge.Tunings); RefreshProfileStatus(); return true; }
        catch (Exception ex) { MessageBox.Show(ex.Message); return false; }
    }

    void SaveProfile()
    {
        try { if (profiles == null) throw new InvalidOperationException("Profiles unavailable."); profiles.Save(bridge.Tunings); RefreshProfileStatus(); }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }

    bool ActivateProfile(Guid id)
    {
        CloseTuning();
        if (profiles == null || !ConfirmProfileChanges()) return false;
        linkSticks = false;
        linkTriggers = false;
        profiles.Activate(id);
        bridge.SetTunings(profiles.Active.Pair);
        bridge.SetBindLibrary(profiles.Active.Binds);
        undoHistory.Clear(); redoHistory.Clear(); historyPair=bridge.Tunings;
        Load(); RefreshProfileStatus(); return true;
    }

    void LoadProfile()
    {
        if (profiles == null) { MessageBox.Show("Profiles unavailable."); return; }
        ShowPage(new ProfileWindow(profiles, () => bridge.Tunings, ActivateProfile, SaveProfile, RefreshProfileStatus));
        RefreshProfileStatus();
    }

    // ==========================================
    // PHYSICAL CONTROLLER
    // ==========================================

    string? SelectController(string[] paths)
    {
        var dialog = new Window { Title = "Select controller", Owner = this,
            Width = 560, Height = 320, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = BackgroundColor, Foreground = TextColor };
        UseDarkCaption(dialog);
        var panel = new DockPanel { Margin = new Thickness(16) };
        var confirm = MakeButton("Connect selected controller", () => dialog.DialogResult = true);
        DockPanel.SetDock(confirm, Dock.Bottom);
        panel.Children.Add(confirm);
        var list = new ListBox { Background = ControlColor, Foreground = TextColor };
        for (int i = 0; i < paths.Length; i++)
        {
            var adapter = ControllerRegistry.Resolve(paths[i]);
            list.Items.Add($"{i + 1}. {adapter.Model} | {adapter.Connection}");
        }
        list.SelectedIndex = 0;
        panel.Children.Add(list);
        dialog.Content = panel;
        return dialog.ShowDialog() == true && list.SelectedIndex >= 0
            ? paths[list.SelectedIndex] : null;
    }

    readonly HashSet<string> batteryAlerted=new(StringComparer.OrdinalIgnoreCase);
    void CheckBatteryAlerts(){if(closingApp||tray==null)return;var live=sessions.Sessions.Where(s=>s.Bridge.PhysicalConnected).ToArray();batteryAlerted.RemoveWhere(path=>!live.Any(s=>s.Path==path));if(!settings.LowBatteryAlerts){batteryAlerted.Clear();return;}int limit=Math.Clamp(settings.LowBatteryThreshold,5,50);foreach(var s in live){var b=s.Bridge.Battery;if(!b.Available)continue;if(b.Power!=BatteryPower.Discharging||b.Percent>limit){batteryAlerted.Remove(s.Path);continue;}if(batteryAlerted.Add(s.Path)){tray.Visible=true;tray.ShowBalloonTip(5000,"Low Controller Battery",$"{ControllerRegistry.Resolve(s.Path).Model}: ~{b.Percent}% battery remaining.",System.Windows.Forms.ToolTipIcon.Warning);}}}
    readonly DispatcherTimer reconnectTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    bool closingApp, reconnectWanted, shutdownComplete;
    readonly HashSet<string> manuallyDisconnected = new(StringComparer.OrdinalIgnoreCase);
    string? rememberedPath;
    string ControllerPreferencePath => System.IO.Path.Combine(AppStorage.Folder, "controller.json");
    void LoadControllerPreference() { try { if(File.Exists(ControllerPreferencePath)) rememberedPath=JsonSerializer.Deserialize<string>(File.ReadAllText(ControllerPreferencePath)); } catch { } }
    void RememberController(string path) { rememberedPath=path; try { Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ControllerPreferencePath)!); File.WriteAllText(ControllerPreferencePath,JsonSerializer.Serialize(path)); } catch { } }
    void OpenControllers()
    {
        var panel=new ControllerPage(sessions,()=>starting||stopping,ConnectPath,SelectSession,DisconnectSession,ToggleSelectedOutput,()=>virtualOutput?.IsHidden==true,OpenHidHide,()=>settings,OpenSettings);
        ShowPage(panel,panel.Dispose);
    }
    void ConnectPath(string path)=>Connect(path);
    void RefreshSessionSelection()
    {
        linkSticks = false;
        linkTriggers = false;
        var selected=sessions.Selected;
        if(selected!=null){var adapter=ControllerRegistry.Resolve(selected.Path);physicalModel=adapter.Model;physicalConnection=adapter.Connection;}
        historyPair=bridge.Tunings;lastGeometry=null;trail.Points.Clear();
        Load();RefreshProfileStatus();
    }
    void SelectSession(string path)
    {
        if(starting||stopping||closingApp||sessions.Selected?.Path==path)return;
        CloseTuning();
        if(profilePopup!=null)profilePopup.IsOpen=false;
        if(outputPopup!=null)outputPopup.IsOpen=false;
        sessions.Select(path);RefreshSessionSelection();
    }
    void OpenOutputTypes()
    {
        if (outputPopup?.IsOpen == true) { outputPopup.IsOpen = false; return; }
        if (sessions.Selected is not {} session || selectedConfiguration is not {} config) return;
        if (profilePopup != null) profilePopup.IsOpen = false;
        var profile = ControllerRegistry.Resolve(session.Path).Profile;
        var current = VirtualOutputRegistry.Normalize(config.OutputChoice, profile);
        var list = new StackPanel();
        list.Children.Add(new TextBlock { Text = "VIRTUAL CONTROLLER", Foreground = MutedColor, FontSize = 11, Margin = new Thickness(12,8,8,6) });
        var advanced = new StackPanel { Visibility = Visibility.Collapsed };
        foreach (var choice in VirtualOutputRegistry.MainOptions.Concat(VirtualOutputRegistry.AdvancedOptions))
        {
            bool other = choice == VirtualOutputRegistry.Other;
            bool available = other || VirtualOutputRegistry.IsAvailable(choice, profile);
            var row = FlatMenuButton("", () => {
                if (other) { advanced.Visibility = advanced.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; return; }
                if (sessions.Selected != session) { if (outputPopup != null) outputPopup.IsOpen = false; return; }
                try { config.SaveOutputChoice(choice); session.Bridge.OutputChoice = choice; RefreshSessions(); }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
                finally { if (outputPopup != null) outputPopup.IsOpen = false; }
            }, adaptive: true);
            row.FontSize = 13;
            row.Padding = new Thickness(10,10,10,10);
            row.Background = SelectedColor;
            row.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            row.IsEnabled = available;
            row.Opacity = available ? 1 : 0.45;
            var content = new Grid();
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
            content.Children.Add(new TextBlock { Text = choice == current ? "✓" : "", Foreground = AccentColor, VerticalAlignment = VerticalAlignment.Center });
            var name = new TextBlock { Text = choice, Foreground = TextColor, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(name,1); content.Children.Add(name);
            if (other) { var arrow = new TextBlock { Text = "▾", Foreground = MutedColor }; Grid.SetColumn(arrow,2); content.Children.Add(arrow); }
            row.Content = content;
            if (available && VirtualOutputRegistry.CompatibilityNote(choice) is { } note) row.ToolTip = note;
            if (!available) { row.ToolTip = "Cross-model encoder not implemented yet"; ToolTipService.SetShowOnDisabled(row,true); }
            if (other) list.Children.Add(new Border { Height = 1, Background = BorderColor, Margin = new Thickness(8,4,8,4) });
            if (Array.IndexOf(VirtualOutputRegistry.AdvancedOptions, choice) >= 0) { row.Margin = new Thickness(18,0,0,0); advanced.Children.Add(row); }
            else list.Children.Add(row);
        }
        if (Array.IndexOf(VirtualOutputRegistry.AdvancedOptions, current) >= 0) advanced.Visibility = Visibility.Visible;
        list.Children.Add(advanced);
        outputPopup = new Popup { PlacementTarget = outputTypeButton, Placement = PlacementMode.Bottom, VerticalOffset = 7, AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade, StaysOpen = false,
            Child = new Border { Width = 260, Padding = new Thickness(7), CornerRadius = new CornerRadius(12), Background = PanelColor, BorderBrush = BorderColor, BorderThickness = new Thickness(1), Child = list } };
        outputPopup.IsOpen = true;
    }
    void ToggleSelectedOutput()
    {
        if(starting || stopping || closingApp) return;
        if(sessions.Selected is not {} selected || !outputs.TryGetValue(selected,out var output))return;
        output.ToggleOutput();
    }
    async void DisconnectSession(string path)
    {
        if(starting||stopping||closingApp)return;
        var session=Array.Find(sessions.Sessions,s=>string.Equals(s.Path,path,StringComparison.OrdinalIgnoreCase));if(session==null)return;
        bool selected=session==sessions.Selected;
        if(selected){CloseTuning();if(!ConfirmProfileChanges())return;if(pageHost.Content is not ControllerPage){LeavePage();pageHost.Content=dashboard;}}
        if(!selected && configurations.TryGetValue(session,out var config) && !ConfirmDeviceChanges(session,config))return;
        stopping=true;reconnectWanted=false;
        manuallyDisconnected.Add(path);
        try {if(outputs.Remove(session,out var output))output.Dispose();await sessions.RemoveAsync(path);configurations.Remove(session);if(selected)RefreshSessionSelection();}
        catch(Exception ex){MessageBox.Show(ex.Message);}finally{stopping=false;}
    }
    async void Connect(string? preferred=null,bool automatic=false)
    {
        if(closingApp||starting||stopping||discovering)return;
        discovering=true;
        try {
            var devices=await Task.Run(()=>Devices.Find());
            if(closingApp||starting||stopping)return;
            var available = devices.Where(p => !sessions.Sessions.Any(s => string.Equals(s.Path,p,StringComparison.OrdinalIgnoreCase))).ToArray();
            string[] candidates;
            if (automatic)
                candidates = available.Where(p => !manuallyDisconnected.Contains(p)).OrderByDescending(p => string.Equals(p,preferred??rememberedPath,StringComparison.OrdinalIgnoreCase)).ToArray();
            else
            {
                var path = Array.Find(available,p => string.Equals(p,preferred??rememberedPath,StringComparison.OrdinalIgnoreCase));
                if(path==null && preferred==null) path=available.Length==1?available[0]:available.Length>0?SelectController(available):null;
                candidates = path == null ? Array.Empty<string>() : new[]{path};
            }
            if(candidates.Length==0){if(sessions.Selected==null){status.Text="Select an available controller from Controllers.";if(automatic&&settings.AutoReconnect)reconnectWanted=true;}return;}
            starting=true;
            // Serialize authorization with UI-thread virtual output operations; avoid idle polling of HidHide.
            HidHideManager.Authorize();
            foreach(var path in candidates)
            {
                if(closingApp || sessions.Sessions.Length >= ControllerSessionManager.Capacity) break;
                // Preserve existing XInput identity safety restrictions.
                if(automatic && (sessions.Sessions.Any(s => ControllerRegistry.Resolve(s.Path) is XInputAdapter) ||
                    (sessions.Sessions.Length != 0 && ControllerRegistry.Resolve(path) is XInputAdapter))) continue;
                try { await ConnectCandidate(path); if(!automatic) manuallyDisconnected.Remove(path); }
                catch(Exception ex) { status.Text=ex.Message; if(!automatic) throw; }
            }
            reconnectWanted = automatic && sessions.Selected == null && settings.AutoReconnect;
        }catch(Exception ex){status.Text=ex.Message;if(!automatic)MessageBox.Show(ex.Message);}finally{starting=false;discovering=false;}
    }
    async Task ConnectCandidate(string path)
    {
        bool first=sessions.Selected==null;
        if(idleProfiles==null)throw new InvalidOperationException("Profiles unavailable.");
        var config=new ControllerConfiguration(path,idleProfiles,idleBridge.Calibration);
        var session=sessions.Add(path,config.Profiles.Active.Pair,config.Calibration);
        try
        {
            configurations.Add(session,config);
            session.Bridge.SetBindLibrary(config.Profiles.Active.Binds);
            session.Bridge.OutputChoice=VirtualOutputRegistry.Normalize(config.OutputChoice,ControllerRegistry.Resolve(path).Profile);
            var output=new VirtualOutput(session.Bridge,new Button()); output.SetPhysicalPath(path); outputs.Add(session,output);
            session.Start(); if(first)RefreshSessionSelection();
            for(int i=0;i<50&&!closingApp&&!session.Bridge.PhysicalConnected&&session.Running;i++)await Task.Delay(100);
            if(closingApp)return;
            if(!session.Bridge.PhysicalConnected)throw new InvalidOperationException(session.Error??"Controller connection failed.");
            if(settings.RememberController && first)RememberController(path);
            if(settings.AutoVirtual)output.ToggleOutput();
        }
        catch
        {
            if(outputs.Remove(session,out var output))output.Dispose();
            await sessions.RemoveAsync(path); configurations.Remove(session);
            if(first)RefreshSessionSelection();
            throw;
        }
    }
    async Task ReconnectSessions()
    {
        if(closingApp || starting || stopping || discovering) return;
        if(!settings.AutoReconnect) { if(settings.AutoConnect && sessions.Sessions.Length < ControllerSessionManager.Capacity) Connect(null,true); return; }
        var pending = sessions.Sessions.Where(s => !s.Running && !s.Bridge.PhysicalConnected).ToArray();
        if(pending.Length == 0) { if(settings.AutoConnect && sessions.Sessions.Length < ControllerSessionManager.Capacity) Connect(null,true); return; }
        discovering = true;
        try {
            var devices = await Task.Run(() => Devices.Find());
            if(closingApp || starting || stopping) return;
            pending = pending.Where(s => sessions.Sessions.Contains(s) && !s.Running && !s.Bridge.PhysicalConnected && devices.Any(p => string.Equals(p,s.Path,StringComparison.OrdinalIgnoreCase))).ToArray();
            starting = pending.Length != 0;
            foreach(var session in pending) {
                if(closingApp || !settings.AutoReconnect) break;
                if(!devices.Any(p => string.Equals(p,session.Path,StringComparison.OrdinalIgnoreCase))) continue;
                if(!outputs.TryGetValue(session,out var output)) continue;
                output.SuspendForReconnect();
                await session.StopAsync();
                if(closingApp) break;
                session.Start();
                for(int i=0;i<50 && !closingApp && session.Running && !session.Bridge.PhysicalConnected;i++) await Task.Delay(100);
                if(!closingApp && session.Bridge.PhysicalConnected) output.ResumeAfterReconnect();
            }
        } catch(Exception ex) { status.Text = "Reconnect: " + ex.Message; }
        finally { starting = false; discovering = false; }
        if(!closingApp && settings.AutoConnect && sessions.Sessions.Length < ControllerSessionManager.Capacity) Connect(null,true);
    }
    void RefreshSessions()
    {
        RefreshDashboardSelectors();
        outputButton.IsEnabled=bridge.PhysicalConnected&&!starting&&!stopping&&!closingApp;
        outputButton.ToolTip=starting?"Controller initialization in progress":"Start / stop virtual output";
        outputTypeButton.IsEnabled=sessions.Selected!=null&&!starting&&!stopping;
        var outputChoice = sessions.Selected is {} session && selectedConfiguration is {} cfg
            ? VirtualOutputRegistry.Normalize(cfg.OutputChoice, ControllerRegistry.Resolve(session.Path).Profile)
            : VirtualOutputRegistry.Auto;
        var outputLabel = outputChoice + "  ▾";
        if (!Equals(outputTypeButton.Content, outputLabel)) outputTypeButton.Content = outputLabel;
        outputTypeButton.ToolTip = "Virtual controller type: " + outputChoice;
        if (!outputTypeButton.IsEnabled && outputPopup != null) outputPopup.IsOpen = false;
        bool on=bridge.VirtualConnected&&virtualOutput?.IsHidden==true;
        outputButton.Content=on?"Stop":starting?"Connecting...":bridge.VirtualRequested?"Starting...":"Start";
        outputButton.Background=on?(settings.Mode=="Light"?VirtualOnLightBackground:VirtualOnBackground):RGB("#202020");outputButton.Foreground=on?(settings.Mode=="Light"?VirtualOnLightForeground:VirtualOnForeground):RGB("#F2F2F2");
    }

    void OpenPerformance()
    {
        var panel = new PerformanceWindow(bridge, history);
        ShowPage(panel, panel.Dispose);
    }

    void OpenHidHide()
    {
        try
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo(
                    @"C:\Program Files\Nefarius Software Solutions\HidHide\x64\HidHideClient.exe"
                )
                {
                    UseShellExecute = true
                }
            );
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    // ==========================================
    // GEOMETRY RENDERING
    // ==========================================

    void DrawGeometry(Tuning t)
    {
        geometryLayer.Children.Clear();

        const double c = 200;
        const double r = 190;

        void Line(
            double x1,
            double y1,
            double x2,
            double y2,
            Brush brush)
        {
            geometryLayer.Children.Add(new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = brush,
                StrokeThickness = 1
            });
        }

        // GRID

        for (int i = -2; i <= 2; i++)
        {
            double p = c + i * r / 2;

            Line(p, 10, p, 390, GridColor);
            Line(10, p, 390, p, GridColor);
        }

        // CLIPPED DEADZONE LAYER

        var zones = new Canvas
        {
            Width = 400,
            Height = 400,

            Clip = t.OuterShape == "Square"
                ? new RectangleGeometry(
                    new Rect(10, 10, 380, 380)
                )
                : new EllipseGeometry(
                    new Point(c, c),
                    r,
                    r
                )
        };

        geometryLayer.Children.Add(zones);

        void Cone(Point a, Point b)
        {
            zones.Children.Add(new Polygon
            {
                Points = new PointCollection
                {
                    new Point(c, c),
                    a,
                    b
                },

                Fill = ZoneColor
            });
        }

        // DIRECTIONAL CONES

        if (t.Up > 0)
        {
            Cone(
                new Point(c - r * t.Up, 10),
                new Point(c + r * t.Up, 10)
            );
        }

        if (t.Down > 0)
        {
            Cone(
                new Point(c - r * t.Down, 390),
                new Point(c + r * t.Down, 390)
            );
        }

        if (t.Left > 0)
        {
            Cone(
                new Point(10, c - r * t.Left),
                new Point(10, c + r * t.Left)
            );
        }

        if (t.Right > 0)
        {
            Cone(
                new Point(390, c - r * t.Right),
                new Point(390, c + r * t.Right)
            );
        }

        // INNER DEADZONE

        double d = t.Center * r;

        if (d > 0 && t.Shape != "Disabled")
        {
            Geometry? inner = null;

            switch (t.Shape)
            {
                case "Quadrada":

                    inner = new RectangleGeometry(
                        new Rect(
                            c - d,
                            c - d,
                            d * 2,
                            d * 2
                        )
                    );

                    break;

                case "Cruz":
                case "X":

                    var group = new GeometryGroup
                    {
                        FillRule = FillRule.Nonzero
                    };

                    group.Children.Add(
                        new RectangleGeometry(
                            new Rect(
                                c - d,
                                -400,
                                d * 2,
                                1200
                            )
                        )
                    );

                    group.Children.Add(
                        new RectangleGeometry(
                            new Rect(
                                -400,
                                c - d,
                                1200,
                                d * 2
                            )
                        )
                    );

                    if (t.Shape == "X")
                    {
                        group.Transform =
                            new RotateTransform(
                                45,
                                c,
                                c
                            );
                    }

                    inner = group;

                    break;

                default:

                    inner = new EllipseGeometry(
                        new Point(c, c),
                        d,
                        d
                    );

                    break;
            }

            zones.Children.Add(
                new System.Windows.Shapes.Path
                {
                    Data = inner,
                    Fill = ZoneColor
                }
            );
        }

        // OUTER THRESHOLD

        if (t.Outer > 0 && t.OuterShape != "Custom")
        {
            double limit =
                r * (1 - t.Outer);

            Geometry threshold =
                t.OuterShape == "Circular"
                    ? new EllipseGeometry(
                        new Point(c, c),
                        limit,
                        limit
                    )
                    : new RectangleGeometry(
                        new Rect(
                            c - limit,
                            c - limit,
                            limit * 2,
                            limit * 2
                        )
                    );

            geometryLayer.Children.Add(
                new System.Windows.Shapes.Path
                {
                    Data = threshold,
                    Stroke = AccentColor,
                    StrokeThickness = 1,

                    StrokeDashArray =
                        new DoubleCollection { 4, 4 }
                }
            );
        }

        // REFERENCE CIRCLE

        var reference = new Ellipse
        {
            Width = r,
            Height = r,
            Stroke = GridColor,
            StrokeThickness = 1
        };

        Canvas.SetLeft(reference, c - r / 2);
        Canvas.SetTop(reference, c - r / 2);

        geometryLayer.Children.Add(reference);

        // OUTER SHAPE OUTLINE

        Shape boundary;

        if (t.OuterShape == "Custom")
        {
            var polygon=new Polygon { Stroke=AccentColor, StrokeThickness=1.5 };
            for(int i=0;i<256;i++) { double a=i*Math.PI/128, v=(t.CustomBoundary??CustomShape.Circle).Radius(a); polygon.Points.Add(new Point(r+r*v*Math.Sin(a),r-r*v*Math.Cos(a))); }
            boundary=polygon;
        }
        else if (t.OuterShape == "Square")
        {
            boundary = new Rectangle
            {
                Width = r * 2,
                Height = r * 2,
                Stroke = AccentColor,
                StrokeThickness = 1.5
            };
        }
        else
        {
            boundary = new Ellipse
            {
                Width = r * 2,
                Height = r * 2,

                Stroke =
                    t.OuterShape == "Circular"
                        ? AccentColor
                        : AxisColor,

                StrokeThickness = 1.5
            };

            if (t.OuterShape == "Default")
            {
                boundary.StrokeDashArray =
                    new DoubleCollection { 3, 3 };
            }
        }

        Canvas.SetLeft(boundary, 10);
        Canvas.SetTop(boundary, 10);

        geometryLayer.Children.Add(boundary);

        // AXES

        Line(10, c, 390, c, AxisColor);

        Line(c, 10, c, 390, AxisColor);
    }

    // ==========================================
    // REAL-TIME VISUALIZER
    // ==========================================

    void Draw()
    {
        RefreshSessions();
        var cal = bridge.Calibration;
        calibrationStatus.Text = $"Calibration: L {(cal.Enabled && cal.Left != null ? "ON" : "OFF")} | R {(cal.Enabled && cal.Right != null ? "ON" : "OFF")}";
        const double c = 200;
        const double r = 190;

        if (IsVisible && ReferenceEquals(pageHost.Content, dashboard))
        {
        var t = Current;

        // Rebuild geometry only when settings change.

        if (lastGeometry != t)
        {
            DrawGeometry(t);

            lastGeometry = t;
        }

        var s = bridge.Latest;


        double x =
            selectedStick == 0
                ? s.X
                : s.RX;

        double y =
            selectedStick == 0
                ? s.Y
                : s.RY;

        if (!bridge.PhysicalConnected)
        {
            x = 0;
            y = 0;
        }

        var output = !bridge.PhysicalConnected
            ? (x: 0.0, y: 0.0)
            : selectedStick == 0
                ? (x: s.OX, y: s.OY)
                : (x: s.ORX, y: s.ORY);

        rawDot.Visibility=settings.RawInput?Visibility.Visible:Visibility.Collapsed;
        rawValues.Visibility=settings.RawInput?Visibility.Visible:Visibility.Collapsed;
        aimLine.Visibility=settings.AimLine?Visibility.Visible:Visibility.Collapsed;
        aimLine.X2=c+output.x*r;aimLine.Y2=c+output.y*r;
        if(!settings.Trail||!bridge.PhysicalConnected||trailStick!=selectedStick)trail.Points.Clear();
        trailStick=selectedStick;
        if(settings.Trail&&bridge.PhysicalConnected){trail.Points.Add(new Point(c+output.x*r,c+output.y*r));if(trail.Points.Count>24)trail.Points.RemoveAt(0);}
        // RAW DOT

        Canvas.SetLeft(
            rawDot,
            c + x * r - rawDot.Width / 2
        );

        Canvas.SetTop(
            rawDot,
            c + y * r - rawDot.Height / 2
        );

        // OUTPUT DOT

        Canvas.SetLeft(
            outputDot,
            c + output.x * r - outputDot.Width / 2
        );

        Canvas.SetTop(
            outputDot,
            c + output.y * r - outputDot.Height / 2
        );

        rawValues.Text =
            $"X: {x:F4}\nY: {y:F4}";

        outputValues.Text =
            $"X: {output.x:F4}\nY: {output.y:F4}";

        }

        if (bridge.PhysicalConnected)
        {
            string mode = bridge.VirtualConnected ? "ON" :
                bridge.VirtualRequested ? "Starting..." : "OFF";
            status.Text = $"● {physicalModel} | {physicalConnection} | {bridge.Battery.Display} | {bridge.Status}";
            status.Foreground = string.IsNullOrEmpty(bridge.VirtualError)
                ? GreenColor : AccentColor;
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            if (System.Diagnostics.Stopwatch.GetElapsedTime(lastPerformanceRefresh, now).TotalMilliseconds >= 250)
            {
                lastPerformanceRefresh = now;
                var p = bridge.Performance.Read();
                history.Add(bridge, p);
                foreach(var session in sessions.Sessions)if(session!=sessions.Selected)session.History.Add(session.Bridge,session.Bridge.Performance.Read());
                metrics.Text = $"Physical: {p.PhysicalHz:F1} Hz | Virtual submissions: {p.VirtualHz:F1}/s | Virtual: {mode}\n" +
                    $"Engine + decode: {p.EngineMean:F2} µs | Submit: {p.SubmitMean:F2} µs | Internal: {p.TotalMean:F2} µs | P95: {p.P95:F2} | P99: {p.P99:F2} | Max: {p.Max:F2} µs\n" +
                    $"Interval jitter (SD): {p.Jitter:F3} ms | Reports: {Interlocked.Read(ref bridge.ReceivedReports)} | Invalid: {Interlocked.Read(ref bridge.InvalidReports)} | Submit errors: {p.Errors} | Window: {p.Count}";
            }
        }
        else
        {
            metrics.Text = "Waiting for physical controller...";
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            if (System.Diagnostics.Stopwatch.GetElapsedTime(lastPerformanceRefresh, now).TotalMilliseconds >= 250)
            {
                lastPerformanceRefresh = now;
                history.Add(bridge, bridge.Performance.Read());
                foreach(var session in sessions.Sessions)if(session!=sessions.Selected)session.History.Add(session.Bridge,session.Bridge.Performance.Read());
            }
        }
    }
}
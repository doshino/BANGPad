using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading.Tasks;
namespace StickLab;
public sealed class ControllerPage : UserControl, IDisposable
{
    readonly ControllerSessionManager sessions;
    Bridge bridge => sessions.Selected?.Bridge ?? idle;
    readonly Bridge idle=new();
    string? Active()=>sessions.Selected?.Path;
    readonly Func<bool> busy, hidden;
    readonly Action<string> connect, select, disconnect;
    readonly Action toggle, hidHide;
    readonly DispatcherTimer timer = new() { Interval=TimeSpan.FromMilliseconds(300) };
    readonly StackPanel cards=new();
    readonly TextBlock stats=new(), notice=new(), preferences=new();
    readonly Func<AppSettings> getSettings;
    readonly Button refresh, output, stop;
    readonly System.Collections.Generic.List<(string Path,Button Button,Button Select,Button Stop,TextBlock State, TextBlock Battery, Border Fill, Grid Track)> rows=new();
    bool disposed, scanning;
    static readonly Brush VirtualOnBackground = new SolidColorBrush(Color.FromRgb(22,77,48));
    static readonly Brush VirtualOnLightBackground = new SolidColorBrush(Color.FromRgb(187,247,208));
    static readonly Brush VirtualOnLightForeground = new SolidColorBrush(Color.FromRgb(22,101,52));
    static readonly Brush VirtualOnForeground = new SolidColorBrush(Color.FromRgb(86,212,155));
    static Brush B(string hex)=>AppTheme.Brush(hex);
    static TextBlock T(string text,double size=14,string color="#F2F2F2")=>new(){Text=text,FontSize=size,Foreground=B(color),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,4)};
    static Button Btn(string text,Action action) { var b=new Button{Content=text,FontSize=14,Margin=new Thickness(4),Padding=new Thickness(14,9,14,9)};b.Click+=(_,_)=>action();return b; }
    static Border Card(UIElement child)=>new(){Child=child,Background=B("#171717"),BorderBrush=B("#383838"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14),Padding=new Thickness(20),Margin=new Thickness(0,0,0,12)};
    public ControllerPage(ControllerSessionManager sessions,Func<bool> busy,Action<string> connect,Action<string> select,Action<string> disconnect,Action toggle,Func<bool> hidden,Action hidHide,Func<AppSettings> getSettings,Action openSettings)
    {
        this.sessions=sessions;this.getSettings=getSettings;this.busy=busy;this.connect=connect;this.select=select;this.disconnect=disconnect;this.toggle=toggle;this.hidden=hidden;this.hidHide=hidHide;
        var root=new Grid{Margin=new Thickness(24)};root.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3,GridUnitType.Star)});root.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});
        var left=new StackPanel{Margin=new Thickness(0,0,18,0)};root.Children.Add(left);
        var title=T("Controllers",28);title.FontWeight=FontWeights.SemiBold;left.Children.Add(title);left.Children.Add(T("Manage your physical and virtual controllers",14,"#AAAAAA"));
        refresh=Btn("Refresh devices",()=>Scan());left.Children.Add(refresh);notice.Foreground=B("#AAAAAA");notice.Margin=new Thickness(4,8,4,12);left.Children.Add(notice);left.Children.Add(cards);
        var right=new StackPanel();Grid.SetColumn(right,1);root.Children.Add(right);
        var live=new StackPanel();live.Children.Add(T("LIVE CONNECTION",16,"#FF5555"));stats.Foreground=B("#F2F2F2");stats.FontSize=16;stats.LineHeight=28;stats.TextWrapping=TextWrapping.Wrap;live.Children.Add(stats);
        output=Btn("Virtual Output",toggle);stop=Btn("Disconnect",()=>{if(Active() is {} path)disconnect(path);});live.Children.Add(output);live.Children.Add(stop);right.Children.Add(Card(live));
        var settings=new StackPanel();settings.Children.Add(T("CONNECTION PREFERENCES",16,"#FF5555"));preferences.Foreground=B("#AAAAAA");preferences.FontSize=14;preferences.TextWrapping=TextWrapping.Wrap;settings.Children.Add(preferences);settings.Children.Add(Btn("Open Settings",openSettings));settings.Children.Add(Btn("Open HidHide",hidHide));right.Children.Add(Card(settings));
        Content=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        timer.Tick+=(_,_)=>Update();timer.Start();Loaded+=(_,_)=>Scan();Update();
    }
    async void Scan()
    {
        if(disposed||scanning)return;scanning=true;refresh.IsEnabled=false;notice.Text="Searching for controllers...";
        try {
            var paths=await Task.Run(()=>Devices.Find());if(disposed)return;
            cards.Children.Clear();rows.Clear();
            foreach(var session in sessions.Sessions)if(!Array.Exists(paths,p=>string.Equals(p,session.Path,StringComparison.OrdinalIgnoreCase))){Array.Resize(ref paths,paths.Length+1);paths[^1]=session.Path;}
            foreach(var path in paths) {
                var adapter=ControllerRegistry.Resolve(path);var content=new StackPanel();var title=T(adapter.Model,20);title.FontWeight=FontWeights.SemiBold;content.Children.Add(title);content.Children.Add(T(adapter.Connection+"  •  "+adapter.Profile,14,"#AAAAAA"));
                var state=T("Available",14,"#AAAAAA");content.Children.Add(state);
                var batteryText=T("Battery: N/A",13,"#AAAAAA");var track=new Grid{Height=6,Margin=new Thickness(0,2,0,8)};track.Children.Add(new Border{Background=B("#383838"),CornerRadius=new CornerRadius(3)});var fill=new Border{Background=B("#FF3333"),CornerRadius=new CornerRadius(3),HorizontalAlignment=HorizontalAlignment.Left,Width=0};track.Children.Add(fill);content.Children.Add(batteryText);content.Children.Add(track);
                var button=Btn("Connect",()=>connect(path));content.Children.Add(button);var choose=Btn("Select dashboard",()=>select(path));var remove=Btn("Disconnect",()=>disconnect(path));content.Children.Add(choose);content.Children.Add(remove);
                var detail=T(path,11,"#777777");detail.TextWrapping=TextWrapping.Wrap;content.Children.Add(detail);cards.Children.Add(Card(content));rows.Add((path,button,choose,remove,state,batteryText,fill,track));
            }
            notice.Text=paths.Length==0?"No supported controller detected.":$"{paths.Length} controller(s) detected";Update();
        } catch(Exception ex) { if(!disposed)notice.Text="Discovery failed: "+ex.Message; }
        finally {scanning=false;if(!disposed)refresh.IsEnabled=true;}
    }
    void Update()
    {
        if(disposed)return;var prefs=getSettings();
        string On(bool v)=>v?"ON":"OFF";
        preferences.Text=$"Auto Connect   •   {On(prefs.AutoConnect)}\nAuto Reconnect   •   {On(prefs.AutoReconnect)}\nRemember Controller   •   {On(prefs.RememberController)}\nAuto Enable Virtual Output   •   {On(prefs.AutoVirtual)}";
        var path=Active();var connected=bridge.PhysicalConnected;
        foreach(var row in rows){var session=Array.Find(sessions.Sessions,s=>string.Equals(s.Path,row.Path,StringComparison.OrdinalIgnoreCase));bool selected=session!=null&&session==sessions.Selected;row.Button.IsEnabled=!busy()&&session==null;row.Select.IsEnabled=!busy()&&session!=null&&!selected;row.Stop.IsEnabled=!busy()&&session!=null;row.State.Text=session==null?"Available":(selected?"Selected • ":"")+(session.Bridge.PhysicalConnected?"Connected":session.Running?"Connecting":(prefs.AutoReconnect?"Disconnected — waiting for reconnect":"Disconnected — remove to reconnect"));row.State.Foreground=B(session?.Bridge.PhysicalConnected==true?"#56D49B":"#AAAAAA");var battery=session?.Bridge.Battery??default;row.Battery.Text=battery.Display;row.Track.Visibility=battery.Available?Visibility.Visible:Visibility.Collapsed;row.Fill.Width=battery.Available?row.Track.ActualWidth*Math.Clamp(battery.Percent,0,100)/100:0;}
        stats.Text=$"Physical input: {(connected?"Connected":"Disconnected")}\nInput rate: {(connected?bridge.Latest.Hz:0):F0} Hz\nVirtual output: {(bridge.VirtualConnected?"Active":bridge.VirtualRequested?"Starting":"Off")}\nHidHide: {(hidden()?"Hidden by BANGPad":"Not hidden by BANGPad")}\nReports: {System.Threading.Interlocked.Read(ref bridge.ReceivedReports):N0}\nInvalid reports: {System.Threading.Interlocked.Read(ref bridge.InvalidReports):N0}";
        output.Content=bridge.VirtualRequested||bridge.VirtualConnected?"Disable virtual output":"Enable virtual output";output.IsEnabled=connected;stop.IsEnabled=path!=null;
        bool on=bridge.VirtualConnected&&hidden();
        output.Background=on?(prefs.Mode=="Light"?VirtualOnLightBackground:VirtualOnBackground):B("#202020");
        output.Foreground=on?(prefs.Mode=="Light"?VirtualOnLightForeground:VirtualOnForeground):B("#F2F2F2");
    }
    public void Dispose(){disposed=true;timer.Stop();}
}
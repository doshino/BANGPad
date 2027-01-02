using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Text.RegularExpressions;
namespace StickLab;
public static class AppTheme
{
    public static readonly string[] Names={"Crimson","Amber","Ocean","Emerald","Amethyst","Arctic","Rose","Monochrome","Custom"};
    public static readonly string[] Colors={"#FF3333","#FF9800","#3388FF","#20C997","#A855F7","#22D3EE","#EC4899","#999999"};
    public sealed class PaletteEntry : System.ComponentModel.INotifyPropertyChanged { Color color; public Color Color { get=>color; set { color=value; PropertyChanged?.Invoke(this,new System.ComponentModel.PropertyChangedEventArgs(nameof(Color))); } } public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged; }
    static readonly Dictionary<string,PaletteEntry> entries=new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string,SolidColorBrush> brushes=new(StringComparer.OrdinalIgnoreCase);
    static AppSettings current=new();
    public static bool Light=>current.Mode=="Light";
    public static double Scale=>Math.Clamp(current.Scale,75,150)/100.0;
    public static bool ValidHex(string? s)=>s!=null&&Regex.IsMatch(s,"^#[0-9a-fA-F]{6}$");
    public static AppSettings Normalize(AppSettings s)=>s with{Theme=Array.IndexOf(Names,s.Theme)>=0?s.Theme:"Crimson",Mode=s.Mode=="Light"?"Light":"Dark",Scale=Array.IndexOf(new[]{75,90,100,110,125,150},s.Scale)>=0?s.Scale:100,CustomAccent=ValidHex(s.CustomAccent)?s.CustomAccent:"#FF3333"};
    public static Color Accent(AppSettings s){int i=Array.IndexOf(Names,s.Theme);return (Color)ColorConverter.ConvertFromString(i==8&&ValidHex(s.CustomAccent)?s.CustomAccent:i>=0&&i<8?Colors[i]:Colors[0]);}
    static byte Byte(double x)=>(byte)Math.Clamp(Math.Round(x),0,255);
    static Color Mix(Color a,Color b,double t,byte alpha)=>Color.FromArgb(alpha,Byte(a.R+(b.R-a.R)*t),Byte(a.G+(b.G-a.G)*t),Byte(a.B+(b.B-a.B)*t));
    static Color Map(string hex){var c=(Color)ColorConverter.ConvertFromString(hex);var a=Accent(current);int max=Math.Max(c.R,Math.Max(c.G,c.B)),min=Math.Min(c.R,Math.Min(c.G,c.B));
        Color C(string h)=>(Color)ColorConverter.ConvertFromString(h);
        Color Alpha(Color x)=>Color.FromArgb(c.A,x.R,x.G,x.B);
        if(c.R>c.G+12&&c.R>c.B+12){
            if(c.A<100)return Alpha(a);
            if(max<160)return Mix(C(Light?"#F4F6FA":"#18191D"),a,Light?.22:.35,c.A);
            return Alpha(Light?Mix(a,C("#182238"),.28,255):a);
        }
        if(Light){if(c.G>c.R+25&&c.G>c.B+10)return Alpha(C("#16734B"));
            if(max-min<=18){string h=max<=12?"#F1F4F9":max<=25?"#FFFFFF":max<=42?"#E6EBF3":max<=65?"#C4CEDD":max<=100?"#8290A4":max<=135?"#68778C":max<=190?"#526176":"#202C40";return Alpha(C(h));}
        }return c;
    }
    public static SolidColorBrush Brush(string hex){if(!brushes.TryGetValue(hex,out var b)){var entry=new PaletteEntry{Color=Map(hex)};entries.Add(hex,entry);b=new SolidColorBrush();System.Windows.Data.BindingOperations.SetBinding(b,SolidColorBrush.ColorProperty,new System.Windows.Data.Binding(nameof(PaletteEntry.Color)){Source=entry,Mode=System.Windows.Data.BindingMode.OneWay});brushes.Add(hex,b);}return b;}
    public static string Markup(string xaml)=>Regex.Replace(xaml,"\"(#[0-9a-fA-F]{6}(?:[0-9a-fA-F]{2})?)\"",m=>{string h=m.Groups[1].Value;string key="BangTheme"+h.Substring(1).ToUpperInvariant();Application.Current.Resources[key]=Brush(h);return "\"{DynamicResource "+key+"}\"";});
    static System.Windows.Media.Imaging.BitmapSource? originalLogo, themedLogo;
    static Color cachedLogoAccent;
    static System.Windows.Media.Imaging.BitmapSource LogoSource(){
        originalLogo ??= new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/BANGPad.png"));
        if(current.Theme=="Crimson") return originalLogo;
        var accent=Accent(current);
        if(themedLogo!=null && cachedLogoAccent==accent) return themedLogo;
        var source=new System.Windows.Media.Imaging.FormatConvertedBitmap(originalLogo,PixelFormats.Bgra32,null,0);
        int stride=source.PixelWidth*4;
        var pixels=new byte[stride*source.PixelHeight];
        source.CopyPixels(pixels,stride,0);
        for(int i=0;i<pixels.Length;i+=4){
            if(pixels[i+3]==0) continue;
            double r=pixels[i+2],g=pixels[i+1],b=pixels[i];
            double chroma=Math.Max(0,r-Math.Max(g,b));
            // Preserve neutral highlights, dark shadows and per-pixel red intensity.
            pixels[i+2]=Byte(r-chroma+chroma*accent.R/255.0);
            pixels[i+1]=Byte(g+chroma*accent.G/255.0);
            pixels[i]=Byte(b+chroma*accent.B/255.0);
        }
        themedLogo=System.Windows.Media.Imaging.BitmapSource.Create(source.PixelWidth,source.PixelHeight,source.DpiX,source.DpiY,PixelFormats.Bgra32,null,pixels,stride);
        themedLogo.Freeze();cachedLogoAccent=accent;return themedLogo;
    }
    static readonly List<WeakReference<Image>> logoImages=new();
    static void RefreshLogos(){
        var source=LogoSource();
        for(int i=logoImages.Count-1;i>=0;i--){
            if(logoImages[i].TryGetTarget(out var image)) image.Source=source;
            else logoImages.RemoveAt(i);
        }
    }
    public static FrameworkElement Logo(double size){
        var image=new Image{Width=size,Height=size,Stretch=Stretch.Uniform,Source=LogoSource()};
        logoImages.Add(new WeakReference<Image>(image));
        image.Loaded+=(_,_)=>image.Source=LogoSource();
        return image;
    }
    public static LinearGradientBrush SidebarGradient(){
        var g=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
        foreach(var item in new[]{("#EF301619",0.0),("#EF181818",0.65),("#EF080808",1.0)}){
            var stop=new GradientStop{Offset=item.Item2};
            System.Windows.Data.BindingOperations.SetBinding(stop,GradientStop.ColorProperty,new System.Windows.Data.Binding(nameof(SolidColorBrush.Color)){Source=Brush(item.Item1)});g.GradientStops.Add(stop);
        }return g;
    }
    public static Button ActionButton(string text,Action action,bool selected=false){
        var b=new Button{Content=text,Background=Brush(selected?"#681818":"#202020"),Foreground=Brush("#F2F2F2"),Padding=new Thickness(14,10,14,10),Margin=new Thickness(4),FontSize=14,FontWeight=FontWeights.SemiBold,Cursor=System.Windows.Input.Cursors.Hand};
        b.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(Markup("""<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button"><Grid><Border Background="{TemplateBinding Background}" BorderBrush="#383838" BorderThickness="1" CornerRadius="8"/><Border x:Name="hover" Background="#803030" CornerRadius="8" Opacity="0"/><ContentPresenter Margin="{TemplateBinding Padding}" HorizontalAlignment="Center" VerticalAlignment="Center"/></Grid><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName="hover" Storyboard.TargetProperty="Opacity" To="1" Duration="0:0:0.18"/></Storyboard></BeginStoryboard></Trigger.EnterActions><Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName="hover" Storyboard.TargetProperty="Opacity" To="0" Duration="0:0:0.18"/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger><Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.5"/></Trigger></ControlTemplate.Triggers></ControlTemplate>"""));b.Click+=(_,_)=>action();return b;
    }
    public static void StyleInput(TextBox box){
        box.Background=Brush("#202020");box.BorderBrush=Brush("#383838");box.BorderThickness=new Thickness(1);box.Padding=new Thickness(10,5,10,5);box.VerticalContentAlignment=VerticalAlignment.Center;box.CaretBrush=Brush("#FF3333");box.SelectionBrush=Brush("#FF3333");
        box.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(Markup("""<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="TextBox"><Border x:Name="frame" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="8" Padding="{TemplateBinding Padding}"><ScrollViewer x:Name="PART_ContentHost" VerticalAlignment="Center"/></Border><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="frame" Property="BorderBrush" Value="#777777"/></Trigger><Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="frame" Property="BorderBrush" Value="#FF3333"/></Trigger><Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.5"/></Trigger></ControlTemplate.Triggers></ControlTemplate>"""));
    }
    public static event Action? Changed;
    public static void Apply(AppSettings s){current=Normalize(s);foreach(var pair in entries)pair.Value.Color=Map(pair.Key);RefreshLogos();Changed?.Invoke();}
    public static void ScaleRoot(FrameworkElement root){root.LayoutTransform=new ScaleTransform(Scale,Scale);}
}
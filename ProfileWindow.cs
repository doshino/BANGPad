using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using Microsoft.Win32;
namespace StickLab;
public sealed class ProfileWindow : UserControl
{
    readonly ProfileManager manager;
    readonly Func<StickPair> current;
    readonly Func<Guid,bool> activate;
    readonly Action save,changed;
    readonly TextBox search=new();
    readonly StackPanel cards=new(), detail=new();
    readonly Button[] tabs=new Button[3];
    Guid selected;
    int filter;
    GameProfile Selected=>manager.Data.Profiles.FirstOrDefault(p=>p.Id==selected)??manager.Active;
    static Brush B(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    static TextBlock T(string text,double size=14,string color="#F2F2F2",bool bold=false)=>new(){Text=text,FontSize=size,Foreground=B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,3)};
    static Border Frame(UIElement child,string bg="#151515")=>new(){Child=child,Background=B(bg),CornerRadius=new CornerRadius(12),BorderBrush=B("#333333"),BorderThickness=new Thickness(1),Padding=new Thickness(16)};
    static readonly ControlTemplate ButtonTemplate=(ControlTemplate)XamlReader.Parse("""
    <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
      <Grid Background="Transparent"><Border Background="{TemplateBinding Background}" CornerRadius="8"/><Border x:Name="Hover" Background="#A0681818" CornerRadius="8" Opacity="0"/><ContentPresenter Margin="{TemplateBinding Padding}" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="Center"/></Grid>
      <ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName="Hover" Storyboard.TargetProperty="Opacity" To="1" Duration="0:0:0.18"/></Storyboard></BeginStoryboard></Trigger.EnterActions><Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName="Hover" Storyboard.TargetProperty="Opacity" To="0" Duration="0:0:0.18"/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger><Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.4"/></Trigger><Trigger Property="IsKeyboardFocused" Value="True"><Setter Property="Foreground" Value="#FF7777"/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate>
    """);
    static Button Make(object content,Action action,bool primary=false){var b=new Button{Content=content,Template=ButtonTemplate,Background=primary?B("#681818"):Brushes.Transparent,Foreground=B("#F2F2F2"),Margin=new Thickness(2),Padding=new Thickness(13,10,13,10),FontSize=15,Cursor=System.Windows.Input.Cursors.Hand,HorizontalContentAlignment=HorizontalAlignment.Center};b.Click+=(_,_)=>action();return b;}
    Button Btn(string text,Action action,bool primary=false)=>Make(text,()=>{try{action();changed();Refresh();}catch(Exception ex){MessageBox.Show(Window.GetWindow(this),ex.Message,"Profiles");}},primary);
    static TextBox Field(string value="")=>new(){Text=value,Background=B("#202020"),Foreground=B("#F2F2F2"),CaretBrush=B("#FF5555"),BorderThickness=new Thickness(0),Padding=new Thickness(12,10,12,10),FontSize=15};
    string? AskName(string title,string initial=""){
        var w=new Window{Owner=Window.GetWindow(this),Title=title,Width=420,Height=220,WindowStartupLocation=WindowStartupLocation.CenterOwner,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false};
        var p=new StackPanel();p.Children.Add(T(title,20,"#F2F2F2",true));p.Children.Add(T("Profile name",13,"#AAAAAA"));var input=Field(initial);p.Children.Add(input);var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,10,0,0)};p.Children.Add(buttons);buttons.Children.Add(Make("Cancel",()=>w.DialogResult=false));buttons.Children.Add(Make("Confirm",()=>{if(!string.IsNullOrWhiteSpace(input.Text))w.DialogResult=true;},true));w.Content=Frame(p);w.Loaded+=(_,_)=>{input.Focus();input.SelectAll();};w.PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape)w.DialogResult=false;else if(e.Key==System.Windows.Input.Key.Enter&&!string.IsNullOrWhiteSpace(input.Text))w.DialogResult=true;};return w.ShowDialog()==true?input.Text.Trim():null;
    }
    void Named(string title,string initial,Action<string> action){var n=AskName(title,initial);if(n!=null)action(n);}
    public ProfileWindow(ProfileManager manager,Func<StickPair> current,Func<Guid,bool> activate,Action save,Action changed){
        this.manager=manager;this.current=current;this.activate=activate;this.save=save;this.changed=changed;selected=manager.Active.Id;
        var root=new DockPanel{Margin=new Thickness(24)};Content=root;
        var top=new StackPanel{Margin=new Thickness(0,0,0,16)};DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        var header=new DockPanel();top.Children.Add(header);var add=Btn("+  New profile",()=>Named("New profile","",n=>manager.Add(n,current())),true);DockPanel.SetDock(add,Dock.Right);header.Children.Add(add);var title=new StackPanel();title.Children.Add(T("Profiles & Presets",28,"#F2F2F2",true));title.Children.Add(T("Manage and switch your controller configurations",14,"#AAAAAA"));header.Children.Add(title);
        var tools=new DockPanel{Margin=new Thickness(0,18,0,0)};top.Children.Add(tools);var actions=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(actions,Dock.Right);tools.Children.Add(actions);actions.Children.Add(Btn("Import",()=>{var d=new OpenFileDialog{Filter="JSON profiles|*.json"};if(d.ShowDialog(Window.GetWindow(this))==true)manager.Import(d.FileName);}));actions.Children.Add(Btn("Save active",save));
        var searchBox=new DockPanel{Background=B("#202020")};var hint=T("Search",14,"#AAAAAA");hint.Margin=new Thickness(12,8,8,8);DockPanel.SetDock(hint,Dock.Left);searchBox.Children.Add(hint);search.Background=B("#202020");search.Foreground=B("#F2F2F2");search.CaretBrush=B("#FF5555");search.BorderThickness=new Thickness(0);search.Padding=new Thickness(8);search.FontSize=15;searchBox.Children.Add(search);tools.Children.Add(new Border{CornerRadius=new CornerRadius(8),Background=B("#202020"),Child=searchBox});search.TextChanged+=(_,_)=>Refresh();
        var nav=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,12,0,0)};top.Children.Add(nav);foreach(var item in new[]{("My Profiles",0),("Favorites",1),("Presets",2)}){var i=item.Item2;tabs[i]=Make(item.Item1,()=>{filter=i;Refresh();});nav.Children.Add(tabs[i]);}
        var body=new Grid();body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3,GridUnitType.Star)});body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});root.Children.Add(body);
        body.Children.Add(new ScrollViewer{Content=cards,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(0,0,16,0)});var panel=Frame(new ScrollViewer{Content=detail,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});Grid.SetColumn(panel,1);body.Children.Add(panel);Refresh();
    }
    void Refresh(){
        for(int i=0;i<tabs.Length;i++)if(tabs[i]!=null)tabs[i].Background=i==filter?B("#681818"):Brushes.Transparent;
        cards.Children.Clear();
        if(filter==2){foreach(var item in new[]{("Factory default",new Tuning(Shape:"Disabled")),("Circular",new Tuning(Shape:"Disabled",OuterShape:"Circular")),("Square",new Tuning(Shape:"Disabled",OuterShape:"Square")),("Precision",new Tuning(Shape:"Circular",Center:.03,Curve:1.5))}){if(!item.Item1.Contains(search.Text,StringComparison.OrdinalIgnoreCase))continue;var t=item.Item2;var n=item.Item1;var row=new DockPanel();var create=Btn("+ Create",()=>Named("Create from preset",n,v=>manager.Add(v,new StickPair(t,t))),true);DockPanel.SetDock(create,Dock.Right);row.Children.Add(create);var info=new StackPanel();info.Children.Add(T(n,18,"#F2F2F2",true));info.Children.Add(T($"{t.OuterShape}  ·  Center {t.Center:F3}  ·  Curve {t.Curve:F3}",13,"#AAAAAA"));row.Children.Add(info);var f=Frame(row);f.Margin=new Thickness(0,0,0,10);cards.Children.Add(f);}}
        else foreach(var p in manager.Data.Profiles.Where(p=>(filter==0||manager.IsFavorite(p.Id))&&p.Name.Contains(search.Text,StringComparison.OrdinalIgnoreCase)).OrderByDescending(p=>manager.IsFavorite(p.Id)).ThenBy(p=>p.Name)){
            var row=new DockPanel();var star=Btn(manager.IsFavorite(p.Id)?"★":"☆",()=>manager.ToggleFavorite(p.Id));star.Foreground=B(manager.IsFavorite(p.Id)?"#FF5555":"#AAAAAA");star.FontSize=22;star.ToolTip="Toggle favorite";DockPanel.SetDock(star,Dock.Right);row.Children.Add(star);
            var info=new StackPanel();info.Children.Add(T(p.Name,19,"#F2F2F2",true));info.Children.Add(T($"L  {p.Left.OuterShape}    /    R  {p.Right.OuterShape}",13,"#AAAAAA"));if(p.Id==manager.Active.Id)info.Children.Add(T("●  Active profile",12,"#FF5555"));var pick=Make(info,()=>{selected=p.Id;Refresh();});pick.HorizontalContentAlignment=HorizontalAlignment.Left;row.Children.Add(pick);var frame=Frame(row);frame.Padding=new Thickness(6);frame.Margin=new Thickness(0,0,0,10);frame.BorderBrush=B(p.Id==selected?"#FF3333":"#333333");cards.Children.Add(frame);
        }
        if(cards.Children.Count==0)cards.Children.Add(T("No profiles found",16,"#AAAAAA"));
        detail.Children.Clear();var s=Selected;detail.Children.Add(T("PROFILE PREVIEW",12,"#AAAAAA",true));detail.Children.Add(T(s.Name,24,"#F2F2F2",true));detail.Children.Add(Btn(s.Id==manager.Active.Id?"Active profile":"Activate profile",()=>activate(s.Id),true));
        foreach(var pair in new[]{("Left stick",s.Left),("Right stick",s.Right)}){var section=new StackPanel();section.Children.Add(T(pair.Item1,17,"#FF7777",true));section.Children.Add(T(Describe(pair.Item2),14,"#CCCCCC"));var f=Frame(section,"#1D1D1D");f.Margin=new Thickness(0,8,0,0);detail.Children.Add(f);}
        var ops=new WrapPanel{Margin=new Thickness(0,12,0,0)};detail.Children.Add(ops);ops.Children.Add(Btn("Duplicate",()=>Named("Duplicate profile",s.Name+" copy",n=>manager.Add(n,s.Pair))));ops.Children.Add(Btn("Rename",()=>Named("Rename profile",s.Name,n=>manager.Rename(s,n))));ops.Children.Add(Btn("Export",()=>{var d=new SaveFileDialog{Filter="JSON profiles|*.json",DefaultExt=".json",AddExtension=true};if(d.ShowDialog(Window.GetWindow(this))==true)manager.Export(s,d.FileName);}));var del=Btn("Delete",()=>{if(MessageBox.Show(Window.GetWindow(this),"Delete "+s.Name+"?","Profiles",MessageBoxButton.YesNo)==MessageBoxResult.Yes)manager.Delete(s);});del.IsEnabled=s.Id!=manager.Active.Id;ops.Children.Add(del);
    }
    static string Describe(Tuning t)=>$"Outer shape: {t.OuterShape}\nInner shape: {t.Shape}\nCenter: {t.Center:F3}\nUp / Down: {t.Up:F3} / {t.Down:F3}\nLeft / Right: {t.Left:F3} / {t.Right:F3}\nOuter threshold: {t.Outer:F3}\nCurve: {(t.CustomCurve!=null?"Custom":t.Curve.ToString("F3"))}\nCustom shape: {t.CustomBoundary?.Preset??"None"}";
}
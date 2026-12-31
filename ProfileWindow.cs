using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
namespace StickLab;
public sealed class ProfileWindow : Window
{
    readonly ProfileManager manager;
    readonly Func<StickPair> current;
    readonly Func<Guid,bool> activate;
    readonly Action save;
    readonly ListBox list = new();
    readonly TextBox name = new();
    GameProfile Selected => (list.SelectedItem as GameProfile) ?? throw new InvalidOperationException("Select a profile first.");
    public ProfileWindow(ProfileManager manager, Func<StickPair> current, Func<Guid,bool> activate, Action save)
    {
        this.manager=manager; this.current=current; this.activate=activate; this.save=save;
        Title="StickLab X - Profile Manager"; Width=650; Height=490; MinWidth=530; MinHeight=400; WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Background=Brush("#0C131B"); Foreground=Brush("#E7EEF5");
        var root=new DockPanel {Margin=new Thickness(18)}; Content=root;
        var heading=new TextBlock {Text="PROFILE MANAGER",FontSize=22,Margin=new Thickness(0,0,0,12)}; DockPanel.SetDock(heading,Dock.Top); root.Children.Add(heading);
        var bottom=new StackPanel(); DockPanel.SetDock(bottom,Dock.Bottom); root.Children.Add(bottom);
        bottom.Children.Add(new TextBlock {Text="Profile name (for new, duplicate or rename)",Margin=new Thickness(0,8,0,4)});
        name.Background=Brush("#141F29"); name.Foreground=Foreground; name.Padding=new Thickness(8); bottom.Children.Add(name);
        var buttons=new WrapPanel(); bottom.Children.Add(buttons);
        void Button(string text,Action action) {var b=new Button {Content=text,Margin=new Thickness(3),Padding=new Thickness(10,7,10,7),Background=Brush("#1C2C39"),Foreground=Foreground}; b.Click+=(_,_)=>{try{action();Refresh();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Profiles");}};buttons.Children.Add(b);}
        Button("Activate",()=>activate(Selected.Id));
        Button("New from current",()=>manager.Add(name.Text,current()));
        Button("Duplicate",()=>manager.Add(name.Text,Selected.Pair));
        Button("Rename",()=>manager.Rename(Selected,name.Text));
        Button("Delete",()=>{var p=Selected;if(MessageBox.Show(this,"Delete "+p.Name+"?","Profiles",MessageBoxButton.YesNo)==MessageBoxResult.Yes)manager.Delete(p);});
        Button("Save active",save);
        Button("Import JSON",()=>{var d=new OpenFileDialog{Filter="JSON profiles|*.json"};if(d.ShowDialog(this)==true)manager.Import(d.FileName);});
        Button("Export JSON",()=>{var p=Selected;var d=new SaveFileDialog{Filter="JSON profiles|*.json",DefaultExt=".json",AddExtension=true};if(d.ShowDialog(this)==true)manager.Export(p,d.FileName);});
        list.Background=Brush("#141F29");list.Foreground=Foreground;list.DisplayMemberPath="Name";root.Children.Add(list);Refresh();
    }
    static Brush Brush(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    void Refresh(){var id=(list.SelectedItem as GameProfile)?.Id ?? manager.Active.Id;list.ItemsSource=null;list.ItemsSource=manager.Data.Profiles;list.SelectedItem=manager.Data.Profiles.Find(p=>p.Id==id)??manager.Active;Title="StickLab X - Profiles | Active: "+manager.Active.Name;}
}
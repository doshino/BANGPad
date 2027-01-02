using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
namespace StickLab;

public sealed class TriggerPage : ScrollViewer, IDisposable
{
    readonly Func<Bridge> getBridge;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    readonly TextBlock status;
    readonly Slider[,] sliders = new Slider[2,3];
    readonly TextBlock[,] labels = new TextBlock[2,3];
    readonly Button[,] presets = new Button[2,6];
    static readonly int[] SensitivityPresets = {50,75,100,125,150,200};
    readonly Brush accentBrush, borderBrush, selectedBrush, controlBrush;
    readonly Button[] curveButtons = new Button[2];
    readonly Button[] hairButtons = new Button[2];
    readonly Slider[,] hairSliders = new Slider[2,2];
    readonly TextBlock[,] hairLabels = new TextBlock[2,2];
    bool loading;
    readonly Func<bool> isLinked;
    readonly Button copyLeft, copyRight, linkButton;
    readonly Border[] cards = new Border[2];
    readonly Button[] selectors = new Button[2];
    int selectedTrigger;
    void SelectTrigger(int index) { selectedTrigger=index; for(int i=0;i<2;i++) { cards[i].Visibility=i==index?Visibility.Visible:Visibility.Collapsed; selectors[i].Background=i==index?selectedBrush:controlBrush; selectors[i].BorderBrush=i==index?accentBrush:borderBrush; } ScrollToTop(); }
    readonly ProgressBar[] bars = new ProgressBar[4];
    readonly TextBlock[] values = new TextBlock[4];
    public TriggerPage(Func<Bridge> getBridge, Brush text, Brush muted, Brush accent, Brush panel, Brush border, Action<int,TriggerTuning> edit, Action undo, Action redo, Brush selected, Brush control, Func<bool> isLinked, Action<int> copy, Action<int> toggleLink)
    {
        this.getBridge = getBridge;
        this.isLinked = isLinked;
        accentBrush=accent; borderBrush=border; selectedBrush=selected; controlBrush=control;
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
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
        Resources[typeof(ScrollBar)] = (Style)System.Windows.Markup.XamlReader.Parse(AppTheme.Markup(scrollStyle));
        var root = new StackPanel { Margin = new Thickness(2,6,2,0) };
        Content = root;
        TextBlock Label(string value, double size, Brush color) => new() { Text = value, FontSize = size, Foreground = color, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,8) };
        status = Label("Waiting for controller", 13, muted);
        root.Children.Add(status);
        var selectorRow = new System.Windows.Controls.Primitives.UniformGrid { Columns=2, Margin=new Thickness(0,0,0,8) };
        for(int i=0;i<2;i++) { int index=i; var b=new Button { Content=i==0?"LEFT TRIGGER · L2 / LT":"RIGHT TRIGGER · R2 / RT", Margin=new Thickness(2), Padding=new Thickness(6), MinHeight=32 }; b.Click+=(_,__)=>SelectTrigger(index); selectors[i]=b; selectorRow.Children.Add(b); }
        root.Children.Add(selectorRow);
        root.Children.Add(Label("Trigger Synchronization",14,text));
        var copyRow = new UniformGrid { Columns=2, Margin=new Thickness(0,0,0,4) };
        copyLeft = new Button { Content="Copy L2 → R2", Margin=new Thickness(2), Padding=new Thickness(4) };
        copyRight = new Button { Content="Copy R2 → L2", Margin=new Thickness(2), Padding=new Thickness(4) };
        copyLeft.Click += (_,__) => { copy(0); Refresh(); };
        copyRight.Click += (_,__) => { copy(1); Refresh(); };
        copyRow.Children.Add(copyLeft); copyRow.Children.Add(copyRight); root.Children.Add(copyRow);
        linkButton = new Button { Content="Link Triggers: OFF", Margin=new Thickness(2,0,2,8), Padding=new Thickness(5) };
        linkButton.ToolTip="Synchronize settings only; physical inputs remain independent.";
        linkButton.Click += (_,__) => { toggleLink(selectedTrigger); Refresh(); };
        root.Children.Add(linkButton);
        var grid = new StackPanel();
        root.Children.Add(grid);
        for (int i = 0; i < 2; i++)
        {
            var stack = new StackPanel();
            stack.Children.Add(Label("Live Input", 14, text));
            for (int j = 0; j < 2; j++)
            {
                int k = i * 2 + j;
                var meter = new Grid { Margin=new Thickness(0,3,0,7) };
                meter.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(125) });
                meter.ColumnDefinitions.Add(new ColumnDefinition());
                meter.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(62) });
                var caption=Label(j==0?"Physical Input":"Processed Output",12,muted); caption.Margin=new Thickness(0); caption.VerticalAlignment=VerticalAlignment.Center; meter.Children.Add(caption);
                values[k]=Label("—",13,text); values[k].Margin=new Thickness(0); values[k].HorizontalAlignment=HorizontalAlignment.Right; values[k].VerticalAlignment=VerticalAlignment.Center; Grid.SetColumn(values[k],2); meter.Children.Add(values[k]);
                bars[k]=new ProgressBar { Minimum=0, Maximum=100, Height=8, Foreground=accent, Background=border, BorderThickness=new Thickness(0), VerticalAlignment=VerticalAlignment.Center };
                bars[k].Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ProgressBar"><Grid x:Name="PART_Track" Background="{TemplateBinding Background}" ClipToBounds="True"><Border x:Name="PART_Indicator" HorizontalAlignment="Left" Background="{TemplateBinding Foreground}" CornerRadius="3"/></Grid></ControlTemplate>
                """); Grid.SetColumn(bars[k],1); meter.Children.Add(bars[k]); stack.Children.Add(meter);
            }
            stack.Children.Add(Label("Deadzone & Sensitivity",14,text));
            int index=i;
            for(int j=0;j<3;j++) {
                int axis=j;
                var row=new Grid { Margin=new Thickness(0,3,0,5) }; row.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(125) }); row.ColumnDefinitions.Add(new ColumnDefinition()); row.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(62) });
                var caption=Label(j==0?"Inner Deadzone":j==1?"Outer Deadzone":"Sensitivity",12,muted); caption.Margin=new Thickness(0); caption.VerticalAlignment=VerticalAlignment.Center; row.Children.Add(caption);
                labels[i,j]=Label("0%",13,text); labels[i,j].Margin=new Thickness(0); labels[i,j].HorizontalAlignment=HorizontalAlignment.Right; labels[i,j].VerticalAlignment=VerticalAlignment.Center; Grid.SetColumn(labels[i,j],2); row.Children.Add(labels[i,j]);
                var slider=new Slider { Minimum=0, Maximum=j==2?200:40, TickFrequency=1, IsSnapToTickEnabled=true, Margin=new Thickness(0,0,0,5) }; sliders[i,j]=slider; slider.VerticalAlignment=VerticalAlignment.Center; Grid.SetColumn(slider,1); row.Children.Add(slider); stack.Children.Add(row);
                slider.ValueChanged += (_,__) => { if(loading || !getBridge().PhysicalConnected) return; var pair=getBridge().Tunings; var t=index==0?pair.LeftTrigger:pair.RightTrigger; edit(index,axis==0?t with { Inner=slider.Value/100 }:axis==1?t with { Outer=slider.Value/100 }:t with { Sensitivity=slider.Value==100?null:slider.Value/100 }); };
            }
            var reset=new Button { Content="Reset Deadzones", Margin=new Thickness(0,8,0,0) }; reset.Click += (_,__)=> { var p=getBridge().Tunings; var t=index==0?p.LeftTrigger:p.RightTrigger; edit(index,t with { Inner=0, Outer=0 }); }; stack.Children.Add(reset);
            var presetRow=new System.Windows.Controls.Primitives.UniformGrid { Columns=6, Margin=new Thickness(0,8,0,0) };
            for(int k=0;k<SensitivityPresets.Length;k++) { int value=SensitivityPresets[k]; var b=new Button { Content=$"{value}%", Margin=new Thickness(2), Padding=new Thickness(4,6,4,6) }; b.Click+=(_,__)=>sliders[index,2].Value=value; presets[index,k]=b; presetRow.Children.Add(b); }
            stack.Children.Add(presetRow);
            var resetSensitivity=new Button { Content="Reset Sensitivity", Margin=new Thickness(0,8,0,0) }; resetSensitivity.Click+=(_,__)=>sliders[index,2].Value=100; stack.Children.Add(resetSensitivity);
            var curveButton = new Button { Content="Edit Response Curve", Margin=new Thickness(0,8,0,0) }; curveButtons[i]=curveButton;
            curveButton.Click += (_,__) => {
                var bridge=getBridge(); if(!bridge.PhysicalConnected || !bridge.Latest.Triggers.Available) return;
                var pair=bridge.Tunings; var original=index==0?pair.LeftTrigger:pair.RightTrigger;
                var editor=new TriggerCurveWindow(original,index,()=>bridge.Latest.Triggers,text,muted,accent,panel,border,selected,control);
                editor.Owner=Window.GetWindow(this);
                if(editor.ShowDialog()==true && ReferenceEquals(bridge,getBridge()) && bridge.PhysicalConnected) {
                    var current=bridge.Tunings; var tuning=index==0?current.LeftTrigger:current.RightTrigger;
                    edit(index,tuning with { Exponent=editor.Result.Exponent, CustomCurve=editor.Result.CustomCurve });
                }
            }; stack.Children.Add(curveButton);
            stack.Children.Add(Label("Hair Trigger",14,text));
            var hair = new Button { Content="Hair Trigger: OFF", Margin=new Thickness(0,2,0,6) }; hairButtons[i]=hair;
            hair.Click += (_,__) => { var p=getBridge().Tunings; var t=index==0?p.LeftTrigger:p.RightTrigger; edit(index,t with { HairEnabled=!t.HairEnabled }); };
            stack.Children.Add(hair);
            for(int j=0;j<2;j++) {
                int axis=j;
                var row=new Grid { Margin=new Thickness(0,3,0,5) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(125) }); row.ColumnDefinitions.Add(new ColumnDefinition()); row.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(62) });
                var caption=Label(j==0?"Activation Threshold":"Release Threshold",12,muted); caption.Margin=new Thickness(0); caption.VerticalAlignment=VerticalAlignment.Center; row.Children.Add(caption);
                var valueLabel=Label("0%",13,text); valueLabel.Margin=new Thickness(0); valueLabel.HorizontalAlignment=HorizontalAlignment.Right; valueLabel.VerticalAlignment=VerticalAlignment.Center; Grid.SetColumn(valueLabel,2); row.Children.Add(valueLabel); hairLabels[i,j]=valueLabel;
                var slider=new Slider { Minimum=j==0?1:0, Maximum=j==0?100:99, TickFrequency=1, IsSnapToTickEnabled=true, VerticalAlignment=VerticalAlignment.Center }; hairSliders[i,j]=slider; Grid.SetColumn(slider,1); row.Children.Add(slider); stack.Children.Add(row);
                slider.ValueChanged+=(_,__)=> { if(loading || !getBridge().PhysicalConnected) return; var p=getBridge().Tunings; var t=index==0?p.LeftTrigger:p.RightTrigger; double v=slider.Value/100; if(axis==0) edit(index,t with { Activation=v, Release=Math.Min(t.EffectiveRelease,Math.Max(0,v-.01)) }); else edit(index,t with { Release=Math.Min(v,Math.Max(0,t.EffectiveActivation-.01)) }); };
            }
            var hairPresets=new UniformGrid { Columns=3, Margin=new Thickness(0,4,0,0) };
            foreach(var preset in new[]{(5,2),(15,5),(30,10)}) { var b=new Button { Content=$"{preset.Item1}% / {preset.Item2}%", Margin=new Thickness(2) }; b.Click+=(_,__)=> { var p=getBridge().Tunings; var t=index==0?p.LeftTrigger:p.RightTrigger; edit(index,t with { Activation=preset.Item1/100.0, Release=preset.Item2/100.0 }); }; hairPresets.Children.Add(b); }
            stack.Children.Add(hairPresets);
            var card = new Border { Background = panel, BorderBrush = border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(10), Margin = new Thickness(0,0,0,8), Child = stack };
            cards[i]=card; grid.Children.Add(card);
        }
        SelectTrigger(0);
        root.Children.Add(Label("Output meters show calculated values, not feedback from the virtual driver.",13,muted));
        timer.Tick += Tick;
        Loaded += (_,__) => { Refresh(); timer.Start(); };
        Unloaded += (_,__) => timer.Stop();
        Refresh();
    }
    void Tick(object? sender, EventArgs e) => Refresh();
    void Refresh()
    {
        var bridge = getBridge(); var sample = bridge.Latest.Triggers;
        bool available = bridge.PhysicalConnected && sample.Available;
        bool linked = isLinked();
        copyLeft.IsEnabled = copyRight.IsEnabled = linkButton.IsEnabled = available;
        linkButton.Content = linked ? "Link Triggers: ON" : "Link Triggers: OFF";
        linkButton.Background = linked ? selectedBrush : controlBrush;
        linkButton.BorderBrush = linked ? accentBrush : borderBrush;
        status.Text = !bridge.PhysicalConnected ? "Connect a controller" : available ? "Analog triggers detected" : "Trigger data unavailable for this controller or report";
        for (int i = 0; i < 4; i++)
        {
            var current = i%2==0 ? sample : bridge.Latest.ProcessedTriggers;
            double value = (i < 2 ? current.LeftOutput : current.RightOutput) * 100;
            bars[i].Value = available ? value : 0;
            values[i].Text = available ? $"{value:F1}%" : "—";
        }
        loading=true;
        try { var pair=bridge.Tunings; for(int i=0;i<2;i++) { var t=i==0?pair.LeftTrigger:pair.RightTrigger; hairButtons[i].IsEnabled=available; hairButtons[i].Content=t.HairEnabled?"Hair Trigger: ON":"Hair Trigger: OFF"; hairButtons[i].Background=t.HairEnabled?selectedBrush:controlBrush; hairButtons[i].BorderBrush=t.HairEnabled?accentBrush:borderBrush; hairSliders[i,0].Value=t.EffectiveActivation*100; hairSliders[i,1].Maximum=Math.Max(0,Math.Round(t.EffectiveActivation*100)-1); hairSliders[i,1].Value=t.EffectiveRelease*100; for(int h=0;h<2;h++) { hairSliders[i,h].IsEnabled=available && t.HairEnabled; hairLabels[i,h].Text=$"{hairSliders[i,h].Value:F0}%"; } curveButtons[i].IsEnabled=available; curveButtons[i].Content=t.CustomCurve!=null?"Edit Response Curve · Custom":$"Edit Response Curve · {t.EffectiveExponent:F2}"; for(int j=0;j<3;j++) { double v=(j==0?t.Inner:j==1?t.Outer:t.EffectiveSensitivity)*100; sliders[i,j].Value=v; sliders[i,j].IsEnabled=available; labels[i,j].Text=$"{v:F0}%"; } for(int k=0;k<SensitivityPresets.Length;k++) { var b=presets[i,k]; bool active=Math.Abs(t.EffectiveSensitivity*100-SensitivityPresets[k])<.001; b.Background=active?selectedBrush:controlBrush; b.BorderBrush=active?accentBrush:borderBrush; b.IsEnabled=available; } } } finally { loading=false; }
    }
    public void Dispose() { timer.Stop(); timer.Tick -= Tick; }
}

using System;
using System.IO;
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
            new Program().Run(new MainWindow());
        }
        catch (Exception ex)
        {
            File.WriteAllText("crash.log", ex.ToString());

            MessageBox.Show(
                ex.ToString(),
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

    static SolidColorBrush RGB(string hex)
    {
        var brush = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString(hex)
        );

        brush.Freeze();

        return brush;
    }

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

    readonly Bridge bridge = new();
    readonly PerformanceHistory history = new();
    PerformanceWindow? performanceWindow;
    ProfileManager? profiles;
    readonly TextBlock profileStatus = new();
    readonly TextBlock curveStatus = new();
    VirtualOutput? virtualOutput;
    string physicalModel = "";
    string physicalConnection = "";

    CancellationTokenSource? cancel;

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
        Fill = Brushes.White,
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
    readonly Dictionary<string, TextBlock> values = new();
    readonly Dictionary<string, Button> outerButtons = new();
    readonly Dictionary<string, Button> innerButtons = new();

    readonly Dictionary<string, StackPanel> sliderRows = new();

    Button leftStickButton = null!;
    Button rightStickButton = null!;

    Button advancedYButton = null!;
    Button advancedXButton = null!;

    int selectedStick = 0;

    bool loading = true;
    bool connected = false;

    bool advancedY = false;
    bool advancedX = false;

    string selectedOuter = "Default";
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

    public MainWindow()
    {
        Title = "BANGPad - 0.2.0 Beta";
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
        try { profiles = new ProfileManager(); bridge.SetTunings(profiles.Active.Pair); }
        catch (Exception ex) { MessageBox.Show("Profiles unavailable: " + ex.Message); }
        CreateStyles();
        CreateInterface();

        Load();

        timer.Tick += (_, _) => Draw();

        timer.Start();

        Loaded += (_, _) => Connect();

        Closing += (_, e) =>
        {
            if (!ConfirmProfileChanges()) { e.Cancel = true; return; }
            performanceWindow?.Close();
            timer.Stop();
            virtualOutput?.Dispose();
            cancel?.Cancel();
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
                                    HorizontalAlignment="Center"
                                    VerticalAlignment="Center"/>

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
            (ResourceDictionary)XamlReader.Parse(xaml)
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

            Padding = new Thickness(12, 9, 12, 9),

            Margin = new Thickness(0, 15, 0, 10),

            Child = Text(title, 13, TextColor, true)
        });
    }

    ScrollViewer Scroll(UIElement content)
    {
        return new ScrollViewer
        {
            Content = content,

            VerticalScrollBarVisibility =
                ScrollBarVisibility.Auto,

            HorizontalScrollBarVisibility =
                ScrollBarVisibility.Disabled
        };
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

        Content = root;

        // HEADER

        var header = new DockPanel
        {
            Margin = new Thickness(0, 0, 0, 18)
        };

        DockPanel.SetDock(header, Dock.Top);

        root.Children.Add(header);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal
        };

        DockPanel.SetDock(actions, Dock.Right);

        header.Children.Add(actions);

        actions.Children.Add(
            MakeButton("Reconnect", Connect)
        );

        actions.Children.Add(
            MakeButton("Disconnect", () => { virtualOutput?.Stop(); cancel?.Cancel(); })
        );

        actions.Children.Add(
            MakeButton("HidHide", OpenHidHide)
        );

        actions.Children.Add(MakeButton("Calibration", () =>
        {
            if (!bridge.PhysicalConnected) { MessageBox.Show("Connect a controller first."); return; }
            new CalibrationWindow(bridge) { Owner = this }.ShowDialog();
        }));

        var virtualButton = MakeButton(
            "Virtual Output: OFF",
            () => { }
        );

        virtualButton.IsEnabled = false;

        virtualOutput = new VirtualOutput(bridge, virtualButton);

        actions.Children.Add(virtualButton);
        actions.Children.Add(MakeButton("Performance", OpenPerformance));

        var branding = new StackPanel();

        header.Children.Add(branding);

        var logo = new StackPanel
        {
            Orientation = Orientation.Horizontal
        };
        logo.Children.Add(new Image
        {
            Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/BANGPad.png")),
            Width = 48, Height = 48, Margin = new Thickness(0,0,10,0)
        });

        logo.Children.Add(
            Text("BANG", 32, AccentColor, true)
        );

        logo.Children.Add(
            Text("Pad", 32, TextColor, true)
        );

        var version = Text(
            "0.2.0 BETA",
            11,
            MutedColor
        );

        version.Margin = new Thickness(16, 0, 0, 0);

        logo.Children.Add(version);

        branding.Children.Add(logo);

        status.Text = "Searching for physical controller...";
        status.Foreground = MutedColor;

        branding.Children.Add(status);
        calibrationStatus.Foreground = MutedColor;
        branding.Children.Add(calibrationStatus);
        profileStatus.Foreground = MutedColor;
        branding.Children.Add(profileStatus);
        RefreshProfileStatus();

        // FOOTER

        metrics.Foreground = MutedColor;
        metrics.TextWrapping = TextWrapping.Wrap;
        metrics.Margin = new Thickness(4, 14, 4, 0);

        DockPanel.SetDock(metrics, Dock.Bottom);

        root.Children.Add(metrics);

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
                Width = new GridLength(185)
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

        root.Children.Add(columns);

        // ======================================
        // LEFT PANEL
        // ======================================

        var visualPanel = new StackPanel();

        var visualTitle = Text(
            "DEADZONE VISUALIZER",
            15,
            TextColor,
            true
        );

        visualTitle.HorizontalAlignment =
            HorizontalAlignment.Center;

        visualPanel.Children.Add(visualTitle);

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

        visualPanel.Children.Add(stickButtons);

        plot.Children.Add(geometryLayer);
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
                MaxHeight = 470,
                Child = plot
            }
        };

        visualPanel.Children.Add(plotContainer);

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

        visualPanel.Children.Add(inputGrid);

        var visualCard = Card(Scroll(visualPanel));

        Grid.SetColumn(visualCard, 0);

        columns.Children.Add(visualCard);

        // ======================================
        // MIDDLE PANEL - OUTER SHAPE
        // ======================================

        var outerPanel = new StackPanel();

        var outerTitle = Text(
            "OUTER SHAPE",
            13,
            TextColor,
            true
        );

        outerTitle.HorizontalAlignment =
            HorizontalAlignment.Center;

        outerPanel.Children.Add(outerTitle);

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

        var outerCard = Card(Scroll(outerPanel));

        outerCard.Margin =
            new Thickness(12, 0, 12, 0);

        Grid.SetColumn(outerCard, 1);

        columns.Children.Add(outerCard);

        // ======================================
        // RIGHT PANEL - PRECISION TUNING
        // ======================================

        var tuningPanel = new StackPanel();

        var tuningTitle = Text(
            "PRECISION TUNING",
            15,
            TextColor,
            true
        );

        tuningTitle.HorizontalAlignment =
            HorizontalAlignment.Center;

        tuningPanel.Children.Add(tuningTitle);

        Heading(
            tuningPanel,
            "Directional Deadzones"
        );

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
            Columns = 3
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

        Heading(tuningPanel, "Response Curve");

        AddSlider(
            tuningPanel,
            "Curve",
            "Response Exponent",
            0.2,
            3
        );

        tuningPanel.Children.Add(curveStatus);
        tuningPanel.Children.Add(MakeButton("Edit Response Curve", EditCurve));

        // PROFILES

        Heading(tuningPanel, "Profiles");

        var profileButtons = new UniformGrid
        {
            Columns = 2
        };

        profileButtons.Children.Add(
            MakeButton("Save Profile", SaveProfile)
        );

        profileButtons.Children.Add(
            MakeButton("Manage Profiles", LoadProfile)
        );

        tuningPanel.Children.Add(profileButtons);

        tuningPanel.Children.Add(
            MakeButton("Reset Settings", ResetSettings)
        );

        var tuningCard = Card(Scroll(tuningPanel));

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
            Content = content,
            Height = 125,
            Margin = new Thickness(0, 12, 0, 0)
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

        button.FontSize = 11;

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
        var container = new StackPanel
        {
            Margin = new Thickness(0, 4, 0, 0)
        };

        var row = new DockPanel();

        var number = new TextBlock
        {
            Text = "0.000",
            Foreground = AccentColor,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 13,
            MinWidth = 65,
            TextAlignment = TextAlignment.Right
        };

        DockPanel.SetDock(number, Dock.Right);

        row.Children.Add(number);

        row.Children.Add(Text(title));

        container.Children.Add(row);

        var slider = new Slider
        {
            Minimum = minimum,
            Maximum = maximum,
            TickFrequency = 0.005,
            SmallChange = 0.005,
            LargeChange = 0.05,
            IsSnapToTickEnabled = true,
            IsMoveToPointEnabled = true
        };

        sliders[key] = slider;
        values[key] = number;
        sliderRows[key] = container;

        slider.ValueChanged += (_, _) =>
        {
            number.Text =
                slider.Value.ToString("F3");

            Update();
        };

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

    void RefreshButtons()
    {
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
        selectedStick = index;

        Load();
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
        RefreshCurveStatus();

        foreach (var item in sliders)
        {
            values[item.Key].Text =
                item.Value.Value.ToString("F3");
        }

        RefreshButtons();
        RefreshVisibility();

        lastGeometry = null;

        loading = false;
    }

    void Update()
    {
        if (loading || sliders.Count != 9)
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
            CustomCurve: Current.CustomCurve
        );

        if (selectedStick == 0)
            bridge.Left = tuning;
        else
            bridge.Right = tuning;
        RefreshProfileStatus();
    }

    void RefreshCurveStatus()
    {
        bool custom = Current.CustomCurve != null;
        curveStatus.Text = custom ? "Custom curve active" : "Exponent curve active";
        curveStatus.Foreground = AccentColor;
        sliders["Curve"].IsEnabled = !custom;
    }

    void EditCurve()
    {
        var original = Current;
        int stick = selectedStick;
        void Preview(ResponseCurve? curve)
        {
            var t = original with { CustomCurve = curve };
            if (stick == 0) bridge.Left = t; else bridge.Right = t;
        }
        var editor = new ResponseCurveWindow(original, stick == 0 ? "Left Stick" : "Right Stick", Preview, () => bridge.Latest, stick == 1) { Owner = this };
        try { if (editor.ShowDialog() != true) Preview(original.CustomCurve); }
        catch { Preview(original.CustomCurve); throw; }
        finally { Load(); RefreshProfileStatus(); }
    }

    void ResetSettings()
    {
        var tuning = new Tuning(
            Shape: "Disabled",
            OuterShape: "Default"
        );

        if (selectedStick == 0)
            bridge.Left = tuning;
        else
            bridge.Right = tuning;

        Load();
        RefreshProfileStatus();
    }

    // ==========================================
    // PROFILES
    // ==========================================

    void RefreshProfileStatus()
    {
        profileStatus.Text = profiles == null ? "Profiles unavailable" :
            "Profile: " + profiles.Active.Name + (profiles.Active.Pair != bridge.Tunings ? " * (unsaved)" : "");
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
        if (profiles == null || !ConfirmProfileChanges()) return false;
        profiles.Activate(id);
        bridge.SetTunings(profiles.Active.Pair);
        Load(); RefreshProfileStatus(); return true;
    }

    void LoadProfile()
    {
        if (profiles == null) { MessageBox.Show("Profiles unavailable."); return; }
        new ProfileWindow(profiles, () => bridge.Tunings, ActivateProfile, SaveProfile) { Owner = this }.ShowDialog();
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

    async void Connect()
    {
        if (cancel != null)
            return;

        try
        {
            HidHideManager.Authorize();
            var devices = Devices.Find();

            if (devices.Length == 0)
            {
                status.Text =
                    "No supported physical controller detected.";

                status.Foreground = AccentColor;

                return;
            }

            string? devicePath = devices.Length == 1 ? devices[0] : SelectController(devices);
            if (devicePath == null) { status.Text = "Controller selection cancelled."; return; }
            virtualOutput?.SetPhysicalPath(devicePath);

            var adapter = ControllerRegistry.Resolve(devicePath);
            string model = adapter.Model;

            physicalModel = model;
            physicalConnection = adapter.Connection;
            cancel = new CancellationTokenSource();

            connected = true;

            status.Text =
                $"● {model} | {adapter.Connection} | Physical Input";

            status.Foreground = GreenColor;

            var token = cancel.Token;

            await Task.Run(() =>
                bridge.ReadPhysical(
                    devicePath,
                    token
                )
            );

            status.Text = "Controller disconnected.";
            status.Foreground = MutedColor;
        }
        catch (OperationCanceledException)
        {
            status.Text = "Controller disconnected.";
            status.Foreground = MutedColor;
        }
        catch (Exception ex)
        {
            status.Text = $"Error: {ex.Message}";
            status.Foreground = AccentColor;
        }
        finally
        {
            connected = false;

            cancel?.Dispose();
            cancel = null;
        }
    }

    void OpenPerformance()
    {
        if (performanceWindow != null) { performanceWindow.Activate(); return; }
        performanceWindow = new PerformanceWindow(bridge, history) { Owner = this };
        performanceWindow.Closed += (_, _) => performanceWindow = null;
        performanceWindow.Show();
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

        if (t.Outer > 0)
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

        if (t.OuterShape == "Square")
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
        const double c = 200;
        const double r = 190;

        var t = Current;

        // Rebuild geometry only when settings change.

        if (lastGeometry != t)
        {
            DrawGeometry(t);

            lastGeometry = t;
        }

        var s = bridge.Latest;
        var cal = bridge.Calibration;
        calibrationStatus.Text = $"Calibration: L {(cal.Enabled && cal.Left != null ? "ON" : "OFF")} | R {(cal.Enabled && cal.Right != null ? "ON" : "OFF")}";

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

        if (bridge.PhysicalConnected)
        {
            string mode = bridge.VirtualConnected ? "ON" :
                bridge.VirtualRequested ? "Starting..." : "OFF";
            status.Text = $"● {physicalModel} | {physicalConnection} | {bridge.Status}";
            status.Foreground = string.IsNullOrEmpty(bridge.VirtualError)
                ? GreenColor : AccentColor;
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            if (System.Diagnostics.Stopwatch.GetElapsedTime(lastPerformanceRefresh, now).TotalMilliseconds >= 250)
            {
                lastPerformanceRefresh = now;
                var p = bridge.Performance.Read();
                history.Add(bridge, p);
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
            }
        }
    }
}
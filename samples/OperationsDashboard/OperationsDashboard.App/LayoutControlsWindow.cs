using RPF.Samples.LayoutControlLab;
using G = RPF.Samples.LayoutControlLab.LayoutSceneGeometry;

namespace OperationsDashboard.App;

/// <summary>Displays actual canonical Control callbacks and returned layout sizes during resizing.</summary>
public sealed class LayoutControlsWindow : Window
{
    /// <summary>The bounded window width.</summary>
    private const int WindowWidth = 540;

    /// <summary>The bounded window height and stage width.</summary>
    private const int WindowHeight = 300;

    /// <summary>The stage height.</summary>
    private const int StageHeight = 120;

    /// <summary>The scene's outer margin.</summary>
    private const int SceneMargin = 16;

    /// <summary>The button's vertical spacing.</summary>
    private const int ButtonSpacing = 8;

    /// <summary>The expanded interactive content width.</summary>
    private const int ExpandedWidth = 90;

    /// <summary>The expanded interactive content height.</summary>
    private const int ExpandedHeight = 50;

    /// <summary>The control whose returned content size can be changed interactively.</summary>
    private readonly LayoutProbeControl _probe = new();

    /// <summary>The displayed measurements taken after real layout.</summary>
    private readonly TextBlock _status = new();

    /// <summary>Initializes a new instance of the <see cref="LayoutControlsWindow"/> class.</summary>
    public LayoutControlsWindow()
    {
        Title = "Control layout lab";
        Width = WindowWidth;
        Height = WindowHeight;
        var panel = new StackPanel { Margin = new Thickness(SceneMargin) };
        panel.Children.Add(new TextBlock { Text = "The red control returns its own size from the canonical WPF overrides." });
        var stage = new Border
        {
            Width = WindowHeight,
            Height = StageHeight,
            Background = Brushes.White,
            Child = _probe,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        panel.Children.Add(stage);
        var resize = new Button { Content = "Toggle content size", Margin = new Thickness(0, ButtonSpacing, 0, ButtonSpacing) };
        resize.Click += ResizeControl;
        panel.Children.Add(resize);
        panel.Children.Add(_status);
        Content = panel;
        Loaded += SceneLoaded;
    }

    /// <summary>Records the first completed scene layout.</summary>
    /// <param name="sender">The loaded window.</param>
    /// <param name="e">The load event.</param>
    private void SceneLoaded(object sender, RoutedEventArgs e) => RefreshStatus();

    /// <summary>Changes actual control content geometry and records the resulting callback counts.</summary>
    /// <param name="sender">The resize button.</param>
    /// <param name="e">The click event.</param>
    private void ResizeControl(object sender, RoutedEventArgs e)
    {
        _probe.Extent = _probe.Extent.Width == G.SmallWidth ? new Size(ExpandedWidth, ExpandedHeight) : new Size(G.SmallWidth, G.SmallHeight);
        RefreshStatus();
    }

    /// <summary>Runs pending layout and presents the real geometry and override counts.</summary>
    private void RefreshStatus()
    {
        _probe.UpdateLayout();
        var desired = _probe.DesiredSize;
        var rendered = _probe.RenderSize;
        _status.Text = string.Create(CultureInfo.InvariantCulture,
            $"Desired {desired.Width}×{desired.Height}; rendered {rendered.Width}×{rendered.Height}; M {_probe.MeasureCalls}; A {_probe.ArrangeCalls}");
    }
}

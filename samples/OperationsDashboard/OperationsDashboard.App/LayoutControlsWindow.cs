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

    /// <summary>The expanded height accommodating the inherited content-control scene.</summary>
    private const int ContentWindowHeight = 680;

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

    /// <summary>The bounded set of real inherited content and item replacement/base-forwarding scenes.</summary>
    private readonly IContentLayoutProbe[] _contentScenes =
    [
        new ContentLayoutProbe(), new UserLayoutProbe(), new ContentLayoutProbe(true), new UserLayoutProbe(true),
        new ItemsLayoutProbe(), new ItemsLayoutProbe(true), new HeaderedLayoutProbe(), new HeaderedLayoutProbe(true),
        new HeaderedContentLayoutProbe(), new HeaderedContentLayoutProbe(true),
    ];

    /// <summary>The retained stage that owns the currently selected content-control scene.</summary>
    private readonly Border _contentStage = new()
    {
        Width = WindowHeight,
        Height = StageHeight,
        Background = Brushes.White,
        HorizontalAlignment = HorizontalAlignment.Left,
    };

    /// <summary>The displayed real inherited callback and geometry observations.</summary>
    private readonly TextBlock _contentStatus = new();

#if RPF_PORTABLE
    /// <summary>The portable template factory and its live layout observations.</summary>
    private readonly TemplateProbeControl _templateProbe = new();

    /// <summary>The displayed template callback counts.</summary>
    private readonly TextBlock _templateStatus = new();
#endif

    /// <summary>The current scene within the finite content-control set.</summary>
    private int _contentIndex;

    /// <summary>Initializes a new instance of the <see cref="LayoutControlsWindow"/> class.</summary>
    public LayoutControlsWindow()
    {
        Title = "Control, content, item and header layout lab";
        Width = WindowWidth;
        Height = ContentWindowHeight;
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
        panel.Children.Add(new TextBlock { Text = "Content/User/Items/HeaderedItems/HeaderedContent: red replaces layout; base scenes retain blue content and a green header." });
        var mode = new Button { Content = "Next content layout mode", Margin = new Thickness(0, ButtonSpacing, 0, ButtonSpacing) };
        mode.Click += ChangeContentMode;
        panel.Children.Add(mode);
        _contentStage.Child = _contentScenes[_contentIndex].Element;
        panel.Children.Add(_contentStage);
        panel.Children.Add(_contentStatus);
#if RPF_PORTABLE
        panel.Children.Add(new TextBlock { Text = "RPF template factory: blue content forwards through Control layout." });
        panel.Children.Add(new Border { Width = WindowHeight, Height = 50, Background = Brushes.White, Child = _templateProbe, HorizontalAlignment = HorizontalAlignment.Left });
        panel.Children.Add(_templateStatus);
#else
        panel.Children.Add(new TextBlock { Text = "RPF template factory is a portable extension." });
#endif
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
        _contentScenes[_contentIndex].Extent = _probe.Extent;
        RefreshStatus();
    }

    /// <summary>Switches the actual stage owner through all ten inherited layout scenes.</summary>
    /// <param name="sender">The mode button.</param>
    /// <param name="e">The routed click event.</param>
    private void ChangeContentMode(object sender, RoutedEventArgs e)
    {
        _contentIndex = (_contentIndex + 1) % _contentScenes.Length;
        var current = _contentScenes[_contentIndex];
        current.Extent = _probe.Extent;
        _contentStage.Child = current.Element;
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
        var current = _contentScenes[_contentIndex];
        current.Element.UpdateLayout();
        var contentDesired = current.Element.DesiredSize;
        var contentRendered = current.Element.RenderSize;
        var geometry = string.Create(CultureInfo.InvariantCulture,
            $"desired {contentDesired.Width}×{contentDesired.Height}; rendered {contentRendered.Width}×{contentRendered.Height}");
        _contentStatus.Text = string.Create(CultureInfo.InvariantCulture,
            $"{current.Element.GetType().Name}, base={current.ForwardToBase}; {geometry}; M {current.MeasureCalls}; A {current.ArrangeCalls}");
#if RPF_PORTABLE
        _templateProbe.UpdateLayout();
        _templateStatus.Text = $"Factory {_templateProbe.FactoryCalls}; applied {_templateProbe.ApplicationCalls}; M {_templateProbe.MeasureCalls}; A {_templateProbe.ArrangeCalls}";
#endif
    }
}

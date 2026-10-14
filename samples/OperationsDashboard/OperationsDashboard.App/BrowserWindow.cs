namespace OperationsDashboard.App;

/// <summary>Demonstrates independent browser views and retained browser documents.</summary>
public sealed class BrowserWindow : Window
{
    private readonly List<BrowserPane> _panes = [];

    /// <summary>Initializes the browser demonstration.</summary>
    public BrowserWindow()
    {
        Title = "Nexus Operations · browser laboratory";
        Width = 1280;
        Height = 920;
        Background = Brushes.WhiteSmoke;
        var layout = new Grid { Margin = new Thickness(12) };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition());
        layout.RowDefinitions.Add(new RowDefinition());
        layout.Children.Add(new TextBlock { Text = "Independent views · local DOM counters · retained tabs · WebGL water and sound presets", Foreground = Brushes.Black, Margin = new Thickness(4, 0, 4, 8) });
        var independent = new Grid();
        independent.ColumnDefinitions.Add(new ColumnDefinition());
        independent.ColumnDefinitions.Add(new ColumnDefinition());
        LeftPane = AddPane("LeftBrowser", "Independent left view");
        RightPane = AddPane("RightBrowser", "Independent right view");
        independent.Children.Add(LeftPane.View);
        Grid.SetColumn(RightPane.View, 1);
        independent.Children.Add(RightPane.View);
        Grid.SetRow(independent, 1);
        layout.Children.Add(independent);
        BrowserTabs = new TabControl { Name = "BrowserTabs", Margin = new Thickness(0, 8, 0, 0) };
#if RPF_PORTABLE_PROBE
        BrowserTabs.RetainsContent = true;
#endif
        for (var index = 1; index <= 3; index++)
        {
            var pane = AddPane("TabBrowser" + index.ToString(CultureInfo.InvariantCulture), "Retained tab " + index.ToString(CultureInfo.InvariantCulture));
            BrowserTabs.Items.Add(new TabItem { Header = "Browser " + index.ToString(CultureInfo.InvariantCulture), Content = pane.View });
        }

        BrowserTabs.SelectedIndex = 0;
        Grid.SetRow(BrowserTabs, 2);
        layout.Children.Add(BrowserTabs);
        Content = layout;
    }

    /// <summary>Gets the left independent pane.</summary>
    public BrowserPane LeftPane { get; }

    /// <summary>Gets the right independent pane.</summary>
    public BrowserPane RightPane { get; }

    /// <summary>Gets the retained browser tabs.</summary>
    public TabControl BrowserTabs { get; }

    /// <summary>Gets all five independent browser panes.</summary>
    public IReadOnlyList<BrowserPane> BrowserPanes => _panes;

    private BrowserPane AddPane(string name, string title)
    {
        var pane = new BrowserPane(name, title);
        _panes.Add(pane);
        return pane;
    }
}

/// <summary>Composes browser navigation controls with one independently owned document.</summary>
public sealed class BrowserPane
{
    private const int MaximumLocationLength = 96;

    private const string Fixture = """
        <!doctype html><html><head><meta charset="utf-8"><title>Local browser fixture</title>
        <style>body{font:18px sans-serif;background:#e6f2ff;color:#14243c;padding:100px 24px 24px}button,input{font:inherit;padding:10px}#counter{font-size:36px}</style>
        <script>var counter=0;function incrementCounter(){counter++;document.getElementById('counter').textContent=counter;return counter;}function readCounter(){return counter;}window.addEventListener('load',function(){document.getElementById('event').textContent='Window load event received';});</script>
        </head><body><h2>Independent local document</h2><p id="event">Waiting for window load</p><p>DOM counter: <span id="counter">0</span></p><button onclick="incrementCounter()">Increment in page</button><p><input placeholder="Type here to test browser input"></p><p>Use the C# counter button, then switch tabs and return. Each document keeps its own counter.</p></body></html>
        """;
    private bool _started;

    /// <summary>Initializes the pane and its local document.</summary>
    public BrowserPane(string name, string title)
    {
        Browser = new WebBrowser { Name = name };
        Address = new TextBox { Name = name + "Address", Text = "about:blank", Foreground = Brushes.Black, Background = Brushes.White, MinWidth = 180, Margin = new Thickness(4) };
        Status = new TextBlock { Name = name + "Status", Text = "Local fixture waiting for view", Foreground = Brushes.Black, TextWrapping = TextWrapping.NoWrap, Height = 22, ClipToBounds = true, Margin = new Thickness(4) };
        View = new Grid { Margin = new Thickness(4), Background = Brushes.White };
        View.RowDefinitions.Add(new RowDefinition());
        View.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var toolbar = new Grid { Background = Brushes.WhiteSmoke, VerticalAlignment = VerticalAlignment.Top };
        toolbar.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        toolbar.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var addressRow = new Grid();
        addressRow.ColumnDefinitions.Add(new ColumnDefinition());
        addressRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        addressRow.Children.Add(Address);
        var go = CreateButton("Go", NavigateAddress);
        Grid.SetColumn(go, 1);
        addressRow.Children.Add(go);
        toolbar.Children.Add(addressRow);
        var actions = new WrapPanel();
        actions.Children.Add(CreateButton("Back", () => { if (Browser.CanGoBack) Browser.GoBack(); }));
        actions.Children.Add(CreateButton("Forward", () => { if (Browser.CanGoForward) Browser.GoForward(); }));
        actions.Children.Add(CreateButton("Reload", Browser.Refresh));
        actions.Children.Add(CreateButton("Local fixture", LoadLocalFixture));
        actions.Children.Add(CreateButton("C# counter", IncrementCounter));
        actions.Children.Add(CreateButton("Water / waves", () => Navigate("https://thorium.rocks/media/webgl-water/")));
        actions.Children.Add(CreateButton("Laser / sound", () => Navigate("https://thorium.rocks/media/lasr/lasr.html")));
        Grid.SetRow(actions, 1);
        toolbar.Children.Add(actions);
#if RPF_PORTABLE_PROBE
        View.Children.Add(Browser);
        Panel.SetZIndex(toolbar, 1);
        View.Children.Add(toolbar);
#else
        // Native WPF browsers use an HWND; reserve toolbar space above its airspace.
        var browserArea = new Grid();
        browserArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        browserArea.RowDefinitions.Add(new RowDefinition());
        browserArea.Children.Add(toolbar);
        Grid.SetRow(Browser, 1);
        browserArea.Children.Add(Browser);
        View.Children.Add(browserArea);
#endif
        Grid.SetRow(Status, 1);
        View.Children.Add(Status);
        Browser.Navigating += (_, e) => Status.Text = title + " · Loading " + FormatLocation(e.Uri);
        Browser.Navigated += (_, e) => Status.Text = title + " · Document committed " + FormatLocation(e.Uri);
        Browser.LoadCompleted += (_, e) => Status.Text = title + " · Loaded " + FormatLocation(e.Uri);
        View.Loaded += (_, _) =>
        {
            if (_started) return;
            _started = true;
            Run(LoadLocalFixture);
        };
    }

    /// <summary>Gets the pane layout.</summary>
    public Grid View { get; }

    /// <summary>Gets the actual browser control.</summary>
    public WebBrowser Browser { get; }

    /// <summary>Gets the URL entry control.</summary>
    public TextBox Address { get; }

    /// <summary>Gets the navigation and script status.</summary>
    public TextBlock Status { get; }

    /// <summary>Loads a deterministic local HTML document.</summary>
    public void LoadLocalFixture()
    {
        Address.Text = "about:blank";
        Status.Text = "Loading local fixture";
        Browser.NavigateToString(Fixture);
    }

    /// <summary>Increments this document's DOM counter through the WPF script API.</summary>
    public void IncrementCounter()
    {
        var result = Browser.InvokeScript("incrementCounter");
        Status.Text = "C# InvokeScript · DOM counter = " + Convert.ToString(result, CultureInfo.InvariantCulture);
    }

    private static string FormatLocation(Uri? uri)
    {
        if (uri is null || (uri.IsAbsoluteUri && uri.Scheme is "data" or "about"))
        {
            return "local document";
        }

        var location = uri.IsAbsoluteUri ? uri.GetLeftPart(UriPartial.Path) : uri.OriginalString;
        return location.Length <= MaximumLocationLength ? location : location[..MaximumLocationLength] + "…";
    }

    private Button CreateButton(string text, Action action)
    {
        var button = new Button { Content = new TextBlock { Text = text, Foreground = Brushes.Black }, Foreground = Brushes.Black, Background = Brushes.White, Margin = new Thickness(3), Padding = new Thickness(6, 3, 6, 3) };
        button.Click += (_, _) => Run(action);
        return button;
    }

    private void NavigateAddress() => Navigate(Address.Text);

    private void Navigate(string address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri))
        {
            Status.Text = "Invalid address: enter an absolute URL.";
            return;
        }

        Address.Text = uri.AbsoluteUri;
        Status.Text = "Loading " + uri.AbsoluteUri;
        Browser.Navigate(uri);
    }

    private void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException or NotSupportedException or System.Runtime.InteropServices.COMException)
        {
            Status.Text = error.GetType().Name + ": " + error.Message;
        }
    }
}

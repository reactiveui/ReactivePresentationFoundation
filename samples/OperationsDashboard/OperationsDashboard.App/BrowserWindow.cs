namespace OperationsDashboard.App;

/// <summary>Demonstrates independent browser views and retained browser documents.</summary>
public sealed class BrowserWindow : Window
{
    private readonly List<BrowserPane> _panes = [];
#if RPF_PORTABLE
    private readonly Dictionary<BrowserPane, Window> _popupWindows = [];
    private readonly Dictionary<BrowserPane, TabItem> _popupTabs = [];
    private readonly System.Windows.Threading.DispatcherTimer _popupTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private int _popupNumber;
#endif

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
#if RPF_PORTABLE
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
#if RPF_PORTABLE
        _popupTimer.Tick += PollBrowserPopups;
        Loaded += (_, _) => _popupTimer.Start();
        Closed += (_, _) =>
        {
            _popupTimer.Stop();
            foreach (var popup in _popupWindows.Values.ToArray()) popup.Close();
            _popupWindows.Clear();
            foreach (var pane in _popupTabs.Keys) pane.Browser.Dispose();
            _popupTabs.Clear();
        };
#endif
    }

    /// <summary>Gets the left independent pane.</summary>
    public BrowserPane LeftPane { get; }

    /// <summary>Gets the right independent pane.</summary>
    public BrowserPane RightPane { get; }

    /// <summary>Gets the retained browser tabs.</summary>
    public TabControl BrowserTabs { get; }

    /// <summary>Gets the independent browser panes and adopted child views.</summary>
    public IReadOnlyList<BrowserPane> BrowserPanes => _panes;

    private BrowserPane AddPane(string name, string title)
    {
        var pane = new BrowserPane(name, title);
        _panes.Add(pane);
        return pane;
    }

#if RPF_PORTABLE
    private void PollBrowserPopups(object? sender, EventArgs args)
    {
        foreach (var pane in _panes.ToArray())
        {
            if (!pane.PopupPolicyEnabled) continue;
            if (RPF.Presentation.WebBrowserPopupExtensions.GetBrowserClosedState(pane.Browser))
            {
                if (_popupWindows.Remove(pane, out var window)) window.Close();
                if (_popupTabs.Remove(pane, out var tab))
                {
                    BrowserTabs.Items.Remove(tab);
                    pane.Browser.Dispose();
                }
                _panes.Remove(pane);
                continue;
            }

            if (RPF.Presentation.WebBrowserPopupExtensions.TryTakeBrowserPopup(pane.Browser, 900, 600, out var child))
            {
                var number = (++_popupNumber).ToString(CultureInfo.InvariantCulture);
                var popupPane = new BrowserPane("PopupBrowser" + number, "Adopted popup " + number, child);
                _panes.Add(popupPane);
                if (pane.PopupsInTab)
                {
                    var tab = new TabItem { Header = "Popup " + number, Content = popupPane.View };
                    _popupTabs.Add(popupPane, tab);
                    BrowserTabs.Items.Add(tab);
                    BrowserTabs.SelectedIndex = BrowserTabs.Items.Count - 1;
                }
                else
                {
                    var window = new Window { Title = "Browser popup " + number, Width = 960, Height = 720, Owner = this, Content = popupPane.View };
                    _popupWindows.Add(popupPane, window);
                    window.Closed += (_, _) => { _popupWindows.Remove(popupPane); _panes.Remove(popupPane); };
                    window.Show();
                }
            }
        }
    }
#endif
}

/// <summary>Composes browser navigation controls with one independently owned document.</summary>
public sealed class BrowserPane
{
    private const int MaximumLocationLength = 96;

    private const string Fixture = """
        <!doctype html><html><head><meta http-equiv="X-UA-Compatible" content="IE=edge"><meta charset="utf-8"><title>Local browser fixture</title>
        <style>body{font:18px sans-serif;background:#e6f2ff;color:#14243c;padding:100px 24px 24px}button,input{font:inherit;padding:10px}#counter{font-size:36px}</style>
        <script>
        var counter=0;
        function incrementCounter(){counter++;document.getElementById('counter').textContent=counter;return counter;}
        function readCounter(){return counter;}
        function showSampleAlert(){alert('This message comes from the local page.');document.getElementById('dialog-result').textContent='alert acknowledged';return 'alert acknowledged';}
        function showSampleConfirm(){var result=confirm('Accept this local confirmation?')?'accepted':'canceled';document.getElementById('dialog-result').textContent=result;return result;}
        function showSamplePrompt(){var answer=prompt('Enter a local response:','default');var result=answer===null?'canceled':'text:'+answer;document.getElementById('dialog-result').textContent=result;return result;}
        function openLocalPopup(){
            var child=window.open('about:blank','_blank');
            if(!child)return false;
            window.lastOpenedPopup=child;
            child.document.open();
            child.document.write('<!doctype html><html><head><title>Adopted local popup</title><style>body{font:18px sans-serif;background:#e6f2ff;color:#14243c;padding:160px 24px 24px}</style></head><body><h2>Actual adopted child document</h2><p>DOM counter: <span id="counter">0</span></p><button onclick="incrementCounter()">Increment child</button><button onclick="window.close()">Close child</button></body></html>');
            child.document.close();
            child.eval("var counter=0;function incrementCounter(){counter++;document.getElementById('counter').textContent=counter;return counter;}");
            return true;
        }
        window.addEventListener('load',function(){document.getElementById('event').textContent='Window load event received';});
        </script>
        </head><body><h2>Independent local document</h2><p id="event">Waiting for window load</p><p>DOM counter: <span id="counter">0</span></p><button onclick="incrementCounter()">Increment in page</button><button onclick="window.open('about:blank','_blank')">Open blank popup</button><a href="https://example.com" target="_blank">Open link popup</a><button onclick="window.close()">Close child view</button><p><input placeholder="Type here to test browser input"></p><p>Script dialogs: <button onclick="showSampleAlert()">Alert</button><button onclick="showSampleConfirm()">Confirm</button><button onclick="showSamplePrompt()">Prompt</button></p><p id="dialog-result">No dialog response yet</p><p>Use the C# counter button, then switch tabs and return. Each document keeps its own counter.</p></body></html>
        """;
    private static readonly string FixtureUri = new Uri("data:text/html;charset=utf-8;base64," + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(Fixture))).AbsoluteUri;
    private static readonly string MediaFixtureUri = new Uri("data:text/html;charset=utf-8;base64," + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(BrowserMediaFixture.Html))).AbsoluteUri;
    private bool _started;

    /// <summary>Initializes the pane and its local document.</summary>
    public BrowserPane(string name, string title)
        : this(name, title, null)
    {
    }

    /// <summary>Composes an adopted browser without replacing its document.</summary>
    public BrowserPane(string name, string title, WebBrowser? adoptedBrowser)
    {
        Browser = adoptedBrowser ?? new WebBrowser();
        Browser.Name = name;
        _started = adoptedBrowser is not null;
#if RPF_PORTABLE
        if (adoptedBrowser is not null)
        {
            RPF.Presentation.WebBrowserPopupExtensions.SetBrowserNewWindowPolicy(Browser, true);
            PopupPolicyEnabled = true;
        }
#endif
        Address = new TextBox { Name = name + "Address", Text = "about:blank", Foreground = Brushes.Black, Background = Brushes.White, MinWidth = 180, Margin = new Thickness(4) };
        Status = new TextBlock { Name = name + "Status", Text = "Local fixture waiting for view", Foreground = Brushes.Black, TextWrapping = TextWrapping.NoWrap, Height = 22, ClipToBounds = true, Margin = new Thickness(4) };
        View = new Grid { Margin = new Thickness(4), Background = Brushes.White };
        View.RowDefinitions.Add(new RowDefinition());
        View.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var toolbar = new Grid { Name = name + "Toolbar", Background = Brushes.WhiteSmoke, VerticalAlignment = VerticalAlignment.Top };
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
        actions.Children.Add(CreateButton("Stream fixture", LoadStreamFixture));
        actions.Children.Add(CreateButton("Graphics / audio fixture", LoadMediaFixture));
        actions.Children.Add(CreateButton("C# counter", IncrementCounter));
#if RPF_PORTABLE
        actions.Children.Add(CreateButton("Popups → window", () => EnablePopups(false)));
        actions.Children.Add(CreateButton("Popups → tab", () => EnablePopups(true)));
        actions.Children.Add(CreateButton("C# popup", OpenLocalPopup));
        actions.Children.Add(CreateButton("Close child", () => Browser.InvokeScript("eval", "window.close()")));
        var dialogAnswer = new TextBox { Name = name + "DialogAnswer", Text = "Hello from RPF", MaxLength = 1024, MinWidth = 130, Margin = new Thickness(3), Foreground = Brushes.Black, Background = Brushes.White };
        actions.Children.Add(new Label { Content = "Sample reply (shared with pages):", Target = dialogAnswer, Foreground = Brushes.Black, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3) });
        actions.Children.Add(dialogAnswer);
        actions.Children.Add(CreateButton("Accept dialogs", () => ConfigureDialogs(true, dialogAnswer.Text)));
        actions.Children.Add(CreateButton("Cancel dialogs", () => ConfigureDialogs(false, dialogAnswer.Text)));
        actions.Children.Add(CreateButton("Default dialogs", ResetDialogs));
#endif
        actions.Children.Add(CreateButton("Water / waves", () => Navigate("https://thorium.rocks/media/webgl-water/")));
        actions.Children.Add(CreateButton("Singing particles", () => Navigate("https://thorium.rocks/media/singing_particles/singing-particles.html")));
        actions.Children.Add(CreateButton("Laser / sound", () => Navigate("https://thorium.rocks/media/lasr/lasr.html")));
#if RPF_PORTABLE
        var overlay = new CheckBox { Name = name + "Overlay", Content = "Overlay toolbar", Foreground = Brushes.Black, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3) };
        actions.Children.Add(overlay);
#endif
        var actionScroll = new ScrollViewer { Name = name + "Actions", Content = actions, MaxHeight = 90, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetRow(actionScroll, 1);
        toolbar.Children.Add(actionScroll);
        var browserArea = new Grid();
        browserArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        browserArea.RowDefinitions.Add(new RowDefinition());
        Grid.SetRow(Browser, 1);
        browserArea.Children.Add(Browser);
        browserArea.Children.Add(toolbar);
#if RPF_PORTABLE
        Panel.SetZIndex(toolbar, 1);
        overlay.Checked += (_, _) => { Grid.SetRow(Browser, 0); Grid.SetRowSpan(Browser, 2); };
        overlay.Unchecked += (_, _) => { Grid.SetRowSpan(Browser, 1); Grid.SetRow(Browser, 1); };
#endif
        View.Children.Add(browserArea);
        Grid.SetRow(Status, 1);
        View.Children.Add(Status);
        Browser.Navigating += (_, e) => Status.Text = title + " · Loading " + FormatLocation(e.Uri);
        Browser.Navigated += (_, e) =>
        {
            var location = e.Uri is null ? "about:blank" : e.Uri.IsAbsoluteUri ? e.Uri.AbsoluteUri : e.Uri.OriginalString;
            Address.Text = location == FixtureUri || location == MediaFixtureUri ? "about:blank" : location;
            Status.Text = title + " · Document committed " + FormatLocation(e.Uri);
        };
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

#if RPF_PORTABLE
    /// <summary>Gets whether this view hosts new children in retained tabs.</summary>
    public bool PopupsInTab { get; private set; }

    /// <summary>Gets whether this pane accepts engine popup requests.</summary>
    public bool PopupPolicyEnabled { get; private set; }

    private void EnablePopups(bool useTab)
    {
        RPF.Presentation.WebBrowserPopupExtensions.SetBrowserNewWindowPolicy(Browser, true);
        PopupPolicyEnabled = true;
        PopupsInTab = useTab;
        Status.Text = useTab ? "Popups will open in retained tabs" : "Popups will open in independent windows";
    }

    private void ConfigureDialogs(bool accept, string answer)
    {
        RPF.Presentation.WebBrowserDialogExtensions.SetBrowserDialogHandler(Browser, request =>
            new RPF.Presentation.BrowserDialogResponse(accept, accept && request.Kind == RPF.Presentation.BrowserDialogKind.Prompt ? answer : null));
        Status.Text = accept ? "Pages in this pane can read the selected sample reply." : "This pane will cancel script confirmations and prompts.";
    }

    private void ResetDialogs()
    {
        RPF.Presentation.WebBrowserDialogExtensions.SetBrowserDialogHandler(Browser, null);
        Status.Text = "Default dialog policy: acknowledge alerts; cancel confirmations and prompts.";
    }

    private void OpenLocalPopup()
    {
        if (!PopupPolicyEnabled)
        {
            Status.Text = "Choose popup windows or tabs before opening a child.";
            return;
        }

        var opened = Browser.InvokeScript("openLocalPopup");
        Status.Text = "C# InvokeScript · child created = " + Convert.ToString(opened, CultureInfo.InvariantCulture);
    }
#endif

    /// <summary>Loads a deterministic local HTML document.</summary>
    public void LoadLocalFixture()
    {
        Address.Text = "about:blank";
        Status.Text = "Loading local fixture";
        Browser.NavigateToString(Fixture);
    }

    /// <summary>Loads the same document through the WPF stream navigation API.</summary>
    public void LoadStreamFixture()
    {
        Address.Text = "about:blank";
        Status.Text = "Loading stream fixture";
        // WPF reads this stream asynchronously after navigating to about:blank.
        var stream = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(Fixture));
        Browser.NavigateToStream(stream);
    }

    /// <summary>Loads the self-contained graphics and sound demonstration.</summary>
    public void LoadMediaFixture()
    {
        Address.Text = "about:blank";
        Status.Text = "Loading graphics and sound fixture";
        Browser.NavigateToString(BrowserMediaFixture.Html);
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

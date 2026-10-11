using OperationsDashboard.DataService;
namespace OperationsDashboard.App;

public sealed partial class MainWindow : System.Windows.Window, IObserver<TelemetryFrame>, IDisposable
{
    private readonly LiveTelemetryService? _service;
    private readonly IDisposable? _subscription;
    private readonly List<System.Windows.Window> _views = [];
    private TelemetryFrame? _latest;
    private int _queued;
    private int _closed;
    public MainWindow() : this(64) { }
    public MainWindow(int sensorCount, bool startLiveService = true, int materializedRowLimit = 6)
    {
        InitializeComponent();
        ViewModel = new(sensorCount, materializedRowLimit);
        DataContext = ViewModel;
        if (startLiveService)
        {
            _service = new(sensorCount);
            _subscription = _service.Frames.Subscribe(this);
            Loaded += WindowLoaded;
        }
        Closed += WindowClosed;
    }
    public DashboardViewModel ViewModel { get; }
    public IReadOnlyList<System.Windows.Window> LiveViews => _views;
    public long CoalescedFrames { get; private set; }
    public void OnNext(TelemetryFrame value)
    {
        if (Volatile.Read(ref _closed) != 0) return;
        if (Interlocked.Exchange(ref _latest, value) is not null) Interlocked.Increment(ref _coalescedFrames);
        if (Interlocked.Exchange(ref _queued, 1) == 0) _ = Dispatcher.BeginInvoke((Action)Drain);
    }
    private long _coalescedFrames;
    private void Drain()
    {
        Interlocked.Exchange(ref _queued, 0);
        var frame = Interlocked.Exchange(ref _latest, null);
        if (Volatile.Read(ref _closed) == 0 && frame is not null) ViewModel.ApplyFrame(frame);
        CoalescedFrames = Interlocked.Read(ref _coalescedFrames);
    }
    public void OnCompleted() { }
    public void OnError(Exception error) => _ = Dispatcher.BeginInvoke((Action)(() => Title = "Nexus Operations · " + error.Message));
    private void AuxiliaryClosed(object? sender, EventArgs e) { if (sender is System.Windows.Window window) _views.Remove(window); }
    private void WindowLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        Loaded -= WindowLoaded;
        OpenLiveViews();
    }

    private void OpenViews(object sender, System.Windows.RoutedEventArgs e) => OpenLiveViews();
    private void OpenFolderChooser(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new FolderDialogWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    private void OpenFileChooser(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new FileDialogWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the SDK-switch binding and button-template workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenSdkSwitch(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new WpfSdkSwitch.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the separately compiled reusable-control compatibility workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenReusableControlCompatibility(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new CompatibilityApp.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the migrated binding and merged-resource workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenMigrationResources(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new RPF.MigrationSample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the reactive property and PNG rendering workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenReactiveFrame(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new ReactiveFrameWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the date, custom and contextual value serialization workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenValueSerialization(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new ValueSerializationWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the parent-change and deferred lifecycle observation.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenParentChangeLifecycle(object sender, System.Windows.RoutedEventArgs e)
    {
        var scene = new FrameworkParentChangeVisualSample.SampleScene();
        var window = scene.Window;
        window.Owner = this;
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    private void OpenCatalog(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new ControlCatalogWindow { DataContext = ViewModel, Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the nested menu and shared-command laboratory.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenDesktopMenus(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new DesktopMenuWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the nested task editing and filtering workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenTaskBoard(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new TaskBoard.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the live binding, template and resource gallery.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenBindingStyleGallery(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new ControlGallery.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the text entry casing workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenTextCasing(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new System.Windows.Window { Title = "Nexus Operations · text input casing", Width = 560, Height = 400, Background = Brushes.White, Foreground = Brushes.Black, Owner = this, Content = new TextCasingCard.TextCasingView() };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the retained drawing and animated gradient workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenRetainedDrawing(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new RetainedDrawingParitySample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the document logical-tree and resource workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenLogicalTreeResources(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new LogicalTreeResourceSample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the typed 3D scene, camera and point-picking workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenViewportPicking(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new Viewport3DParitySample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    private void OpenRelativeSources(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new RelativeSourcesWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the runtime XAML parsing and serialization laboratory.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenRuntimeXaml(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new RuntimeXamlSample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the collection-view composition and editing laboratory.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenCollectionViews(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new CollectionViewWorkspaceSample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the binding-validation and transaction laboratory.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenBindingValidation(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new BindingValidationParitySample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the compiled-binding sample and its native WPF equivalent.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenCompiledBindings(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new CompiledBindingsSample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the MultiBinding composition laboratory.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenMultiBinding(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new MultiBindingParitySample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the advanced reusable-control workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenAdvancedControls(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new AdvancedUserControlLab.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the routed-command compatibility laboratory.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenRoutedCommands(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new RoutedCommandParitySample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the shared keyboard focus and navigation workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenKeyboardNavigation(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new KeyboardFocusSample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the interactive asset hierarchy.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenAssetHierarchy(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new AssetHierarchyWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the system contrast and colors workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenSystemContrast(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new HighContrastWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the style and template trigger workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenTriggerStates(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new TriggerStateParitySample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the shared selector composition laboratory.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenSelectorComposition(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new SelectorCompositionSample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the shared template selector laboratory.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenTemplateSelectors(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new HeaderedTemplateVisualSample.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the control-layout callback and resize laboratory.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenLayoutLab(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new LayoutControlsWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    private void OpenRichReport(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new RichTextWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the shared desktop control lab as an owned dashboard window.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenInteractionLab(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new DesktopControlLab.MainWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the shared media and three-dimensional lab as an owned dashboard window.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenMediaViewportLab(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new DesktopControlLab.MediaViewportLabWindow(window => _views.Remove(window)) { Owner = this };
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the virtualized items laboratory as an owned dashboard window.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenVirtualizationLab(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new VirtualizationWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the browser laboratory as an owned dashboard window.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenBrowser(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new BrowserWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens determinate and indeterminate progress feedback as an owned window.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenProgressFeedback(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new Window
        {
            Title = "Progress feedback",
            Width = 520,
            Height = 360,
            Owner = this,
            Background = Brushes.White,
            Foreground = Brushes.Black,
            Content = new ProgressFeedbackCard.ProgressFeedbackView(),
        };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens the initialization and compiled-template demonstration.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenInitializationLifecycle(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new InitializationWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    /// <summary>Opens live application activation and session-ending observations.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenApplicationLifecycle(object sender, System.Windows.RoutedEventArgs e)
    {
        var window = new ApplicationLifecycleWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }

    private void Acknowledge(object sender, System.Windows.RoutedEventArgs e) => ViewModel.Acknowledge();
    private void WindowClosed(object? sender, EventArgs e) => Dispose();
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0) return;
        _subscription?.Dispose(); _service?.Dispose();
        LiveStreamStatus.StopHeartbeatPreview();
        foreach (var view in _views.ToArray()) view.Close();
        _views.Clear();
        GC.SuppressFinalize(this);
    }
}

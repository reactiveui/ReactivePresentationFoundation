using OperationsDashboard.DataService;
namespace OperationsDashboard.App;

/// <summary>UI-thread workload seam; generation and construction happen in Initialize.</summary>
public static class DashboardBenchmarkWorker
{
    private static MainWindow? _window;
    private static App? _application;
    private static TelemetryFrame[] _frames = [];
    private static int _index;
    private static System.Windows.FrameworkElement[] _content = [];
#if RPF_DASHBOARD_BENCHMARK
    private static DashboardBenchmarkProbe? _probe;
#endif
    public static void Initialize(int sensorCount)
    {
        Cleanup();
        if (_application is null)
        {
            _application = new App();
#if RPF_DASHBOARD_BENCHMARK
            DashboardBenchmarkProbe.Initialize(_application);
#endif
            _application.InitializeComponent();
            _application.ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;
        }
        _frames = new TelemetryGenerator().CreateBatch(128, sensorCount);
        _window = new(sensorCount, startLiveService: false, materializedRowLimit: sensorCount);
        _window.ViewModel.Paused = true;
        _window.Show();
        _window.OpenLiveViews();
        if (_window.LiveViews.Count != 3 || _window.ViewModel.MaterializedRowCount != sensorCount)
            throw new InvalidOperationException("Benchmark requires four windows and a materialized row for every sensor.");
        _content = new System.Windows.FrameworkElement[4];
        var windows = new System.Windows.Window[] { _window, _window.LiveViews[0], _window.LiveViews[1], _window.LiveViews[2] };
        for (var i = 0; i < windows.Length; i++)
        {
            _content[i] = windows[i].Content as System.Windows.FrameworkElement
                ?? throw new InvalidOperationException("Every benchmark window requires FrameworkElement content.");
            _content[i].Width = 1280;
            _content[i].Height = 800;
#if RPF_DASHBOARD_BENCHMARK
            DashboardBenchmarkProbe.PrepareViewport(windows[i]);
#endif
        }
        _index = 0;
        Binding();
        Layout();
#if RPF_DASHBOARD_BENCHMARK
        _probe = new();
#endif
    }
    public static void Binding()
    {
        var window = _window ?? throw new InvalidOperationException("Initialize the worker first.");
        window.ViewModel.Paused = false;
        window.ViewModel.ApplyFrame(_frames[_index]);
        _index = (_index + 1) % _frames.Length;
        window.ViewModel.Paused = true;
#if RPF_DASHBOARD_BENCHMARK
        DashboardBenchmarkProbe.FlushBindings(window);
#endif
    }
    public static void Layout()
    {
        _ = _window ?? throw new InvalidOperationException("Initialize the worker first.");
        const int width = 1280;
        foreach (var view in _content)
        {
            view.InvalidateMeasure();
            view.Measure(new System.Windows.Size(width, 800));
            view.Arrange(new System.Windows.Rect(0, 0, width, 800));
            view.UpdateLayout();
        }
    }
    public static void Render()
    {
#if RPF_DASHBOARD_BENCHMARK
        _ = _window ?? throw new InvalidOperationException("Initialize the worker first.");
        foreach (var view in _content) _probe!.Render(view);
#else
        throw new NotSupportedException("Build with DashboardBenchmarkProbe.cs for completed software rasterization measurements.");
#endif
    }
    public static void Cleanup()
    {
        _window?.Close(); _window = null; _frames = []; _content = []; _index = 0;
#if RPF_DASHBOARD_BENCHMARK
        _probe?.Dispose(); _probe = null;
#endif
    }

    public static void ExportFrames(string directory)
    {
#if RPF_DASHBOARD_BENCHMARK
        _ = System.IO.Directory.CreateDirectory(directory);
        _ = _window ?? throw new InvalidOperationException("Initialize the worker first.");
        var index = 0;
        foreach (var view in _content)
        {
            _probe!.Render(view);
            _probe.Save(System.IO.Path.Combine(directory, $"scene-{index++}.png"));
        }
#else
        throw new NotSupportedException("Build with DashboardBenchmarkProbe.cs to export completed software frames.");
#endif
    }
}

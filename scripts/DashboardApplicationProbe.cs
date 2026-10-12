// Test-only checks compiled into the shared application without changing its source.
namespace OperationsDashboard.App;

internal static class DashboardApplicationProbe
{
    private static System.Windows.Threading.DispatcherTimer? _timer;
    private static DashboardProbeReadiness? _readiness;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Initialize()
    {
        if (Environment.GetEnvironmentVariable("RPF_SMOKE_REPORT") is null) return;
        _timer = new(System.Windows.Threading.DispatcherPriority.Normal) { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += Observe;
        _timer.Start();
    }

    private static void Observe(object? sender, EventArgs args)
    {
        if (System.Windows.Application.Current.MainWindow is not MainWindow window || !window.IsLoaded) return;
        _timer?.Stop();
        window.Closed += StopObserving;
        // Loaded and elapsed time do not guarantee the worker's telemetry has reached the UI queue.
        // Queue checks after ApplyFrame returns so smoke edits cannot reenter its notifications.
        _readiness = new(window.ViewModel, () => _ = window.Dispatcher.BeginInvoke((Action)(() => Run(window))));
    }

    private static void StopObserving(object? sender, EventArgs args)
    {
        _readiness?.Dispose();
        _readiness = null;
    }

    private static void Run(MainWindow window)
    {
        var path = Environment.GetEnvironmentVariable("RPF_SMOKE_REPORT") ?? throw new InvalidOperationException("Missing report path.");
        try
        {
            var model = window.ViewModel;
            var values = new List<string>
            {
                $"live-updates={model.LastSequence > 0}",
                $"windows={window.LiveViews.Count + 1}",
                $"shared-data={window.LiveViews.All(view => ReferenceEquals(view.DataContext, model))}",
            };
            model.Paused = true;
            var sequence = model.LastSequence;
            model.ApplyFrame(new OperationsDashboard.DataService.TelemetryGenerator().CreateFrame(sequence + 1, model.Sensors.Count));
            values.Add($"pause={model.LastSequence == sequence}");
            model.OperatorName = "RPF Test Operator";
            values.Add($"operator={model.OperatorSummary.Contains("RPF Test Operator", StringComparison.Ordinal)}");
            model.Search = "London";
            values.Add($"filter={model.MatchingSensorCount == 22}");
            model.Search = "";
            model.AlarmThreshold = 0;
            model.AlarmsOnly = true;
            model.Paused = false;
            model.ApplyFrame(new OperationsDashboard.DataService.TelemetryGenerator().CreateFrame(sequence + 2, model.Sensors.Count));
            model.Paused = true;
            values.Add($"alarms={model.MatchingSensorCount == model.Sensors.Count}");
            model.Acknowledge();
            values.Add($"acknowledge={model.History[0].Contains("RPF Test Operator", StringComparison.Ordinal)}");
            var catalogWindow = new ControlCatalogWindow { Owner = window, DataContext = model };
            catalogWindow.Show();
            catalogWindow.UpdateLayout();
            var scroller = catalogWindow.FindName("CatalogScroll") as System.Windows.Controls.ScrollViewer ?? throw new InvalidOperationException("Catalog viewport is missing.");
            values.Add($"catalog-scroll={scroller.ScrollableHeight > 0 && scroller.ExtentHeight > scroller.ViewportHeight}");
            var catalog = catalogWindow.FindName("Catalog") as OperationsDashboard.Controls.ControlCatalog ?? throw new InvalidOperationException("Catalog was not realized.");
            var editor = catalog.FindName("CatalogTextBox") as System.Windows.Controls.TextBox ?? throw new InvalidOperationException("Catalog editor is missing.");
            editor.Text = "Catalog Operator";
            values.Add($"catalog-editor={model.OperatorName == "Catalog Operator"}");
            var slider = catalog.FindName("CatalogSlider") as System.Windows.Controls.Slider ?? throw new InvalidOperationException("Catalog slider is missing.");
            slider.Value = 70;
            values.Add($"catalog-slider={model.AlarmThreshold == 70}");
            var pause = catalog.FindName("CatalogCheckBox") as System.Windows.Controls.CheckBox ?? throw new InvalidOperationException("Catalog pause checkbox is missing.");
            pause.IsChecked = false;
            values.Add($"catalog-pause={!model.Paused}");
            values.Add($"catalog-control={catalog.FindName("CatalogControl") is System.Windows.Controls.Control}");
            var allAssets = catalog.FindName("CatalogAllAssets") as System.Windows.Controls.RadioButton ?? throw new InvalidOperationException("All-assets option is missing.");
            var alarmAssets = catalog.FindName("CatalogAlarmAssets") as System.Windows.Controls.RadioButton ?? throw new InvalidOperationException("Alarm-assets option is missing.");
            allAssets.IsChecked = true;
            alarmAssets.IsChecked = true;
            values.Add($"catalog-radio={allAssets.IsChecked == false && model.AlarmsOnly}");
            var expander = catalog.FindName("CatalogExpander") as System.Windows.Controls.Expander ?? throw new InvalidOperationException("Policy expander is missing.");
            var group = catalog.FindName("CatalogGroupBox") as System.Windows.Controls.GroupBox ?? throw new InvalidOperationException("Policy group is missing.");
            expander.IsExpanded = false;
            values.Add($"catalog-collapse={!expander.IsExpanded && group.Visibility == System.Windows.Visibility.Visible && ReferenceEquals(group.DataContext, model)}");
            expander.IsExpanded = true;
            values.Add($"catalog-header={group.HasHeader && expander.HasHeader}");
            var headered = catalog.FindName("CatalogHeaderedControl") as System.Windows.Controls.HeaderedContentControl ?? throw new InvalidOperationException("Headered presentation is missing.");
            values.Add($"catalog-headered-template={headered.HasHeader && headered.Template is not null && Equals(headered.Content, model.StreamStatus)}");
            catalogWindow.Close();
            DashboardRichTextProbe.Run(window, values);
            foreach (var view in window.LiveViews.Prepend(window)) view.UpdateLayout();
            values.Add($"layout={window.LiveViews.All(view => view.ActualWidth > 0 && view.ActualHeight > 0)}");
            System.IO.File.WriteAllLines(path, values);
            window.Close();
        }
        catch (Exception error)
        {
            System.IO.File.WriteAllText(path, error.ToString());
            System.Windows.Application.Current.Shutdown(1);
        }
    }
}

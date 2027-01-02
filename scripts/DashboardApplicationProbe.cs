// Test-only checks compiled into the shared application without changing its source.
namespace OperationsDashboard.App;

internal static class DashboardApplicationProbe
{
    private static System.Windows.Threading.DispatcherTimer? _timer;
    private static DashboardProbeReadiness? _readiness;
    private static System.Windows.Controls.Primitives.ButtonBase? _activationButton;
    private static System.Windows.RoutedEventHandler? _activationHandler;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Initialize()
    {
        if (Environment.GetEnvironmentVariable("RPF_SMOKE_REPORT") is null) return;
        Mark("probe initialized");
#if !RPF_PORTABLE
        // Session 0 has a desktop but no display device, and WPF then skips rendering, so RenderTargetBitmap stays empty.
        AppContext.SetSwitch("Switch.System.Windows.Media.ShouldRenderEvenWhenNoDisplayDevicesAreAvailable", true);
#endif
        _timer = new(System.Windows.Threading.DispatcherPriority.Normal) { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += Observe;
        _timer.Start();
    }

    private static void Observe(object? sender, EventArgs args)
    {
        if (System.Windows.Application.Current.MainWindow is not MainWindow window || !window.IsLoaded) return;
        Mark("main window loaded");
        _timer?.Stop();
        window.Closed += StopObserving;
        // Loaded and elapsed time do not guarantee the worker's telemetry has reached the UI queue.
        // Queue checks after ApplyFrame returns so smoke edits cannot reenter its notifications.
        _readiness = new(window.ViewModel, () => Ready(window));
    }

    private static void StopObserving(object? sender, EventArgs args)
    {
        _readiness?.Dispose();
        _readiness = null;
        RemoveActivationHandler();
    }

    private static void Ready(MainWindow window)
    {
        Mark("telemetry ready");
        if (Environment.GetEnvironmentVariable("RPF_SMOKE_REQUIRE_POINTER") != "1")
        {
            _ = window.Dispatcher.BeginInvoke((Action)(() => { _ = RunAsync(window); }));
            return;
        }

        _activationButton = Descendants(window)
            .OfType<System.Windows.Controls.Primitives.ButtonBase>()
            .Single(button => Equals(button.Content, "Pause live updates"));
        _activationHandler = (_, _) =>
        {
            RemoveActivationHandler();
            _ = window.Dispatcher.BeginInvoke((Action)(() => { _ = RunAsync(window); }));
        };
        _activationButton.Click += _activationHandler;
    }

    private static void RemoveActivationHandler()
    {
        if (_activationButton is not null && _activationHandler is not null)
        {
            _activationButton.Click -= _activationHandler;
        }

        _activationButton = null;
        _activationHandler = null;
    }

    internal static void Mark(string stage) => Console.Error.WriteLine($"[{DateTime.UtcNow:O}] dashboard probe: {stage}");

    private static IEnumerable<System.Windows.DependencyObject> Descendants(System.Windows.DependencyObject element)
    {
        yield return element;
        IEnumerable<System.Windows.DependencyObject> children = element switch
        {
            System.Windows.Controls.Panel panel => panel.Children.Cast<System.Windows.DependencyObject>(),
            System.Windows.Controls.Border { Child: { } child } => [child],
            System.Windows.Controls.ContentControl { Content: System.Windows.DependencyObject child } => [child],
            _ => [],
        };
        foreach (var child in children)
        {
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }

    private static IEnumerable<System.Windows.DependencyObject> VisualDescendants(System.Windows.DependencyObject element)
    {
        yield return element;
        var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(element);
        for (var index = 0; index < count; index++)
        {
            foreach (var child in VisualDescendants(System.Windows.Media.VisualTreeHelper.GetChild(element, index))) yield return child;
        }
    }

    private static bool HasReadableText(System.Windows.Window window, params string[] captions)
    {
        window.UpdateLayout();
        var text = VisualDescendants(window).OfType<System.Windows.Controls.TextBlock>().ToArray();
        return captions.All(caption => text.Any(item => item.Text == caption &&
            item.Foreground is System.Windows.Media.SolidColorBrush brush &&
            brush.Color.R < 110 && brush.Color.G < 110 && brush.Color.B < 110));
    }

    private static bool HasReadableCollectionItem(System.Windows.Window window)
    {
        var list = VisualDescendants(window).OfType<System.Windows.Controls.ListBox>()
            .First(item => item.Items.Count > 0);
        return VisualDescendants(list).OfType<System.Windows.Controls.TextBlock>().Any(item =>
            item.Text == "Ship" && item.Foreground is System.Windows.Media.SolidColorBrush brush &&
            brush.Color.R < 110 && brush.Color.G < 110 && brush.Color.B < 110);
    }

    private static bool HasLightText(System.Windows.Window window, string caption)
    {
        window.UpdateLayout();
        return VisualDescendants(window).OfType<System.Windows.Controls.TextBlock>().Any(item => item.Text == caption &&
            item.Foreground is System.Windows.Media.SolidColorBrush brush &&
            brush.Color.R > 160 && brush.Color.G > 160 && brush.Color.B > 160);
    }

    private static async Task RunAsync(MainWindow window)
    {
        var path = Environment.GetEnvironmentVariable("RPF_SMOKE_REPORT") ?? throw new InvalidOperationException("Missing report path.");
        try
        {
            if (await RunExtendedPhaseAsync(window, path)) return;
            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "reusable-control-compatibility")
            {
                var compatibilityValues = new List<string>();
                await RunReusableControlCompatibilityAsync(window, compatibilityValues);
                window.Close();
                System.IO.File.WriteAllLines(path, compatibilityValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "advanced-controls")
            {
                var advancedValues = new List<string>();
                await RunAdvancedControlsAsync(window, advancedValues);
                window.Close();
                System.IO.File.WriteAllLines(path, advancedValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "binding-validation")
            {
                var validationValues = new List<string>();
                RunBindingValidation(window, validationValues);
                window.Close();
                System.IO.File.WriteAllLines(path, validationValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "multi-binding")
            {
                var bindingValues = new List<string>();
                await RunMultiBindingAsync(window, bindingValues);
                window.Close();
                System.IO.File.WriteAllLines(path, bindingValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "routed-commands")
            {
                var commandValues = new List<string>();
                RunRoutedCommands(window, commandValues);
                window.Close();
                System.IO.File.WriteAllLines(path, commandValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "trigger-states")
            {
                var triggerValues = new List<string>();
                RunTriggerStates(window, triggerValues);
                window.Close();
                System.IO.File.WriteAllLines(path, triggerValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "selector-composition")
            {
                var selectorValues = new List<string>();
                await RunSelectorCompositionAsync(window, selectorValues);
                window.Close();
                System.IO.File.WriteAllLines(path, selectorValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "template-selectors")
            {
                var templateValues = new List<string>();
                RunTemplateSelectors(window, templateValues);
                window.Close();
                System.IO.File.WriteAllLines(path, templateValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "sdk-switch")
            {
                var switchValues = new List<string>();
                RunSdkSwitch(window, switchValues);
                window.Close();
                System.IO.File.WriteAllLines(path, switchValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "compiled-bindings")
            {
                var compiledValues = new List<string>();
                RunCompiledBindings(window, compiledValues);
                window.Close();
                System.IO.File.WriteAllLines(path, compiledValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "maintenance-planner")
            {
                var plannerValues = new List<string>();
                RunMaintenancePlanner(window, plannerValues);
                window.Close();
                System.IO.File.WriteAllLines(path, plannerValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "relative-bindings")
            {
                var relativeValues = new List<string>();
                await RunRelativeBindingsAsync(window, relativeValues);
                window.Close();
                System.IO.File.WriteAllLines(path, relativeValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "inspection-gallery")
            {
                var galleryValues = new List<string>();
                await RunInspectionGalleryAsync(window, galleryValues);
                window.Close();
                System.IO.File.WriteAllLines(path, galleryValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "collection-view")
            {
                var collectionValues = new List<string>();
                await RunCollectionViewsAsync(window, collectionValues);
                window.Close();
                System.IO.File.WriteAllLines(path, collectionValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "style-resources")
            {
                var resourceValues = new List<string>();
                RunStyleResources(window, resourceValues);
                window.Close();
                System.IO.File.WriteAllLines(path, resourceValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "keyboard-navigation")
            {
                var keyboardValues = new List<string>();
                await RunKeyboardNavigationAsync(window, keyboardValues);
                window.Close();
                System.IO.File.WriteAllLines(path, keyboardValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "asset-hierarchy")
            {
                var hierarchyValues = new List<string>();
                RunAssetHierarchy(window, hierarchyValues);
                window.Close();
                System.IO.File.WriteAllLines(path, hierarchyValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "layout-controls")
            {
                var layoutValues = new List<string>();
                RunLayoutControls(window, layoutValues);
                window.Close();
                System.IO.File.WriteAllLines(path, layoutValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "fleet-scroll")
            {
                var fleetValues = new List<string>();
                await RunFleetScrollAsync(window, fleetValues);
                window.Close();
                System.IO.File.WriteAllLines(path, fleetValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "system-contrast")
            {
                var contrastValues = new List<string>();
                RunSystemContrast(window, contrastValues);
                window.Close();
                System.IO.File.WriteAllLines(path, contrastValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "viewport-picking")
            {
                var viewportValues = new List<string>();
                await RunViewportPickingAsync(window, viewportValues);
                window.Close();
                System.IO.File.WriteAllLines(path, viewportValues);
                return;
            }

            if (Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") is "dashboard-scroll" or "dashboard-close-resize")
            {
                var scrollValues = new List<string>();
                await RunDashboardScrollAsync(window, scrollValues, Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE") == "dashboard-close-resize");
                window.Close();
                System.IO.File.WriteAllLines(path, scrollValues);
                return;
            }

            var model = window.ViewModel;
            Mark("aggregate: live views");
            var values = new List<string>
            {
                $"live-updates={model.LastSequence > 0}",
                $"windows={window.LiveViews.Count + 1}",
                $"shared-data={window.LiveViews.All(view => ReferenceEquals(view.DataContext, model))}",
            };
            values.Add($"dashboard-dark-contrast={VisualDescendants(window).OfType<System.Windows.Controls.TextBlock>().Any(item => item.Text == "RESOURCE HISTORY / 1 SECOND SAMPLES" && item.Foreground is System.Windows.Media.SolidColorBrush brush && brush.Color.R > 160 && brush.Color.G > 160 && brush.Color.B > 160)}");
            var initialLiveViews = window.LiveViews.ToArray();
            window.OpenLiveViews();
            values.Add($"live-views-idempotent={window.LiveViews.SequenceEqual(initialLiveViews)}");
            var removedLiveView = initialLiveViews[0];
            removedLiveView.Close();
            window.OpenLiveViews();
            values.Add($"live-view-reopened={window.LiveViews.Count == initialLiveViews.Length && !window.LiveViews.Contains(removedLiveView) && initialLiveViews.Skip(1).All(window.LiveViews.Contains)}");
            foreach (var liveView in window.LiveViews.ToArray())
            {
                var status = Descendants(liveView).OfType<OperationsDashboard.Controls.StreamStatus>().Single();
                var previewButton = (System.Windows.Controls.Primitives.ButtonBase)status.FindName("HeartbeatButton");
                previewButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, previewButton));
                liveView.Close();
                values.Add($"heartbeat-{liveView.GetType().Name}-cleanup={Equals(previewButton.Content, "Preview heartbeat")}");
            }
            window.OpenLiveViews();
            foreach (var liveView in window.LiveViews.ToArray()) liveView.Close();
            var layoutLauncher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Layout lab"));
            Mark("aggregate: layout and runtime XAML");
            layoutLauncher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, layoutLauncher));
            var auxiliaryView = window.LiveViews.Single();
            window.OpenLiveViews();
            values.Add($"live-views-with-auxiliary={window.LiveViews.Count == initialLiveViews.Length + 1 && window.LiveViews.Contains(auxiliaryView)}");
            auxiliaryView.Close();
            RunRuntimeXaml(window, values);
            Mark("aggregate: collection views");
            await RunCollectionViewsAsync(window, values);
            Mark("aggregate: telemetry and catalog");
            var streamStatus = Descendants(window).OfType<OperationsDashboard.Controls.StreamStatus>().Single();
            var heartbeatButton = (System.Windows.Controls.Primitives.ButtonBase)streamStatus.FindName("HeartbeatButton");
            var heartbeatMarker = (System.Windows.UIElement)streamStatus.FindName("HeartbeatIndicator");
            var heartbeat = (System.Windows.Media.Animation.Storyboard)streamStatus.Resources["HeartbeatPreviewStoryboard"];
            heartbeatButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, heartbeatButton));
            heartbeat.SeekAlignedToLastTick(streamStatus, TimeSpan.FromMilliseconds(400), System.Windows.Media.Animation.TimeSeekOrigin.BeginTime);
            values.Add($"heartbeat-storyboard={Math.Abs(heartbeatMarker.Opacity - 0.65) < 0.000001 && Equals(heartbeatButton.Content, "Stop heartbeat")}");
            heartbeatButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, heartbeatButton));
            values.Add($"heartbeat-stop={Equals(heartbeatButton.Content, "Preview heartbeat")}");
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
            var list = catalog.FindName("CatalogListBox") as System.Windows.Controls.ListBox ?? throw new InvalidOperationException("Sensor ListBox is missing.");
            pause.IsChecked = true;
            allAssets.IsChecked = true;
            model.Search = "London";
            list.UpdateLayout();
            list.SelectedIndex = 1;
            values.Add($"catalog-listbox-selection={list.Items.Count == model.MaterializedRowCount && list.SelectedIndex == 1 && ReferenceEquals(list.SelectedItem, model.VisibleSensors[1])}");
            var multiList = catalog.FindName("CatalogMultiList") as System.Windows.Controls.ListBox ?? throw new InvalidOperationException("Multiple-selection ListBox is missing.");
            multiList.SelectedItems.Add(multiList.Items[0]);
            multiList.SelectedItems.Add(multiList.Items[2]);
            values.Add($"catalog-multilist-selection={multiList.SelectionMode == System.Windows.Controls.SelectionMode.Multiple && multiList.SelectedItems.Count == 2}");
            var firstLondon = model.VisibleSensors[0].Name;
            model.Search = "Dublin";
            list.UpdateLayout();
            multiList.UpdateLayout();
            values.Add($"catalog-listbox-live-items={model.Paused && list.Items.Count == model.MaterializedRowCount && model.MaterializedRowCount == 6 && model.VisibleSensors[0].Name.Contains("Dublin", StringComparison.Ordinal) && model.VisibleSensors[0].Name != firstLondon && multiList.Items.Count == list.Items.Count}");
            var tabs = catalog.FindName("CatalogTabs") as System.Windows.Controls.TabControl ?? throw new InvalidOperationException("Catalog tabs are missing.");
            var streamTab = catalog.FindName("CatalogTabStream") as System.Windows.Controls.TabItem ?? throw new InvalidOperationException("Stream tab is missing.");
            var operatorTab = catalog.FindName("CatalogTabOperator") as System.Windows.Controls.TabItem ?? throw new InvalidOperationException("Operator tab is missing.");
            tabs.SelectedIndex = 1;
            var selectedContent = tabs.SelectedContent as System.Windows.Controls.TextBlock;
            values.Add($"catalog-tabs-selection={tabs.SelectedItem == operatorTab && operatorTab.IsSelected && !streamTab.IsSelected && selectedContent is not null && selectedContent.Text == model.OperatorSummary && Equals(operatorTab.Header, "Operator")}");
            var separator = catalog.FindName("CatalogSeparator") as System.Windows.Controls.Separator ?? throw new InvalidOperationException("Catalog separator is missing.");
            values.Add($"catalog-separator={separator.Visibility == System.Windows.Visibility.Visible}");
            catalogWindow.Close();
            Mark("aggregate: rich text");
            DashboardRichTextProbe.Run(window, values);
            foreach (var view in window.LiveViews.Prepend(window)) view.UpdateLayout();
            values.Add($"layout={window.LiveViews.All(view => view.ActualWidth > 0 && view.ActualHeight > 0)}");
            heartbeatButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, heartbeatButton));
            window.Close();
            values.Add($"heartbeat-owner-cleanup={Equals(heartbeatButton.Content, "Preview heartbeat")}");
            window.OpenLiveViews();
            values.Add($"live-views-after-dispose={window.LiveViews.Count == 0}");
            Mark("aggregate: writing receipt");
            System.IO.File.WriteAllLines(path, values);
        }
        catch (Exception error)
        {
            System.IO.File.WriteAllText(path, error.ToString());
            System.Windows.Application.Current.Shutdown(1);
        }
    }

    private static void RunBindingValidation(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Binding validation"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var validationWindow = window.LiveViews.OfType<BindingValidationParitySample.MainWindow>().Single();
        values.Add($"binding-validation-open={ReferenceEquals(validationWindow.Owner, window)}");
        values.Add($"binding-validation-contrast={HasReadableText(validationWindow, "Run full scenario")}");
        var run = Descendants(validationWindow).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run full scenario"));
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var status = (System.Windows.Controls.TextBlock)validationWindow.FindName("ResultStatus");
        values.Add($"binding-validation-scenario={status.Text.StartsWith("PASS | xaml-object=True", StringComparison.Ordinal)}");
        values.Add($"binding-validation-receipt={status.Text}");
        validationWindow.Close();
        values.Add($"binding-validation-close={!window.LiveViews.Contains(validationWindow)}");
    }

    private static async Task RunCollectionViewsAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Collection views"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var collectionWindow = window.LiveViews.OfType<CollectionViewWorkspaceSample.MainWindow>().Single();
        values.Add($"collection-view-open={ReferenceEquals(collectionWindow.Owner, window)}");
        values.Add($"collection-view-contrast={HasReadableText(collectionWindow, "Run full collection-view scenario")}");
        var dataFilter = Descendants(collectionWindow).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Toggle active data rows"));
        var dataStatus = (TextBlock)collectionWindow.FindName("DataFilterStatus");
        var allRows = dataStatus.Text == "Data rows: 3";
        dataFilter.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, dataFilter));
        var activeRows = dataStatus.Text == "Data rows: 2";
        dataFilter.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, dataFilter));
        values.Add($"collection-view-custom-filter={allRows && activeRows && dataStatus.Text == "Data rows: 3"}");
        values.Add($"collection-item-contrast={HasReadableCollectionItem(collectionWindow)}");
        await collectionWindow.RunFullScenarioAsync();
        var status = (System.Windows.Controls.TextBlock)collectionWindow.FindName("FullScenarioStatus");
        values.Add($"collection-view-scenario={status.Text.StartsWith("RPF_COLLECTION_VIEW_RECEIPT PASS", StringComparison.Ordinal)}");
        values.Add($"collection-view-receipt={status.Text}");
        var currency = (CollectionViewWorkspaceSample.CurrencyNavigationWorkspace)collectionWindow.FindName("CurrencyNavigationExample");
        var state = (System.Windows.Controls.TextBlock)currency.FindName("CurrencyState");
        var currencyStatus = (System.Windows.Controls.TextBlock)currency.FindName("ScenarioStatus");
        var next = Descendants(currency).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Next"));
        var reject = Descendants(currency).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Reject next move"));
        var previous = Descendants(currency).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Previous"));
        next.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, next));
        var moved = state.Text.Contains("Current=Implement; Position=1", StringComparison.Ordinal);
        reject.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, reject));
        var guarded = currencyStatus.Text == "Guard canceled navigation: True" && state.Text.Contains("Current=Implement; Position=1", StringComparison.Ordinal);
        previous.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, previous));
        var returned = state.Text.Contains("Current=Design; Position=0", StringComparison.Ordinal);
        values.Add($"collection-view-currency-actions={moved && guarded && returned}");
        collectionWindow.Close();
        values.Add($"collection-view-close={!window.LiveViews.Contains(collectionWindow)}");
    }

    private static async Task RunDashboardScrollAsync(MainWindow window, List<string> values, bool closeViews)
    {
        if (closeViews)
        {
            foreach (var view in window.LiveViews.ToArray()) view.Close();
        }

        window.Width = 800;
        window.Height = 600;
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        while ((window.ActualWidth > 820 || window.ActualHeight > 620) && deadline.Elapsed < TimeSpan.FromSeconds(5))
        {
            await Task.Delay(50);
        }
        window.UpdateLayout();
        var scroll = window.FindName("DashboardScroll") as System.Windows.Controls.ScrollViewer
            ?? throw new InvalidOperationException("Dashboard scroll viewer is missing.");
        var acknowledge = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Acknowledge"));
        scroll.ScrollToRightEnd();
        scroll.ScrollToBottom();
        window.UpdateLayout();
        var position = acknowledge.TranslatePoint(new System.Windows.Point(), scroll);
        var phase = closeViews ? "dashboard-close-resize" : "dashboard-scroll";
        values.Add($"{phase}-resized={window.ActualWidth <= 820 && window.ActualHeight <= 620}");
        values.Add($"{phase}-viewport={scroll.ViewportWidth > 0 && scroll.ViewportHeight > 0}");
        values.Add($"{phase}-horizontal={scroll.ScrollableWidth > 0 && Math.Abs(scroll.HorizontalOffset - scroll.ScrollableWidth) < 1}");
        values.Add($"{phase}-vertical={scroll.ScrollableHeight > 0 && Math.Abs(scroll.VerticalOffset - scroll.ScrollableHeight) < 1}");
        values.Add($"{phase}-reachable={position.X >= 0 && position.Y >= 0 && position.X + acknowledge.ActualWidth <= scroll.ViewportWidth && position.Y + acknowledge.ActualHeight <= scroll.ViewportHeight}");
        values.Add($"{phase}-detail=viewport:{scroll.ViewportWidth},{scroll.ViewportHeight} offset:{scroll.HorizontalOffset},{scroll.VerticalOffset} button:{position.X},{position.Y}");
    }

    private static async Task RunFleetScrollAsync(MainWindow window, List<string> values)
    {
        var fleet = window.LiveViews.OfType<FleetWindow>().Single();
        fleet.Height = 400;
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        while (fleet.ActualHeight > 600 && deadline.Elapsed < TimeSpan.FromSeconds(5))
        {
            await Task.Delay(50);
        }

        fleet.UpdateLayout();
        var scroll = (System.Windows.Controls.ScrollViewer)fleet.FindName("FleetScroll");
        values.Add($"fleet-scroll-open={ReferenceEquals(fleet.Owner, window)}");
        values.Add($"fleet-scroll-minimum={fleet.MinHeight >= 600 && fleet.ActualHeight > 500 && fleet.ActualHeight <= fleet.MinHeight}");
        scroll.ScrollToEnd();
        fleet.UpdateLayout();
        Mark($"fleet scroll: extent={scroll.ExtentHeight}, viewport={scroll.ViewportHeight}, offset={scroll.VerticalOffset}");
        values.Add($"fleet-scroll-viewport={scroll.ViewportHeight > 0 && scroll.ExtentHeight > scroll.ViewportHeight}");
        values.Add($"fleet-scroll-scenario={scroll.VerticalOffset > 0 && Math.Abs(scroll.ScrollableHeight - scroll.VerticalOffset) < 1}");
        fleet.Close();
        values.Add($"fleet-scroll-close={!window.LiveViews.Contains(fleet)}");
    }

    private static void RunSystemContrast(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "System contrast"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var contrast = window.LiveViews.OfType<HighContrastWindow>().Single();
        contrast.UpdateLayout();
        const string caption = "SystemColors.WindowTextBrush on SystemColors.WindowBrush";
        var preview = Descendants(contrast).OfType<System.Windows.Controls.Border>().Single(border => border.Child is System.Windows.Controls.TextBlock { Text: caption });
        var label = (System.Windows.Controls.TextBlock)preview.Child;
        var colors = preview.Background is System.Windows.Media.SolidColorBrush background && label.Foreground is System.Windows.Media.SolidColorBrush foreground &&
            background.Color == System.Windows.SystemColors.WindowColor && foreground.Color == System.Windows.SystemColors.WindowTextColor;
        bool Matches(string text, System.Windows.Media.Color expectedBackground, System.Windows.Media.Color expectedForeground)
        {
            var border = Descendants(contrast).OfType<System.Windows.Controls.Border>().Single(item => item.Child is System.Windows.Controls.TextBlock child && child.Text == text);
            return border.Background is System.Windows.Media.SolidColorBrush fill && ((System.Windows.Controls.TextBlock)border.Child).Foreground is System.Windows.Media.SolidColorBrush ink &&
                fill.Color == expectedBackground && ink.Color == expectedForeground;
        }

        var selection = Matches("SystemColors.HighlightTextBrush on SystemColors.HighlightBrush", System.Windows.SystemColors.HighlightColor, System.Windows.SystemColors.HighlightTextColor);
        var control = Matches("SystemColors.ControlTextBrush on SystemColors.ControlBrush", System.Windows.SystemColors.ControlColor, System.Windows.SystemColors.ControlTextColor);
        bool MatchesBorder(string text, System.Windows.Media.Color expected)
        {
            var border = Descendants(contrast).OfType<System.Windows.Controls.Border>().Single(item => item.Child is System.Windows.Controls.TextBlock child && child.Text == text);
            return border.BorderBrush is System.Windows.Media.SolidColorBrush brush && brush.Color == expected;
        }

        var borders = MatchesBorder("Active window border", System.Windows.SystemColors.ActiveBorderColor) &&
            MatchesBorder("Inactive window border", System.Windows.SystemColors.InactiveBorderColor);
        var refresh = Descendants(contrast).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Refresh contrast status"));
        refresh.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, refresh));
        var state = Descendants(contrast).OfType<System.Windows.Controls.TextBlock>().Any(item => item.Text == $"SystemParameters.HighContrast: {System.Windows.SystemParameters.HighContrast}");
        values.Add($"system-contrast-open={ReferenceEquals(contrast.Owner, window)}");
        values.Add($"system-contrast-contrast={colors}");
        values.Add($"system-contrast-palette={selection && control}");
        values.Add($"system-contrast-borders={borders}");
        values.Add($"system-contrast-scenario={state && colors && selection && control && borders}");
        contrast.Close();
        values.Add($"system-contrast-close={!window.LiveViews.Contains(contrast)}");
    }

    private static async Task<bool> RunExtendedPhaseAsync(MainWindow window, string path)
    {
        var phase = Environment.GetEnvironmentVariable("RPF_DASHBOARD_PROBE_PHASE");
        if (phase is not ("rich-transfer" or "rich-list" or "spell-check" or "data-grid" or "style-setter-card" or "content-alignment" or "linux-dbus" or "accessibility" or "accessibility-cancel" or "accessibility-watch" or "math-3d" or "parent-change-lifecycle" or "value-serialization" or "reactive-frame" or "migration-resources" or "catalog-policy" or "progress-feedback" or "initialization-lifecycle" or "application-lifecycle" or "runtime-xaml" or "interaction-background" or "browser-invalid" or "browser-laboratory" or "browser-tabs" or "browser-history" or "browser-popups" or "browser-dialogs" or "browser-live-water" or "browser-live-particles" or "desktop-menus" or "task-board" or "binding-style-gallery" or "text-casing" or "retained-drawing" or "logical-tree-resources" or "viewport-3d-scene" or "virtualization")) return false;
        var values = new List<string>();
        if (phase == "rich-list") DashboardRichTextProbe.RunListExample(window, values);
        else if (phase == "rich-transfer") DashboardRichTextProbe.RunTransferExample(window, values);
        else if (phase == "spell-check") DashboardRichTextProbe.RunSpellingExample(window, values);
        else if (phase == "data-grid") await RunDataGridAsync(window, values);
        else if (phase == "parent-change-lifecycle") await RunParentChangeLifecycleAsync(window, values);
        else if (phase == "value-serialization") RunValueSerialization(window, values);
        else if (phase == "reactive-frame") RunReactiveFrame(window, values);
        else if (phase == "migration-resources") RunMigrationResources(window, values);
        else if (phase == "catalog-policy") RunCatalogPolicy(window, values);
        else if (phase == "virtualization") await VirtualizationApplicationProbe.RunAsync(window, values);
        else if (phase == "initialization-lifecycle") await RunInitializationLifecycleAsync(window, values);
        else if (phase == "application-lifecycle") RunApplicationLifecycle(window, values);
        else if (phase == "math-3d") RunMath3D(window, values);
        else if (phase == "linux-dbus") await RunLinuxDbusAsync(window, values);
        else if (phase == "accessibility") await RunAccessibilityAsync(window, values);
        else if (phase == "accessibility-cancel") await RunAccessibilityCancelAsync(window, values);
        else if (phase == "accessibility-watch") await RunAccessibilityWatchAsync(window, values);
        else if (phase == "content-alignment") await RunContentAlignmentAsync(window, values);
        else if (phase == "style-setter-card") await RunStyleSetterCardAsync(window, values);
        else if (phase == "runtime-xaml") RunRuntimeXaml(window, values);
        else if (phase == "progress-feedback") RunProgressFeedback(window, values);
        else if (phase == "browser-invalid") RunBrowserInvalidAddress(window, values);
        else if (phase == "browser-laboratory") await RunBrowserLaboratoryAsync(window, values);
        else if (phase == "browser-tabs") await RunBrowserTabsAsync(window, values);
        else if (phase == "browser-history") await RunBrowserHistoryAsync(window, values);
        else if (phase is "browser-live-water" or "browser-live-particles") await RunBrowserLiveAsync(window, values, phase);
#if RPF_PORTABLE
        else if (phase == "browser-popups") await RunBrowserPopupsAsync(window, values);
        else if (phase == "browser-dialogs") await RunBrowserDialogsAsync(window, values);
#endif
        else if (phase == "desktop-menus") await RunDesktopMenusAsync(window, values);
        else if (phase == "task-board") RunTaskBoard(window, values, path);
        else if (phase == "binding-style-gallery") RunBindingStyleGallery(window, values, path);
        else if (phase == "text-casing") RunTextCasing(window, values);
        else if (phase == "retained-drawing") await RunRetainedDrawingAsync(window, values);
        else if (phase == "logical-tree-resources") RunLogicalTreeResources(window, values);
        else if (phase == "viewport-3d-scene") await RunViewport3DSceneAsync(window, values, path);
        else await RunInteractionBackgroundAsync(window, values);
        window.Close();
        System.IO.File.WriteAllLines(path, values);
        return true;
    }

    private static async Task RunDataGridAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Data grid"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<DataGridWindow>().Single();
        await Task.Delay(100);
        view.UpdateLayout();
        var columns = view.Grid.Columns;
        var combo = columns.OfType<DataGridComboBoxColumn>().SingleOrDefault(column => Equals(column.Header, nameof(GridAsset.State)));
        var valueCombo = columns.OfType<DataGridComboBoxColumn>().SingleOrDefault(column => Equals(column.Header, "State (value)"));
        var generated = columns.Count == 4 && valueCombo is not null && columns.OfType<DataGridTextColumn>().Count() == 1 &&
            columns.OfType<DataGridCheckBoxColumn>().Count() == 1 && combo?.ItemsSource is GridAssetState[] choices &&
            choices.SequenceEqual(Enum.GetValues<GridAssetState>());
        var select = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Select first asset"));
        select.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, select));
        values.Add($"data-grid-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"data-grid-contrast={HasReadableText(view, "Data grid")}");
        var selected = view.Grid.SelectedItem as GridAsset;
        var selectionShown = view.Status == "Selected: North pump";
        if (selected is not null) selected.Name = "North pump renamed";
        var nameChanged = view.Status == "Selected: North pump renamed";
        var textColumn = columns.OfType<DataGridTextColumn>().SingleOrDefault();
        var edited = false;
        var began = false;
        var editorFound = false;
        var committed = false;
        var contextFollowsRow = false;
        var editorDetail = "none";
        if (selected is not null && textColumn is not null)
        {
            if (view.Grid.ItemContainerGenerator.ContainerFromItem(selected) is DataGridRow row &&
                textColumn.GetCellContent(selected) is TextBlock display)
            {
                var alternate = new GridAsset { Name = "Alternate asset" };
                var initialText = display.Text == selected.Name;
#if RPF_PORTABLE
                row.DataContext = alternate;
#else
                // Microsoft WPF gives each cell the item of its row, so replacing the item is what reaches the cells.
                row.Item = alternate;
                view.UpdateLayout();
                display = (TextBlock)textColumn.GetCellContent(row);
#endif
                contextFollowsRow = initialText && ReferenceEquals(display.DataContext, alternate) && display.Text == alternate.Name;
#if RPF_PORTABLE
                row.DataContext = selected;
#else
                row.Item = selected;
                view.UpdateLayout();
#endif
            }

            view.Grid.CurrentCell = new DataGridCellInfo(selected, textColumn);
            began = view.Grid.BeginEdit();
            if (began && textColumn.GetCellContent(selected) is TextBox editor)
            {
                editorFound = true;
                var expression = System.Windows.Data.BindingOperations.GetBindingExpression(editor, TextBox.TextProperty);
                editorDetail = $"context:{ReferenceEquals(editor.DataContext, selected)},text:{editor.Text},binding:{expression?.Status},mode:{(textColumn.Binding as System.Windows.Data.Binding)?.Mode}";
                editor.SetCurrentValue(TextBox.TextProperty, "North pump edited");
                committed = view.Grid.CommitEdit(DataGridEditingUnit.Row, true);
                edited = committed && selected.Name == "North pump edited" && view.Status == "Selected: North pump edited";
            }
        }

        values.Add($"data-grid-edit-detail=context:{contextFollowsRow},begin:{began},editor:{editorFound},commit:{committed},{editorDetail},name:{selected?.Name},status:{view.Status}");
        values.Add($"data-grid-scenario={generated && selectionShown && nameChanged && contextFollowsRow && edited}");
        var checkColumn = columns.OfType<DataGridCheckBoxColumn>().SingleOrDefault();
        var booleanEdited = false;
        var enumEdited = false;
        var valueEdited = false;
        var valueCancelled = false;
        var groupCommitted = false;
        var stylesChanged = false;
        if (selected is not null && checkColumn is not null && combo is not null)
        {
            var booleanShown = checkColumn.GetCellContent(selected) is CheckBox { IsChecked: true };
            view.Grid.CurrentCell = new DataGridCellInfo(selected, checkColumn);
            if (view.Grid.BeginEdit() && checkColumn.GetCellContent(selected) is CheckBox checkEditor)
            {
                checkEditor.SetCurrentValue(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, false);
                booleanEdited = view.Grid.CommitEdit(DataGridEditingUnit.Row, true) && booleanShown && !selected.Online;
            }

            var enumStyle = ReferenceEquals(combo.ElementStyle, DataGridComboBoxColumn.DefaultElementStyle) &&
                ReferenceEquals(DataGridComboBoxColumn.DefaultElementStyle, DataGridComboBoxColumn.DefaultEditingElementStyle) &&
                DataGridComboBoxColumn.DefaultElementStyle.TargetType == typeof(ComboBox);
            var enumShown = combo.GetCellContent(selected) is ComboBox { SelectedItem: GridAssetState.Running };
            selected.State = GridAssetState.Standby;
            var enumUpdates = combo.GetCellContent(selected) is TextBlock { Text: "Standby" } or ComboBox { SelectedItem: GridAssetState.Standby };
            selected.State = GridAssetState.Running;
            var toggleStyle = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Toggle status style"));

            // Microsoft WPF uses a changed combo box column style only for cells it builds afterwards.
            void RebuildDisplay()
            {
#if !RPF_PORTABLE
                view.Grid.Items.Refresh();
                view.UpdateLayout();
#endif
            }

            void RebuildEditor()
            {
#if !RPF_PORTABLE
                _ = view.Grid.CancelEdit(DataGridEditingUnit.Cell);
                _ = view.Grid.BeginEdit();
#endif
            }

            var beforeToggle = combo.GetCellContent(selected);
            toggleStyle.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, toggleStyle));
            var afterToggle = combo.GetCellContent(selected);
            var toggleApplied = afterToggle is ComboBox && !ReferenceEquals(beforeToggle, afterToggle) && ReferenceEquals(afterToggle.Style, combo.ElementStyle);
            toggleStyle.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, toggleStyle));
            var toggleRestored = ReferenceEquals(combo.ElementStyle, DataGridComboBoxColumn.DefaultElementStyle);
            var originalDisplay = combo.GetCellContent(selected);
            var customStyle = new Style(typeof(ComboBox));
            combo.EditingElementStyle = customStyle;
            var displayUnchanged = ReferenceEquals(originalDisplay, combo.GetCellContent(selected));
            combo.EditingElementStyle = DataGridComboBoxColumn.DefaultEditingElementStyle;
            combo.ElementStyle = customStyle;
            RebuildDisplay();
            var customDisplay = combo.GetCellContent(selected);
            var customApplied = customDisplay is ComboBox && !ReferenceEquals(originalDisplay, customDisplay) && ReferenceEquals(customDisplay.Style, customStyle);
            combo.ElementStyle = null;
            RebuildDisplay();
            var unstyledDisplay = combo.GetCellContent(selected);
            var cleared = unstyledDisplay is ComboBox && !ReferenceEquals(customDisplay, unstyledDisplay) && unstyledDisplay.Style is null;
            combo.ElementStyle = DataGridComboBoxColumn.DefaultElementStyle;
            RebuildDisplay();
            view.Grid.CurrentCell = new DataGridCellInfo(selected, combo);
            if (view.Grid.BeginEdit() && combo.GetCellContent(selected) is ComboBox enumEditor)
            {
                combo.ElementStyle = customStyle;
                var editorUnchanged = ReferenceEquals(enumEditor, combo.GetCellContent(selected));
                combo.ElementStyle = DataGridComboBoxColumn.DefaultElementStyle;
                var customEditingStyle = new Style(typeof(ComboBox));
                combo.EditingElementStyle = customEditingStyle;
                RebuildEditor();
                var customEditor = combo.GetCellContent(selected) as ComboBox;
                var editorStyled = customEditor is not null && !ReferenceEquals(enumEditor, customEditor) && ReferenceEquals(customEditor.Style, customEditingStyle);
                combo.EditingElementStyle = null;
                RebuildEditor();
                var unstyledEditor = combo.GetCellContent(selected) as ComboBox;
                var editorCleared = unstyledEditor is not null && !ReferenceEquals(customEditor, unstyledEditor) && unstyledEditor.Style is null;
                combo.EditingElementStyle = DataGridComboBoxColumn.DefaultEditingElementStyle;
                RebuildEditor();
                stylesChanged = toggleApplied && toggleRestored && displayUnchanged && editorUnchanged && customApplied && cleared && editorStyled && editorCleared;
                if (combo.GetCellContent(selected) is ComboBox finalEditor)
                {
                    finalEditor.SetCurrentValue(System.Windows.Controls.Primitives.Selector.SelectedItemProperty, GridAssetState.Standby);
                    enumEdited = view.Grid.CommitEdit(DataGridEditingUnit.Row, true) && enumStyle && enumShown && enumUpdates && selected.State == GridAssetState.Standby;
                }
            }
        }

        if (selected is not null && combo is not null && valueCombo is not null)
        {
            var shown = valueCombo.GetCellContent(selected) is ComboBox valueDisplay && Equals(valueDisplay.SelectedValue, GridAssetState.Standby);
            view.Grid.CurrentCell = new DataGridCellInfo(selected, valueCombo);
            if (view.Grid.BeginEdit() && valueCombo.GetCellContent(selected) is ComboBox valueEditor)
            {
                valueEditor.SetCurrentValue(System.Windows.Controls.Primitives.Selector.SelectedValueProperty, GridAssetState.Running);
                valueEdited = view.Grid.CommitEdit(DataGridEditingUnit.Row, true) && shown && selected.State == GridAssetState.Running &&
                    combo.GetCellContent(selected) is ComboBox { SelectedItem: GridAssetState.Running };
            }
        }

        if (selected is not null && valueCombo is not null && valueEdited)
        {
            var edit = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Edit status"));
            edit.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, edit));
            if (view.Grid.BeginEdit() && valueCombo.GetCellContent(selected) is ComboBox cancelEditor)
            {
                var restored = false;
                cancelEditor.SelectionChanged += (_, _) =>
                {
                    if (Equals(cancelEditor.SelectedValue, GridAssetState.Running) &&
                        System.Windows.Data.BindingOperations.IsDataBound(cancelEditor, System.Windows.Controls.Primitives.Selector.SelectedValueProperty))
                    {
                        restored = true;
                    }
                };
                cancelEditor.SetCurrentValue(System.Windows.Controls.Primitives.Selector.SelectedValueProperty, GridAssetState.Standby);
                var sourceUnchanged = selected.State == GridAssetState.Running;
                var cancel = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Cancel edit"));
                cancel.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, cancel));
                valueCancelled = sourceUnchanged && restored && selected.State == GridAssetState.Running;
                _ = view.Grid.CommitEdit(DataGridEditingUnit.Row, true);
            }
        }

        if (selected is not null && checkColumn is not null)
        {
            var edit = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Edit online as row"));
            edit.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, edit));
            if (checkColumn.GetCellContent(selected) is CheckBox groupedEditor &&
                view.Grid.ItemContainerGenerator.ContainerFromItem(selected) is DataGridRow groupedRow)
            {
                groupedEditor.SetCurrentValue(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, true);
                var pending = groupedRow.BindingGroup?.TryGetValue(selected, nameof(GridAsset.Online), out var proposed) == true && proposed is true;
                var deferred = !selected.Online;
                var commit = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Commit row"));
                commit.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, commit));
                groupCommitted = pending && deferred && selected.Online;
            }
        }

        var convertFlag = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Convert optional flag"));
        convertFlag.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, convertFlag));
        var flagTrue = view.OptionalFlagStatus == "Optional flag: true";
        convertFlag.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, convertFlag));
        var flagFalse = view.OptionalFlagStatus == "Optional flag: false";
        convertFlag.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, convertFlag));
        var flagNull = view.OptionalFlagStatus == "Optional flag: unset";
        values.Add($"data-grid-nullable={flagTrue && flagFalse && flagNull}");
        values.Add($"data-grid-boolean={booleanEdited}");
        values.Add($"data-grid-enum={enumEdited}");
        values.Add($"data-grid-value={valueEdited}");
        values.Add($"data-grid-cancel={valueCancelled}");
        values.Add($"data-grid-group-commit={groupCommitted}");
        values.Add($"data-grid-style={stylesChanged}");
        view.Close();
        values.Add($"data-grid-close={!window.LiveViews.Contains(view)}");
    }

    private static async Task RunStyleSetterCardAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Style setter card"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<StyleSetterWindow>().Single();
        var card = Descendants(view).OfType<StyleSetterCard.StyleSetterView>().Single();
        var toggle = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Toggle trigger"));
        await Task.Delay(100);
        view.UpdateLayout();
        var initial = card.Width == 42 && card.Height == 12 && card.ActualWidth == 42;
        toggle.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, toggle));
        await Task.Delay(100);
        view.UpdateLayout();
        var active = card.Width == 84 && card.Height == 24 && card.ActualWidth == 84;
        toggle.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, toggle));
        await Task.Delay(100);
        view.UpdateLayout();
        var restored = card.Width == 42 && card.Height == 12 && card.ActualWidth == 42;
        values.Add($"style-setter-card-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"style-setter-card-contrast={HasReadableText(view, "Style setter card")}");
        values.Add($"style-setter-card-scenario={initial && active && restored}");
        view.Close();
        values.Add($"style-setter-card-close={!window.LiveViews.Contains(view)}");
    }

    private static async Task RunContentAlignmentAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Content alignment"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<ContentAlignmentWindow>().Single();
        var card = Descendants(view).OfType<ContentAlignmentCard.AlignmentView>().Single();
        var defaultHost = (System.Windows.Controls.ContentControl)card.FindName("DefaultHost");
        var templateHost = (System.Windows.Controls.ContentControl)card.FindName("TemplateHost");
        var defaultChild = (System.Windows.FrameworkElement)defaultHost.Content;
        var templateChild = (System.Windows.FrameworkElement)templateHost.Content;
        var move = Descendants(card).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Move content to the other corner"));
        await Task.Delay(100);
        view.UpdateLayout();
        bool At(System.Windows.FrameworkElement child, System.Windows.FrameworkElement host, double x, double y)
        {
            var position = child.TranslatePoint(new System.Windows.Point(), host);
            values.Add($"content-alignment-position={position.X},{position.Y} expected={x},{y}");
            return Math.Abs(position.X - x) < 0.01 && Math.Abs(position.Y - y) < 0.01;
        }

        var initial = At(defaultChild, defaultHost, 84, 28) & At(templateChild, templateHost, 160, 48);
        move.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, move));
        await Task.Delay(100);
        view.UpdateLayout();
        var trailing = (At(defaultChild, defaultHost, 84, 28) & At(templateChild, templateHost, 160, 48)) &&
            defaultHost.HorizontalContentAlignment == System.Windows.HorizontalAlignment.Right && defaultHost.VerticalContentAlignment == System.Windows.VerticalAlignment.Bottom;
        move.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, move));
        await Task.Delay(100);
        view.UpdateLayout();
        var leading = (At(defaultChild, defaultHost, 84, 28) & At(templateChild, templateHost, 8, 8)) &&
            defaultHost.HorizontalContentAlignment == System.Windows.HorizontalAlignment.Left && defaultHost.VerticalContentAlignment == System.Windows.VerticalAlignment.Top;
        values.Add($"content-alignment-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"content-alignment-contrast={HasReadableText(view, "Content alignment")}");
        values.Add($"content-alignment-scenario={initial && trailing && leading}");
        view.Close();
        values.Add($"content-alignment-close={!window.LiveViews.Contains(view)}");
    }

    private static async Task RunAccessibilityAsync(MainWindow window, List<string> values)
    {
        FolderDialogWindow? folder = null;
        if (Environment.GetEnvironmentVariable("RPF_ATSPI_TEST_FOLDER") == "1")
        {
            var folderLauncher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Folder chooser"));
            folderLauncher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, folderLauncher));
            folder = window.LiveViews.OfType<FolderDialogWindow>().Single();
        }

        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Accessibility bridge"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<AccessibilityWindow>().Single();
        var start = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Start bridge"));
        var stop = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Stop bridge"));
        var initial = start.IsEnabled && !stop.IsEnabled;
        async Task StartThroughButton()
        {
            start.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, start));
            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (view.IsStarting && timer.Elapsed < TimeSpan.FromSeconds(15)) await Task.Delay(25);
        }

        view.Address = "not-a-bus-address";
        await StartThroughButton();
        var invalid = !view.IsServing && start.IsEnabled && !stop.IsEnabled && view.Status.StartsWith("Accessibility bridge failed:", StringComparison.Ordinal);
        view.Address = Environment.GetEnvironmentVariable("RPF_ATSPI_TEST_ADDRESS") ?? string.Empty;
        await StartThroughButton();
        var started = view.IsServing && !start.IsEnabled && stop.IsEnabled && view.Status == "Accessibility bridge running.";
        var ready = Environment.GetEnvironmentVariable("RPF_ATSPI_TEST_READY");
        var release = Environment.GetEnvironmentVariable("RPF_ATSPI_TEST_RELEASE");
        var released = false;
        if (started && !string.IsNullOrEmpty(ready) && !string.IsNullOrEmpty(release))
        {
            System.IO.File.WriteAllText(ready, "ready");
            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (!System.IO.File.Exists(release) && timer.Elapsed < TimeSpan.FromSeconds(20)) await Task.Delay(25);
            released = System.IO.File.Exists(release);
        }

        stop.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, stop));
        var stopped = !view.IsServing && start.IsEnabled && !stop.IsEnabled && view.Status == "Accessibility bridge stopped.";
        await StartThroughButton();
        var restarted = view.IsServing;
        values.Add($"accessibility-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"accessibility-contrast={HasReadableText(view, "Accessibility bridge")}");
        values.Add($"accessibility-scenario={initial && invalid && started && released && stopped && restarted}");
        view.Close();
        folder?.Close();
        values.Add($"accessibility-close={!window.LiveViews.Contains(view) && !view.IsServing}");
    }

    private static async Task RunAccessibilityCancelAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Accessibility bridge"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<AccessibilityWindow>().Single();
        view.Address = Environment.GetEnvironmentVariable("RPF_ATSPI_TEST_ADDRESS") ?? string.Empty;
        var start = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Start bridge"));
        start.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, start));
        var starting = view.IsStarting && !start.IsEnabled && view.Status == "Starting accessibility bridge...";
        var ready = Environment.GetEnvironmentVariable("RPF_ATSPI_TEST_READY");
        var release = Environment.GetEnvironmentVariable("RPF_ATSPI_TEST_RELEASE");
        var released = false;
        if (!string.IsNullOrEmpty(ready) && !string.IsNullOrEmpty(release))
        {
            System.IO.File.WriteAllText(ready, "ready");
            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (!System.IO.File.Exists(release) && timer.Elapsed < TimeSpan.FromSeconds(20)) await Task.Delay(25);
            released = System.IO.File.Exists(release);
        }

        view.Close();
        var wait = System.Diagnostics.Stopwatch.StartNew();
        while (view.IsStarting && wait.Elapsed < TimeSpan.FromSeconds(15)) await Task.Delay(25);
        values.Add($"accessibility-cancel-scenario={starting && released && !view.IsStarting && !view.IsServing && !window.LiveViews.Contains(view)}");
    }

    private static async Task RunAccessibilityWatchAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Accessibility bridge"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<AccessibilityWindow>().Single();
        view.Address = Environment.GetEnvironmentVariable("RPF_ATSPI_TEST_ADDRESS") ?? string.Empty;
        var watch = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Watch accessibility settings"));
        var manual = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Start bridge"));
        var stop = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Stop bridge"));
        watch.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, watch));
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (view.IsStarting && timer.Elapsed < TimeSpan.FromSeconds(15)) await Task.Delay(25);
        var watching = view.IsWatching && !view.IsServing && !watch.IsEnabled && !manual.IsEnabled && stop.IsEnabled;
        var ready = Environment.GetEnvironmentVariable("RPF_ATSPI_TEST_READY");
        var release = Environment.GetEnvironmentVariable("RPF_ATSPI_TEST_RELEASE");
        var released = false;
        var observedServing = false;
        if (watching && !string.IsNullOrEmpty(ready) && !string.IsNullOrEmpty(release))
        {
            System.IO.File.WriteAllText(ready, "ready");
            timer.Restart();
            while (!System.IO.File.Exists(release) && timer.Elapsed < TimeSpan.FromSeconds(20))
            {
                if (!observedServing && view.IsServing && view.Status == "Watching accessibility settings: bridge running.")
                {
                    System.IO.File.WriteAllText($"{ready}.serving", "ready");
                    observedServing = true;
                }
                await Task.Delay(25);
            }
            released = System.IO.File.Exists(release);
        }

        timer.Restart();
        while ((view.IsServing || view.Status != "Watching accessibility settings: waiting for assistive technology.") && timer.Elapsed < TimeSpan.FromSeconds(4)) await Task.Delay(25);
        var idle = view.IsWatching && !view.IsServing && view.Status == "Watching accessibility settings: waiting for assistive technology.";
        stop.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, stop));
        timer.Restart();
        while (view.IsStarting && timer.Elapsed < TimeSpan.FromSeconds(15)) await Task.Delay(25);
        var stopped = !view.IsWatching && !view.IsServing && watch.IsEnabled && !stop.IsEnabled && view.Status == "Accessibility bridge stopped.";
        watch.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, watch));
        timer.Restart();
        while (view.IsStarting && timer.Elapsed < TimeSpan.FromSeconds(15)) await Task.Delay(25);
        var restarted = view.IsWatching;
        values.Add($"accessibility-watch-session-match={Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS") == view.Address}");
        values.Add($"accessibility-watch-observed-serving={observedServing}");
        values.Add($"accessibility-watch-released={released}");
        values.Add($"accessibility-watch-idle={idle}");
        view.Close();
        await view.Shutdown;
        values.Add($"accessibility-watch-scenario={watching && observedServing && released && idle && stopped && restarted && !view.IsWatching && !window.LiveViews.Contains(view)}");
    }

    private static async Task RunLinuxDbusAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Linux D-Bus"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<DbusWindow>().Single();
        var address = Environment.GetEnvironmentVariable("RPF_DBUS_TEST_ADDRESS") ?? string.Empty;
        async Task<bool> Query(string target)
        {
            var button = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(item => Equals(item.Content, target));
            button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
            var deadline = System.Diagnostics.Stopwatch.StartNew();
            while (view.Status == "Connecting..." && deadline.Elapsed < TimeSpan.FromSeconds(12)) await Task.Delay(25);
            return view.Status.Contains("Bus ID:") && view.Status.Contains("Connection name:") &&
                view.Status.Contains("Daemon has owner: True") && view.Status.Contains("org.freedesktop.DBus");
        }

        var isolated = !string.IsNullOrEmpty(address) && Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS") == address &&
            Environment.GetEnvironmentVariable("DBUS_SYSTEM_BUS_ADDRESS") == address;
        var session = isolated && await Query("Session");
        var system = isolated && await Query("System");
        view.Address = address;
        var explicitAddress = isolated && await Query("Explicit address");
        view.Address = string.Empty;
        var invalid = !await Query("Explicit address") && view.Status.StartsWith("Bus query failed:");
        values.Add($"linux-dbus-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"linux-dbus-contrast={HasReadableText(view, "Linux D-Bus")}");
        values.Add($"linux-dbus-scenario={session && system && explicitAddress && invalid}");
        view.Close();
        values.Add($"linux-dbus-close={!window.LiveViews.Contains(view)}");
    }

    private static async Task RunViewport3DSceneAsync(MainWindow window, List<string> values, string path)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "3D picking workspace"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var viewport = window.LiveViews.OfType<Viewport3DParitySample.MainWindow>().Single();
        viewport.UpdateLayout();
        var status = (System.Windows.Controls.TextBlock)viewport.FindName("Status");
        var receipt = (System.Windows.Controls.TextBlock)viewport.FindName("Receipt");
        var scene = (System.Windows.Controls.Viewport3D)viewport.FindName("Scene");
        var loadedDeadline = System.Diagnostics.Stopwatch.StartNew();
        while (status.Text == "Waiting for the first arranged frame." && loadedDeadline.Elapsed < TimeSpan.FromSeconds(5)) await Task.Delay(50);
        var initial = status.Text == "Initial perspective depth pick: PASS";
        var initialDetail = $"size:{scene.ActualWidth},{scene.ActualHeight} " + status.Text + " | " + receipt.Text;
        var run = Descendants(viewport).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run full scenario"));
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        string[] checks = ["near-first", "moved-far-first", "orthographic-far-first", "barycentric", "ancestry", "named", "shared-mesh", "material"];
        var passed = status.Text == "Full transform, camera, material, ancestry, and picking scenario: PASS" && checks.All(check => receipt.Text.Contains(check + "=True", StringComparison.Ordinal));
        var scenarioDetail = status.Text + " | " + receipt.Text;
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var repeated = status.Text == "Full transform, camera, material, ancestry, and picking scenario: PASS" && checks.All(check => receipt.Text.Contains(check + "=True", StringComparison.Ordinal));
        var layerOrder = CheckViewportMaterialLayers(viewport);
        var additive = CheckViewportAdditiveMaterial(viewport);
        var resetButton = Descendants(viewport).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Reset"));
        resetButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, resetButton));
        var reset = status.Text == "Scene reset to the initial perspective depth stack.";
        var contrast = HasReadableText(viewport, "Viewport3D transform and picking parity", "Compatibility receipt");
        viewport.Width = 700;
        viewport.Height = 500;
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        while ((viewport.ActualWidth > 720 || viewport.ActualHeight > 520) && deadline.Elapsed < TimeSpan.FromSeconds(5)) await Task.Delay(50);
        viewport.UpdateLayout();
        var scroll = (System.Windows.Controls.ScrollViewer)viewport.FindName("WorkspaceScroll");
        scroll.ScrollToRightEnd();
        scroll.ScrollToBottom();
        viewport.UpdateLayout();
        var reachable = viewport.ActualWidth <= 720 && viewport.ActualHeight <= 520 && scroll.ScrollableWidth > 0 && scroll.ScrollableHeight > 0 && Math.Abs(scroll.HorizontalOffset - scroll.ScrollableWidth) < 1 && Math.Abs(scroll.VerticalOffset - scroll.ScrollableHeight) < 1;
        values.Add($"viewport-3d-scene-open={ReferenceEquals(viewport.Owner, window)}");
        values.Add($"viewport-3d-scene-contrast={contrast}");
        values.Add($"viewport-3d-scene-scenario={initial && passed && repeated && layerOrder && additive && reset && reachable}");
        values.Add($"viewport-3d-scene-detail=initial:{initial} passed:{passed} repeated:{repeated} layers:{layerOrder} additive:{additive} reset:{reset} scroll:{reachable} size:{viewport.ActualWidth},{viewport.ActualHeight} extent:{scroll.ScrollableWidth},{scroll.ScrollableHeight} offset:{scroll.HorizontalOffset},{scroll.VerticalOffset} initial-receipt:{initialDetail} full-receipt:{scenarioDetail}");
        viewport.Close();
        values.Add($"viewport-3d-scene-close={!window.LiveViews.Contains(viewport)}");
    }

    private static bool CheckViewportMaterialLayers(Viewport3DParitySample.MainWindow viewport)
    {
        var button = Descendants(viewport).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(item => Equals(item.Content, "Change material layer order"));
        var model = (System.Windows.Media.Media3D.GeometryModel3D)viewport.FindName("FarModel");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var first = (System.Windows.Media.Media3D.MaterialGroup)model.Material;
        var diffuseLast = first.Children.Count == 3 && first.Children[0] is System.Windows.Media.Media3D.EmissiveMaterial && first.Children[1] is System.Windows.Media.Media3D.EmissiveMaterial && first.Children[2] is System.Windows.Media.Media3D.DiffuseMaterial && ReferenceEquals(model.Material, model.BackMaterial);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var second = (System.Windows.Media.Media3D.MaterialGroup)model.Material;
        return diffuseLast && second.Children.Count == 3 && second.Children[0] is System.Windows.Media.Media3D.DiffuseMaterial && second.Children[1] is System.Windows.Media.Media3D.EmissiveMaterial && second.Children[2] is System.Windows.Media.Media3D.EmissiveMaterial && ReferenceEquals(model.Material, model.BackMaterial);
    }

    private static bool CheckViewportAdditiveMaterial(Viewport3DParitySample.MainWindow viewport)
    {
        var button = Descendants(viewport).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(item => Equals(item.Content, "Toggle additive near cube"));
        var model = (System.Windows.Media.Media3D.GeometryModel3D)viewport.FindName("NearModel");
        var original = model.Material;
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var additive = model.Material is System.Windows.Media.Media3D.EmissiveMaterial && ReferenceEquals(model.Material, model.BackMaterial);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        return additive && ReferenceEquals(model.Material, original) && ReferenceEquals(model.Material, model.BackMaterial);
    }

    private static void RunLogicalTreeResources(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Logical tree resources"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var logical = window.LiveViews.OfType<LogicalTreeResourceSample.MainWindow>().Single();
        var status = (System.Windows.Controls.TextBlock)logical.FindName("ResultStatus");
        var traversal = (System.Windows.Controls.TextBlock)logical.FindName("TraversalStatus");
        var resources = (System.Windows.Controls.TextBlock)logical.FindName("ResourceStatus");
        bool CheckStage(int stage) => status.Text.Contains($"PASS | stage={stage}", StringComparison.Ordinal) && traversal.Text.Contains("Run text child=True", StringComparison.Ordinal) && resources.Text.Contains("identity=True", StringComparison.Ordinal);
        void Click(string caption)
        {
            var action = Descendants(logical).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, caption));
            action.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, action));
        }

        var initial = CheckStage(0);
        Click("Use paragraph scope");
        var scoped = CheckStage(1);
        Click("Change live resource");
        var replaced = CheckStage(2);
        Click("Move to second document");
        var moved = CheckStage(3);
        var movedPath = traversal.Text;
        Click("Run full scenario");
        var full = CheckStage(3);
        Click("Reset");
        var reset = CheckStage(0);
        values.Add($"logical-tree-resources-open={ReferenceEquals(logical.Owner, window)}");
        values.Add($"logical-tree-resources-contrast={HasReadableText(logical, "Logical tree and document resource parity", "Live FlowDocument")}");
        values.Add($"logical-tree-resources-scenario={initial && scoped && replaced && moved && full && reset}");
        values.Add($"logical-tree-resources-detail=initial:{initial} scoped:{scoped} replaced:{replaced} moved:{moved} full:{full} reset:{reset} initial-path:{traversal.Text} moved-path:{movedPath}");
        logical.Close();
        values.Add($"logical-tree-resources-close={!window.LiveViews.Contains(logical)}");
    }

    private static async Task RunRetainedDrawingAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Retained drawing"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var drawing = window.LiveViews.OfType<RetainedDrawingParitySample.MainWindow>().Single();
        drawing.UpdateLayout();
        var run = Descendants(drawing).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run full scenario"));
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var status = (System.Windows.Controls.TextBlock)drawing.FindName("Status");
        var receipt = (System.Windows.Controls.TextBlock)drawing.FindName("Receipt");
        string[] checks = ["baseline", "live-paint", "live-geometry", "geometry-clone-freeze", "replaced", "cleared", "restored", "gradient-baseline", "gradient-mutation", "gradient-repeat", "gradient-absolute", "gradient-scRGB", "gradient-reflect", "gradient-boundary-stress", "gradient-frozen-clone", "gradient-animation-clock", "gradient-dynamic-resource"];
        var passed = status.Text == "Full retained drawing and linear-gradient scenario: PASS" && checks.All(check => receipt.Text.Contains(check + "=True", StringComparison.Ordinal));
        drawing.Width = 700;
        drawing.Height = 500;
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        while ((drawing.ActualWidth > 720 || drawing.ActualHeight > 520) && deadline.Elapsed < TimeSpan.FromSeconds(5)) await Task.Delay(50);
        drawing.UpdateLayout();
        var scroll = (System.Windows.Controls.ScrollViewer)drawing.FindName("WorkspaceScroll");
        scroll.ScrollToRightEnd();
        scroll.ScrollToBottom();
        drawing.UpdateLayout();
        var reachable = drawing.ActualWidth <= 720 && drawing.ActualHeight <= 520 && scroll.ScrollableWidth > 0 && scroll.ScrollableHeight > 0 && Math.Abs(scroll.HorizontalOffset - scroll.ScrollableWidth) < 1 && Math.Abs(scroll.VerticalOffset - scroll.ScrollableHeight) < 1;
        values.Add($"retained-drawing-open={ReferenceEquals(drawing.Owner, window)}");
        values.Add($"retained-drawing-contrast={HasReadableText(drawing, "Retained DrawingVisual parity", "Compatibility receipt")}");
        values.Add($"retained-drawing-scenario={passed && reachable}");
        values.Add($"retained-drawing-detail=scroll:{reachable} size:{drawing.ActualWidth},{drawing.ActualHeight} extent:{scroll.ScrollableWidth},{scroll.ScrollableHeight} offset:{scroll.HorizontalOffset},{scroll.VerticalOffset} {status.Text} | {receipt.Text}");
        drawing.Close();
        values.Add($"retained-drawing-close={!window.LiveViews.Contains(drawing)}");
    }

    private static void RunTextCasing(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Text input casing"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var viewWindow = window.LiveViews.Single(item => item.Content is TextCasingCard.TextCasingView);
        var view = (TextCasingCard.TextCasingView)viewWindow.Content;
        var normal = (System.Windows.Controls.TextBox)view.FindName("NormalEditor");
        var lower = (System.Windows.Controls.TextBox)view.FindName("LowerEditor");
        var upper = (System.Windows.Controls.TextBox)view.FindName("UpperEditor");
        var initial = normal.Text == "Mixed programmatic text" && lower.Text == "Mixed programmatic text" && upper.Text == "Mixed";
        normal.SelectAll();
        AdvancedApplicationProbe.Insert(normal, "aBc");
        lower.SelectAll();
        AdvancedApplicationProbe.Insert(lower, "aBc");
        upper.SelectAll();
        AdvancedApplicationProbe.Insert(upper, "aBc");
        var modes = normal.Text == "aBc" && lower.Text == "abc" && upper.Text == "ABC";
        upper.SelectAll();
        AdvancedApplicationProbe.Insert(upper, "abcdefghijklmnop");
        var limited = upper.Text == "ABCDEFGHIJKL";
        values.Add($"text-casing-open={ReferenceEquals(viewWindow.Owner, window)}");
        values.Add($"text-casing-contrast={HasReadableText(viewWindow, "Text entry casing", "Normal input", "Lowercase input")}");
        values.Add($"text-casing-scenario={initial && modes && limited}");
        values.Add($"text-casing-detail=initial:{initial} modes:{modes} limited:{limited} normal:{normal.Text} lower:{lower.Text} upper:{upper.Text}");
        viewWindow.Close();
        values.Add($"text-casing-close={!window.LiveViews.Contains(viewWindow)}");
    }

    private static void RunBindingStyleGallery(MainWindow window, List<string> values, string path)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Binding and style gallery"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var gallery = window.LiveViews.OfType<ControlGallery.MainWindow>().Single();
        gallery.UpdateLayout();
        values.Add($"binding-style-gallery-open={ReferenceEquals(gallery.Owner, window)}");
        var label = (System.Windows.Controls.Label)gallery.FindName("Heading");
        values.Add($"binding-style-gallery-contrast={label.Foreground is System.Windows.Media.SolidColorBrush brush && brush.Color.G > brush.Color.R + 50 && brush.Color.B > brush.Color.R + 50}");
        AdvancedApplicationProbe.Gallery(gallery, values);
        AdvancedApplicationProbe.Capture(gallery, path);
        values.Add("binding-style-gallery-scenario=True");
        gallery.Close();
        values.Add($"binding-style-gallery-close={!window.LiveViews.Contains(gallery)}");
    }

    private static void RunTaskBoard(MainWindow window, List<string> values, string path)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Project task board"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var board = window.LiveViews.OfType<TaskBoard.MainWindow>().Single();
        board.UpdateLayout();
        values.Add($"task-board-open={ReferenceEquals(board.Owner, window)}");
        var label = VisualDescendants(board).OfType<System.Windows.Controls.Label>().First(item => Equals(item.Content, "Project task board"));
        values.Add($"task-board-contrast={label.Foreground is System.Windows.Media.SolidColorBrush brush && brush.Color.G > brush.Color.R + 50 && brush.Color.B > brush.Color.R + 50}");
        AdvancedApplicationProbe.Board(board, values);
        AdvancedApplicationProbe.Capture(board, path);
        values.Add("task-board-scenario=True");
        board.Close();
        values.Add($"task-board-close={!window.LiveViews.Contains(board)}");
    }

    private static async Task RunDesktopMenusAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Desktop menus"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var menuWindow = window.LiveViews.OfType<DesktopMenuWindow>().Single();
        var menu = (System.Windows.Controls.MenuItem)menuWindow.FindName("OpenSensorsCommandItem");
        var button = (System.Windows.Controls.Button)menuWindow.FindName("OpenDashboardButton");
        var enabled = (System.Windows.Controls.CheckBox)menuWindow.FindName("AllowDashboardCommand");
        var file = (System.Windows.Controls.MenuItem)menuWindow.FindName("FileMenu");
        var recent = (System.Windows.Controls.MenuItem)menuWindow.FindName("RecentMenu");
        var status = (System.Windows.Controls.TextBlock)menuWindow.FindName("Status");
        var shared = ReferenceEquals(menu.Command, button.Command) && menu.IsEnabled && button.IsEnabled;
        typeof(System.Windows.Controls.MenuItem).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(menu, null);
        await WaitForMenuStateAsync(() => status.Text == "Command executed: menu:Factory sensors");
        var menuExecuted = status.Text == "Command executed: menu:Factory sensors";
        typeof(System.Windows.Controls.Button).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, null);
        var buttonExecuted = status.Text == "Command executed: button:Command center";
        file.IsSubmenuOpen = true;
        recent.IsSubmenuOpen = true;
        var toggle = typeof(System.Windows.Controls.Primitives.ToggleButton).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null)!;
        toggle.Invoke(enabled, null);

        // Microsoft WPF updates a command item only while its parent menu is open, and a menu closes at once on a desktop without mouse input.
#if RPF_PORTABLE
        bool MenuDisabled() => !menu.IsEnabled;
#else
        bool MenuDisabled() => !menu.IsEnabled || (!recent.IsSubmenuOpen && menu.Command?.CanExecute(menu.CommandParameter) == false);
#endif
        await WaitForMenuStateAsync(() => MenuDisabled() && !button.IsEnabled);
        var disabled = MenuDisabled() && !button.IsEnabled;
        var disabledDetail = $"check:{enabled.IsChecked} menu:{menu.IsEnabled} button:{button.IsEnabled} query:{menu.Command?.CanExecute(menu.CommandParameter)} status:{status.Text}";
        toggle.Invoke(enabled, null);
        await WaitForMenuStateAsync(() => menu.IsEnabled && button.IsEnabled);
        var restored = menu.IsEnabled && button.IsEnabled && ReferenceEquals(menu.Command, button.Command);
        file.IsSubmenuOpen = false;
        var view = (System.Windows.Controls.MenuItem)menuWindow.FindName("ViewMenu");
        var theme = (System.Windows.Controls.MenuItem)menuWindow.FindName("ThemeMenu");
        var light = (System.Windows.Controls.MenuItem)menuWindow.FindName("LightTheme");
        var dark = (System.Windows.Controls.MenuItem)menuWindow.FindName("DarkTheme");
        var showStatus = (System.Windows.Controls.MenuItem)menuWindow.FindName("ShowStatus");
        var clickMenu = typeof(System.Windows.Controls.MenuItem).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        view.IsSubmenuOpen = true;
        theme.IsSubmenuOpen = true;
        clickMenu.Invoke(dark, null);
        await WaitForMenuStateAsync(() => status.Text == "Dark theme");
        var darkSelected = dark.IsChecked && !light.IsChecked && status.Text == "Dark theme";
        view.IsSubmenuOpen = true;
        theme.IsSubmenuOpen = true;
        clickMenu.Invoke(light, null);
        await WaitForMenuStateAsync(() => status.Text == "Light theme");
        var lightSelected = light.IsChecked && !dark.IsChecked && status.Text == "Light theme";
        view.IsSubmenuOpen = true;
        clickMenu.Invoke(showStatus, null);
        await WaitForMenuStateAsync(() => status.Visibility == System.Windows.Visibility.Collapsed);
        var hidden = status.Visibility == System.Windows.Visibility.Collapsed;
        clickMenu.Invoke(showStatus, null);
        await WaitForMenuStateAsync(() => status.Visibility == System.Windows.Visibility.Visible);
        var shown = status.Visibility == System.Windows.Visibility.Visible;
        values.Add($"desktop-menus-open={ReferenceEquals(menuWindow.Owner, window)}");
        values.Add($"desktop-menus-contrast={HasReadableText(menuWindow, "Desktop dashboard menu")}");
        values.Add($"desktop-menus-scenario={shared && menuExecuted && buttonExecuted && disabled && restored && darkSelected && lightSelected && hidden && shown}");
        values.Add($"desktop-menus-detail=shared:{shared} menu:{menuExecuted} button:{buttonExecuted} disabled:{disabled} restored:{restored} disabled-state:{disabledDetail} restored-state:check:{enabled.IsChecked} menu:{menu.IsEnabled} button:{button.IsEnabled} status:{status.Text}");
        values.Add($"desktop-menus-checkable=dark:{darkSelected} light:{lightSelected} hidden:{hidden} shown:{shown}");
        menuWindow.Close();
        values.Add($"desktop-menus-close={!window.LiveViews.Contains(menuWindow)}");
    }

    private static async Task WaitForMenuStateAsync(Func<bool> predicate)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (!predicate() && timer.Elapsed < TimeSpan.FromSeconds(2)) await Task.Delay(20);
    }

#if RPF_PORTABLE
    private static async Task RunBrowserDialogsAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Browser laboratory"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var browser = window.LiveViews.OfType<BrowserWindow>().Single();
        var left = browser.LeftPane;
        var right = browser.RightPane;
        await WaitForBrowserConditionAsync(() => left.Status.Text.Contains("Loaded", StringComparison.Ordinal) && right.Status.Text.Contains("Loaded", StringComparison.Ordinal));
        var answer = Descendants(left.View).OfType<System.Windows.Controls.TextBox>().Single(item => item.Name == "LeftBrowserDialogAnswer");
        answer.Text = "hello 世界";
        ClickBrowserAction(left, "Accept dialogs");
        var alert = Convert.ToString(left.Browser.InvokeScript("showSampleAlert"), CultureInfo.InvariantCulture) == "alert acknowledged";
        var confirm = Convert.ToString(left.Browser.InvokeScript("showSampleConfirm"), CultureInfo.InvariantCulture) == "accepted";
        var prompt = Convert.ToString(left.Browser.InvokeScript("showSamplePrompt"), CultureInfo.InvariantCulture) == "text:hello 世界";
        var independent = Convert.ToString(right.Browser.InvokeScript("showSampleConfirm"), CultureInfo.InvariantCulture) == "canceled";
        answer.Text = string.Empty;
        ClickBrowserAction(left, "Accept dialogs");
        var empty = Convert.ToString(left.Browser.InvokeScript("showSamplePrompt"), CultureInfo.InvariantCulture) == "text:";
        ClickBrowserAction(left, "Default dialogs");
        var reset = Convert.ToString(left.Browser.InvokeScript("showSamplePrompt"), CultureInfo.InvariantCulture) == "canceled";
        ClickBrowserAction(left, "Cancel dialogs");
        var canceled = Convert.ToString(left.Browser.InvokeScript("showSampleConfirm"), CultureInfo.InvariantCulture) == "canceled" &&
            Convert.ToString(left.Browser.InvokeScript("showSamplePrompt"), CultureInfo.InvariantCulture) == "canceled";
        browser.Width = 800;
        browser.Height = 600;
        await Task.Delay(250);
        browser.UpdateLayout();
        var toolbar = Descendants(left.View).OfType<System.Windows.Controls.Grid>().Single(item => item.Name == "LeftBrowserToolbar");
        var actions = Descendants(left.View).OfType<System.Windows.Controls.ScrollViewer>().Single(item => item.Name == "LeftBrowserActions");
        actions.ScrollToBottom();
        var overlay = Descendants(left.View).OfType<System.Windows.Controls.CheckBox>().Single(item => item.Name == "LeftBrowserOverlay");
        var reserved = System.Windows.Controls.Grid.GetRow(left.Browser) == 1 && System.Windows.Controls.Grid.GetRowSpan(left.Browser) == 1;
        overlay.IsChecked = true;
        var overlapping = System.Windows.Controls.Grid.GetRow(left.Browser) == 0 && System.Windows.Controls.Grid.GetRowSpan(left.Browser) == 2;
        overlay.IsChecked = false;
        var restored = System.Windows.Controls.Grid.GetRow(left.Browser) == 1 && System.Windows.Controls.Grid.GetRowSpan(left.Browser) == 1 && System.Windows.Controls.Grid.GetRow(right.Browser) == 1;
        await WaitForBrowserConditionAsync(() => left.Browser.ActualHeight >= 50 && toolbar.ActualHeight > 0 && actions.ExtentHeight > actions.ViewportHeight && actions.VerticalOffset > 0);
        var compact = left.Browser.ActualHeight >= 50 && toolbar.ActualHeight > 0 && actions.ExtentHeight > actions.ViewportHeight && actions.VerticalOffset > 0 && reserved && overlapping && restored;
        values.Add($"browser-dialogs-open={ReferenceEquals(browser.Owner, window)}");
        values.Add($"browser-dialogs-contrast={HasReadableText(browser, "Independent views · local DOM counters · retained tabs · WebGL water and sound presets")}");
        values.Add($"browser-dialogs-scenario={alert && confirm && prompt && independent && empty && canceled && reset}");
        values.Add($"browser-dialogs-compact={compact}");
        values.Add($"browser-dialogs-detail=alert:{alert} confirm:{confirm} prompt:{prompt} independent:{independent} empty:{empty} canceled:{canceled} reset:{reset} reserved:{reserved} overlay:{overlapping} restored:{restored} browser:{left.Browser.ActualHeight} toolbar:{toolbar.ActualHeight} extent:{actions.ExtentHeight} viewport:{actions.ViewportHeight} offset:{actions.VerticalOffset}");
        browser.Close();
        values.Add($"browser-dialogs-close={!window.LiveViews.Contains(browser)}");
    }

    private static async Task RunBrowserPopupsAsync(MainWindow window, List<string> values)
    {
        Mark("browser popups: opening laboratory");
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Browser laboratory"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var browser = window.LiveViews.OfType<BrowserWindow>().Single();
        var parent = browser.LeftPane;
        await WaitForBrowserConditionAsync(() => parent.Status.Text.Contains("Loaded", StringComparison.Ordinal));
        Mark("browser popups: parent ready");
        var initialPanes = browser.BrowserPanes.Count;
        var initialTabs = browser.BrowserTabs.Items.Count;
        ClickBrowserAction(parent, "Popups → tab");
        ClickBrowserAction(parent, "C# popup");
        await WaitForBrowserConditionAsync(() => browser.BrowserPanes.Count == initialPanes + 1);
        Mark("browser popups: tab adopted");
        var child = browser.BrowserPanes.Single(pane => pane.Browser.Name.StartsWith("PopupBrowser", StringComparison.Ordinal));
        await WaitForBrowserConditionAsync(() => child.Status.Text.Contains("Loaded", StringComparison.Ordinal));
        var adoptedTab = browser.BrowserTabs.Items.Count == initialTabs + 1 && browser.BrowserTabs.SelectedIndex == initialTabs;
        child.IncrementCounter();
        parent.IncrementCounter();
        var independent = child.Status.Text.EndsWith("= 1", StringComparison.Ordinal) && parent.Status.Text.EndsWith("= 1", StringComparison.Ordinal);
        _ = parent.Browser.InvokeScript("eval", "window.lastOpenedPopup.close(); true");
        await WaitForBrowserConditionAsync(() => browser.BrowserPanes.Count == initialPanes && browser.BrowserTabs.Items.Count == initialTabs);
        Mark("browser popups: tab closed");
        var closedTab = browser.BrowserPanes.Count == initialPanes && browser.BrowserTabs.Items.Count == initialTabs;
        ClickBrowserAction(parent, "Popups → window");
        ClickBrowserAction(parent, "C# popup");
        await WaitForBrowserConditionAsync(() => browser.BrowserPanes.Count == initialPanes + 1);
        Mark("browser popups: window adopted");
        var windowChild = browser.BrowserPanes.Single(pane => pane.Browser.Name.StartsWith("PopupBrowser", StringComparison.Ordinal));
        var popupWindow = System.Windows.Application.Current.Windows.Cast<System.Windows.Window>().Single(item => ReferenceEquals(item.Content, windowChild.View));
        var adoptedWindow = ReferenceEquals(popupWindow.Owner, browser);
        popupWindow.Close();
        await WaitForBrowserConditionAsync(() => browser.BrowserPanes.Count == initialPanes);
        Mark("browser popups: window closed");
        parent.IncrementCounter();
        var closedWindow = browser.BrowserPanes.Count == initialPanes && parent.Status.Text.EndsWith("= 2", StringComparison.Ordinal);
        values.Add($"browser-popups-open={ReferenceEquals(browser.Owner, window)}");
        values.Add($"browser-popups-contrast={HasReadableText(browser, "Independent views · local DOM counters · retained tabs · WebGL water and sound presets")}");
        values.Add($"browser-popups-scenario={adoptedTab && independent && closedTab && adoptedWindow && closedWindow}");
        values.Add($"browser-popups-detail=tab:{adoptedTab} independent:{independent} tab-closed:{closedTab} window:{adoptedWindow} window-closed:{closedWindow}");
        browser.Close();
        values.Add($"browser-popups-close={!window.LiveViews.Contains(browser)}");
    }

#endif

    private static void ClickBrowserAction(BrowserPane pane, string label)
    {
        var button = Descendants(pane.View).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == label);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
    }

    private static async Task WaitForBrowserConditionAsync(Func<bool> condition)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (!condition() && timer.Elapsed < TimeSpan.FromSeconds(8)) await Task.Delay(50);
        if (!condition()) throw new TimeoutException("The browser condition did not become true.");
    }

    private static async Task RunBrowserHistoryAsync(MainWindow window, List<string> values)
    {
        await using var server = new BrowserHistoryServer();
        {
            var root = server.Root;
            var first = root + "/first";
            var second = root + "/second";
            var third = root + "/third";
            var fourth = root + "/fourth";
            var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Browser laboratory"));
            launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
            var browser = window.LiveViews.OfType<BrowserWindow>().Single();
            var pane = browser.LeftPane;
            await WaitForBrowserConditionAsync(() => pane.Status.Text.Contains("Loaded", StringComparison.Ordinal));
            var fixtureAddress = pane.Address.Text == "about:blank";
            pane.Address.Text = first;
            ClickBrowserAction(pane, "Go");
            await WaitForBrowserConditionAsync(() => pane.Browser.Source?.AbsoluteUri == first && pane.Status.Text.Contains("Loaded", StringComparison.Ordinal));
            pane.Address.Text = second;
            ClickBrowserAction(pane, "Go");
            await WaitForBrowserConditionAsync(() => pane.Browser.Source?.AbsoluteUri == second && pane.Status.Text.Contains("Loaded", StringComparison.Ordinal));
            await WaitForBrowserConditionAsync(() => pane.Browser.CanGoBack);
            ClickBrowserAction(pane, "Back");
            await WaitForBrowserConditionAsync(() => pane.Browser.Source?.AbsoluteUri == first && pane.Status.Text.Contains("Loaded", StringComparison.Ordinal));
            var back = pane.Address.Text == first;
            await WaitForBrowserConditionAsync(() => pane.Browser.CanGoForward);
            ClickBrowserAction(pane, "Forward");
            await WaitForBrowserConditionAsync(() => pane.Browser.Source?.AbsoluteUri == second && pane.Status.Text.Contains("Loaded", StringComparison.Ordinal));
            var forward = pane.Address.Text == second;
            _ = pane.Browser.InvokeScript("navigateThird");
            await WaitForBrowserConditionAsync(() => pane.Browser.Source?.AbsoluteUri == third && pane.Status.Text.Contains("Loaded", StringComparison.Ordinal));
            var pageNavigation = pane.Address.Text == third;
            pane.Address.Text = root + "/redirect";
            ClickBrowserAction(pane, "Go");
            await WaitForBrowserConditionAsync(() => pane.Browser.Source?.AbsoluteUri == fourth && pane.Status.Text.Contains("Loaded", StringComparison.Ordinal));
            var redirect = pane.Address.Text == fourth;
            ClickBrowserAction(pane, "Local fixture");
            await WaitForBrowserConditionAsync(() => pane.Status.Text.Contains("Loaded", StringComparison.Ordinal));
            var fixtureReload = pane.Address.Text == "about:blank";
            values.Add($"browser-history-open={ReferenceEquals(browser.Owner, window)}");
            values.Add($"browser-history-contrast={HasReadableText(browser, "Independent views · local DOM counters · retained tabs · WebGL water and sound presets")}");
            values.Add($"browser-history-scenario={fixtureAddress && back && forward && pageNavigation && redirect && fixtureReload}");
            values.Add($"browser-history-detail=fixture:{fixtureAddress} back:{back} forward:{forward} page:{pageNavigation} redirect:{redirect} fixture-reload:{fixtureReload} address:{pane.Address.Text}");
            browser.Close();
            values.Add($"browser-history-close={!window.LiveViews.Contains(browser)}");
        }
    }

    private sealed class BrowserHistoryServer : IAsyncDisposable
    {
        private readonly System.Net.Sockets.TcpListener _listener = new(System.Net.IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _cancellation = new();
        private readonly Task _server;

        public BrowserHistoryServer()
        {
            _listener.Start();
            Root = $"http://127.0.0.1:{((System.Net.IPEndPoint)_listener.LocalEndpoint).Port}";
            _server = ServeBrowserHistoryAsync(_listener, _cancellation.Token);
        }

        public string Root { get; }

        public async ValueTask DisposeAsync()
        {
            _cancellation.Cancel();
            _listener.Stop();
            try { await _server; }
            catch (OperationCanceledException) { }
            catch (System.Net.Sockets.SocketException) when (_cancellation.IsCancellationRequested) { }
            finally
            {
                ((IDisposable)_listener).Dispose();
                _cancellation.Dispose();
            }
        }
    }

    private static async Task ServeBrowserHistoryAsync(System.Net.Sockets.TcpListener listener, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            using var client = await listener.AcceptTcpClientAsync(cancellationToken);
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, leaveOpen: true);
            var request = await reader.ReadLineAsync(cancellationToken);
            string? line;
            do { line = await reader.ReadLineAsync(cancellationToken); }
            while (!string.IsNullOrEmpty(line));
            if (request?.StartsWith("GET /redirect ", StringComparison.Ordinal) == true)
            {
                var redirect = System.Text.Encoding.ASCII.GetBytes("HTTP/1.1 302 Found\r\nLocation: /fourth\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                await stream.WriteAsync(redirect, cancellationToken);
                continue;
            }

            const string body = "<!doctype html><html><head><meta http-equiv=\"X-UA-Compatible\" content=\"IE=edge\"><script>function navigateThird(){window.location.href='/third';return true;}</script></head><body>Local history fixture</body></html>";
            var bytes = System.Text.Encoding.UTF8.GetBytes(body);
            var header = System.Text.Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(header, cancellationToken);
            await stream.WriteAsync(bytes, cancellationToken);
        }
    }

    private static async Task RunBrowserTabsAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Browser laboratory"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var browser = window.LiveViews.OfType<BrowserWindow>().Single();
        var first = browser.BrowserPanes.Single(pane => pane.Browser.Name == "TabBrowser1");
        var second = browser.BrowserPanes.Single(pane => pane.Browser.Name == "TabBrowser2");
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (!first.Status.Text.Contains("Loaded", StringComparison.Ordinal) && timer.Elapsed < TimeSpan.FromSeconds(10)) await Task.Delay(50);
        first.IncrementCounter();
        var firstIncremented = first.Status.Text.EndsWith("= 1", StringComparison.Ordinal);
        browser.BrowserTabs.SelectedIndex = 1;
        timer.Restart();
        while (!second.Status.Text.Contains("Loaded", StringComparison.Ordinal) && timer.Elapsed < TimeSpan.FromSeconds(10)) await Task.Delay(50);
        second.IncrementCounter();
        var secondIncremented = second.Status.Text.EndsWith("= 1", StringComparison.Ordinal);
        browser.BrowserTabs.SelectedIndex = 0;
        first.IncrementCounter();
        var firstRetained = first.Status.Text.EndsWith("= 2", StringComparison.Ordinal);
        browser.BrowserTabs.SelectedIndex = 1;
        second.IncrementCounter();
        var retained = firstRetained && second.Status.Text.EndsWith("= 2", StringComparison.Ordinal);
        values.Add($"browser-tabs-open={ReferenceEquals(browser.Owner, window)}");
        values.Add($"browser-tabs-contrast={HasReadableText(browser, "Independent views · local DOM counters · retained tabs · WebGL water and sound presets")}");
        values.Add($"browser-tabs-scenario={firstIncremented && secondIncremented && retained}");
        values.Add($"browser-tabs-detail=first:{first.Status.Text} second:{second.Status.Text}");
        browser.Close();
        values.Add($"browser-tabs-close={!window.LiveViews.Contains(browser)}");
    }

    private static async Task RunBrowserLiveAsync(MainWindow window, List<string> values, string phase)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Browser laboratory"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var browser = window.LiveViews.OfType<BrowserWindow>().Single();
        var pane = browser.LeftPane;
        await WaitForBrowserConditionAsync(() => pane.Status.Text.Contains("Loaded", StringComparison.Ordinal));
        var water = phase == "browser-live-water";
        ClickBrowserAction(pane, water ? "Water / waves" : "Singing particles");
        var expected = water ? "https://thorium.rocks/media/webgl-water/" : "https://thorium.rocks/media/singing_particles/singing-particles.html";
        await WaitForBrowserConditionAsync(() => pane.Browser.Source?.AbsoluteUri == expected && pane.Status.Text.Contains("Loaded", StringComparison.Ordinal));
        var loaded = pane.Browser.Source?.AbsoluteUri == expected && pane.Status.Text.Contains("Loaded", StringComparison.Ordinal);
        var script = water
            ? "(function(){if(!document.querySelector('canvas')||!window.water||!window.renderer||!window.center||document.getElementById('loading').textContent.trim()!==''||typeof document.onkeydown!=='function')return 'not-ready';var p=paused,g=useSpherePhysics;document.onkeydown({which:32});document.onkeydown({which:71});var ok=paused!==p&&useSpherePhysics!==g;document.onkeydown({which:32});document.onkeydown({which:71});return ok&&paused===p&&useSpherePhysics===g?'ready':'input-failed';})()"
            : "(function(){var c=document.getElementById('mainCanvas');return c&&c.width>0&&c.height>0&&c.getContext('webgl2')?'ready':'not-ready';})()";
        var result = loaded ? Convert.ToString(pane.Browser.InvokeScript("eval", script), CultureInfo.InvariantCulture) : "not-loaded";
        values.Add($"{phase}-open={ReferenceEquals(browser.Owner, window)}");
        values.Add($"{phase}-contrast={HasReadableText(browser, "Independent views · local DOM counters · retained tabs · WebGL water and sound presets")}");
        values.Add($"{phase}-scenario={loaded && result == "ready"}");
        values.Add($"{phase}-detail=loaded:{loaded} result:{result}");
        browser.Close();
        values.Add($"{phase}-close={!window.LiveViews.Contains(browser)}");
    }

    private static async Task RunBrowserLaboratoryAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Browser laboratory"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var browser = window.LiveViews.OfType<BrowserWindow>().Single();
        var left = browser.LeftPane;
        var right = browser.RightPane;
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while ((!left.Status.Text.Contains("Loaded", StringComparison.Ordinal) || !right.Status.Text.Contains("Loaded", StringComparison.Ordinal)) && timer.Elapsed < TimeSpan.FromSeconds(10))
        {
            await Task.Delay(50);
        }

        left.IncrementCounter();
        var leftIncremented = left.Status.Text.EndsWith("= 1", StringComparison.Ordinal);
        right.IncrementCounter();
        var independent = right.Status.Text.EndsWith("= 1", StringComparison.Ordinal) && left.Status.Text.EndsWith("= 1", StringComparison.Ordinal);
        left.IncrementCounter();
        var repeat = left.Status.Text.EndsWith("= 2", StringComparison.Ordinal) && right.Status.Text.EndsWith("= 1", StringComparison.Ordinal);
        left.LoadStreamFixture();
        timer.Restart();
        while (!left.Status.Text.Contains("Loaded", StringComparison.Ordinal) && timer.Elapsed < TimeSpan.FromSeconds(10))
        {
            await Task.Delay(50);
        }

        left.IncrementCounter();
        var stream = left.Status.Text.EndsWith("= 1", StringComparison.Ordinal) && right.Status.Text.EndsWith("= 1", StringComparison.Ordinal);
        var destinations = new List<string>();
        System.Windows.Navigation.NavigatingCancelEventHandler captureDestination = (_, args) =>
        {
            destinations.Add(args.Uri?.AbsoluteUri ?? string.Empty);
            args.Cancel = true;
        };
        left.Browser.Navigating += captureDestination;
        ClickBrowserAction(left, "Water / waves");
        await WaitForBrowserConditionAsync(() => destinations.Count >= 1);
        ClickBrowserAction(left, "Singing particles");
        await WaitForBrowserConditionAsync(() => destinations.Count >= 2);
        ClickBrowserAction(left, "Laser / sound");
        await WaitForBrowserConditionAsync(() => destinations.Count >= 3);
        left.Browser.Navigating -= captureDestination;
        var presetRoutes = destinations.SequenceEqual(new[]
        {
            "https://thorium.rocks/media/webgl-water/",
            "https://thorium.rocks/media/singing_particles/singing-particles.html",
            "https://thorium.rocks/media/lasr/lasr.html",
        });
        left.LoadMediaFixture();
        await WaitForBrowserConditionAsync(() => left.Status.Text.Contains("Loaded", StringComparison.Ordinal));
        var graphicsState = Convert.ToString(left.Browser.InvokeScript("graphicsState"), CultureInfo.InvariantCulture);
        var graphicsBlue = graphicsState == "ready" && Convert.ToBoolean(left.Browser.InvokeScript("graphicsBlue"), CultureInfo.InvariantCulture);
        var mediaAddress = left.Address.Text == "about:blank";
        var toneStart = Convert.ToString(left.Browser.InvokeScript("startTone"), CultureInfo.InvariantCulture);
        if (toneStart == "starting")
        {
            await WaitForBrowserConditionAsync(() => Convert.ToString(left.Browser.InvokeScript("toneState"), CultureInfo.InvariantCulture) != "starting");
        }

        var toneState = Convert.ToString(left.Browser.InvokeScript("toneState"), CultureInfo.InvariantCulture);
        var toneRepeat = Convert.ToString(left.Browser.InvokeScript("startTone"), CultureInfo.InvariantCulture);
        var toneStopped = Convert.ToString(left.Browser.InvokeScript("stopTone"), CultureInfo.InvariantCulture) == "stopped";
#if RPF_PORTABLE
        var mediaFixture = graphicsState == "ready" && graphicsBlue && toneState == "running" && toneRepeat == "running";
#else
        var mediaFixture = (graphicsState == "unavailable" || (graphicsState == "ready" && graphicsBlue)) &&
            ((toneState == "running" && toneRepeat == "running") || toneState == "unavailable");
#endif
        mediaFixture = mediaFixture && mediaAddress && toneStopped;
        values.Add($"browser-laboratory-open={ReferenceEquals(browser.Owner, window)}");
        values.Add($"browser-laboratory-contrast={HasReadableText(browser, "Independent views · local DOM counters · retained tabs · WebGL water and sound presets")}");
        values.Add($"browser-laboratory-scenario={leftIncremented && independent && repeat}");
        values.Add($"browser-laboratory-stream={stream}");
        values.Add($"browser-laboratory-preset-routes={presetRoutes}");
        values.Add($"browser-laboratory-preset-destinations={string.Join(",", destinations)}");
        values.Add($"browser-laboratory-media-fixture={mediaFixture}");
        values.Add($"browser-laboratory-media-detail=graphics:{graphicsState} blue:{graphicsBlue} address:{mediaAddress} " +
            $"tone:{toneState} repeat:{toneRepeat} stopped:{toneStopped} pixel:{left.Browser.InvokeScript("graphicsDiagnostic")}");
        if (graphicsState == "ready") values.Add($"browser-laboratory-media-immediate={left.Browser.InvokeScript("graphicsImmediate")}");
        values.Add($"browser-laboratory-detail=left:{left.Status.Text} right:{right.Status.Text}");
        browser.Close();
        values.Add($"browser-laboratory-close={!window.LiveViews.Contains(browser)}");
    }

    private static void RunBrowserInvalidAddress(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Browser laboratory"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var browser = window.LiveViews.OfType<BrowserWindow>().Single();
        var left = browser.LeftPane;
        var right = browser.RightPane;
        var rightAddress = right.Address.Text;
        var rightStatus = right.Status.Text;
        var presets = Descendants(left.View).OfType<System.Windows.Controls.Button>()
            .Select(button => (button.Content as System.Windows.Controls.TextBlock)?.Text).ToArray();
        left.Address.Text = "not-an-absolute-url";
        var go = Descendants(left.View).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock { Text: "Go" });
        go.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, go));
        var rejected = left.Status.Text == "Invalid address: enter an absolute URL.";
        var isolated = right.Address.Text == rightAddress && right.Status.Text == rightStatus;
        values.Add($"browser-invalid-open={ReferenceEquals(browser.Owner, window)}");
        values.Add($"browser-invalid-contrast={HasReadableText(browser, "Independent views · local DOM counters · retained tabs · WebGL water and sound presets")}");
        values.Add($"browser-invalid-scenario={rejected && isolated}");
        values.Add($"browser-invalid-presets={presets.Contains("Water / waves") && presets.Contains("Singing particles") && presets.Contains("Laser / sound")}");
        values.Add($"browser-invalid-detail=rejected:{rejected} isolated:{isolated} left:{left.Status.Text}");
        browser.Close();
        values.Add($"browser-invalid-close={!window.LiveViews.Contains(browser)}");
    }

    private static async Task RunInteractionBackgroundAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Interaction lab"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var lab = window.LiveViews.OfType<DesktopControlLab.MainWindow>().Single();
        var button = Descendants(lab).OfType<System.Windows.Controls.Button>().Single(item => Equals(item.Content, "Run background updates"));
        var peer = new System.Windows.Automation.Peers.ButtonAutomationPeer(button);
        ((System.Windows.Automation.Provider.IInvokeProvider)peer).Invoke();
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        while (!Descendants(lab).OfType<System.Windows.Controls.TextBlock>().Any(item => item.Text == "Background updates 64/64") && deadline.Elapsed < TimeSpan.FromSeconds(10))
        {
            await Task.Delay(50);
        }

        var texts = Descendants(lab).OfType<System.Windows.Controls.TextBlock>().Select(item => item.Text).ToArray();
        var rows = texts.Where(text => text.StartsWith("Background result ", StringComparison.Ordinal)).ToArray();
        var complete = texts.Contains("Background updates 64/64") && texts.Contains("Actions: 64");
        var bounded = rows.Length == 24 && rows[0] == "Background result 41" && rows[^1] == "Background result 64";
        ((System.Windows.Automation.Provider.IInvokeProvider)peer).Invoke();
        var stop = Descendants(lab).OfType<System.Windows.Controls.Button>().Single(item => Equals(item.Content, "Stop runs"));
        ((System.Windows.Automation.Provider.IInvokeProvider)new System.Windows.Automation.Peers.ButtonAutomationPeer(stop)).Invoke();
        var stoppedText = "Ready. Runs are limited and can be stopped at any time.";
        var stopDeadline = System.Diagnostics.Stopwatch.StartNew();
        while (!Descendants(lab).OfType<System.Windows.Controls.TextBlock>().Any(item => item.Text == stoppedText) && stopDeadline.Elapsed < TimeSpan.FromSeconds(5))
        {
            await Task.Delay(50);
        }

        var stoppedSnapshot = Descendants(lab).OfType<System.Windows.Controls.TextBlock>().Select(item => item.Text).ToArray();
        await Task.Delay(200);
        var stopped = stoppedSnapshot.Contains(stoppedText) && stoppedSnapshot.SequenceEqual(Descendants(lab).OfType<System.Windows.Controls.TextBlock>().Select(item => item.Text));
        values.Add($"interaction-background-open={ReferenceEquals(lab.Owner, window)}");
        values.Add($"interaction-background-contrast={HasReadableText(lab, "Desktop Control Lab")}");
        values.Add($"interaction-background-scenario={complete && bounded}");
        values.Add($"interaction-background-stop={stopped}");
        values.Add($"interaction-background-detail=complete:{complete} bounded:{bounded} rows:{rows.Length} stop:{stopped}");
        lab.Close();
        values.Add($"interaction-background-close={!window.LiveViews.Contains(lab)}");
    }

    private static void RunApplicationLifecycle(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Application lifecycle"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var first = window.LiveViews.OfType<ApplicationLifecycleWindow>().Single();
        values.Add($"application-lifecycle-open={ReferenceEquals(first.Owner, window) && first.IsSubscribed}");
        values.Add($"application-lifecycle-contrast={HasReadableText(first, "Application lifecycle", "Live event log (latest 100 events)")}");
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var second = window.LiveViews.OfType<ApplicationLifecycleWindow>().Single(view => !ReferenceEquals(view, first));
        first.Close();
        var firstCount = first.EventCount;
        values.Add($"application-lifecycle-scenario={!first.IsSubscribed && second.IsSubscribed && ReferenceEquals(second.Owner, window) && !ReferenceEquals(first.Entries, second.Entries) && !window.LiveViews.Contains(first)}");
        second.Close();
        values.Add($"application-lifecycle-close={!second.IsSubscribed && !window.LiveViews.Contains(second) && first.EventCount == firstCount}");
    }

    private static async Task RunInitializationLifecycleAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Initialization lifecycle"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<InitializationWindow>().Single();
        var normal = view.NormalOrder.SequenceEqual(["content", "leaf", "border", "panel", "window"]);
        var compiled = view.Compiled.InitializationOrder.SequenceEqual(["CompiledLeaf", "CompiledPanel", "compiled root", "TemplateLeaf", "TemplateLeaf"]);
        var templates = !ReferenceEquals(view.FirstTemplate, view.SecondTemplate) && view.FirstTemplate.IsInitialized && view.SecondTemplate.IsInitialized;
        values.Add($"initialization-lifecycle-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"initialization-lifecycle-contrast={HasReadableText(view, "Initialization lifecycle", "A C# content tree")}");
        var applicationCurrent = view.ApplicationCurrentStable && view.ApplicationCurrentOwnsMainWindow && view.ApplicationCurrentSharesDispatcher;
        values.Add($"initialization-lifecycle-scenario={normal && compiled && templates && view.CallbacksSawInitialized && view.Compiled.ObservedInitialized && view.LoadedSawInitialized && applicationCurrent}");
        values.Add($"initialization-application-current={applicationCurrent}");
        values.Add($"initialization-lifecycle-detail=normal:{string.Join(",", view.NormalOrder)} compiled:{string.Join(",", view.Compiled.InitializationOrder)} templates:{templates} callbacks:{view.CallbacksSawInitialized}/{view.Compiled.ObservedInitialized} loaded:{view.LoadedSawInitialized}");
        view.Close();
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (!view.CompiledUnloaded && timer.Elapsed < TimeSpan.FromSeconds(3)) await Task.Delay(20);
        values.Add($"initialization-lifecycle-close={!window.LiveViews.Contains(view) && view.ClosedCallbacks == 1 && view.CompiledUnloaded}");
    }

    private static void RunMath3D(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "3D mathematics"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<Math3DWindow>().Single();
        var initial = view.LastResult is { HasInverse: true } result && Math.Abs(result.Point.Y - 5) < 1e-6 && Math.Abs(result.Halfway.Angle - 45) < 1e-6 &&
            Math.Abs(result.PerspectivePoint.X - 0.25) < 1e-6 && result.HomogeneousPoint.W == 8 &&
            Descendants(view).OfType<System.Windows.Controls.TextBlock>().Any(text => text.Text.Contains("Point3D (divided by W)") &&
                text.Text.Contains("Point4D (before division)") && text.Text.Contains("Vector division by a subnormal value overflows: True") &&
                text.Text.Contains("Near-parallel vector angle (degrees): 1.422387E-014"));
        var angle = Descendants(view).OfType<System.Windows.Controls.TextBox>().Single(text => text.Text == "90");
        var pointText = Descendants(view).OfType<System.Windows.Controls.TextBox>().Single(text => text.Text == "1.5,2.5,3.5");
        var convert = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Convert point"));
        var pointOutput = Descendants(view).OfType<System.Windows.Controls.TextBlock>().Single(text => text.Text.StartsWith("French formatted point:"));
        var converted = pointOutput.Text == "French formatted point: 1,5;2,5;3,5";
        pointText.Text = "1,5;2,5;3,5";
        convert.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, convert));
        var pointRejected = pointOutput.Text.StartsWith("Invalid point.");
        pointText.Text = "1.5,2.5,3.5";
        convert.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, convert));
        var pointRecovered = pointOutput.Text == "French formatted point: 1,5;2,5;3,5";
        var boundsX = Descendants(view).OfType<System.Windows.Controls.TextBox>().Single(text => text.Text == "0.5");
        var testBounds = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Test bounds"));
        var boundsOutput = Descendants(view).OfType<System.Windows.Controls.TextBlock>().Single(text => text.Text.StartsWith("Point inside unit cube:"));
        var inside = boundsOutput.Text.Contains("Point inside unit cube: True") && boundsOutput.Text.Contains("Empty bounds contain empty bounds: False") &&
            boundsOutput.Text.Contains("Unbounded X contains positive infinity: True") &&
            boundsOutput.Text.Contains("Union of two width-1 bounds at X=1e16 has width: 0") &&
            boundsOutput.Text.Contains("Empty bounds united with an infinite X point have NaN width: True") &&
            boundsOutput.Text.Contains("Touching bounds retain a negative-zero intersection width: True");
        boundsX.Text = "2";
        testBounds.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, testBounds));
        var outside = boundsOutput.Text.Contains("Point inside unit cube: False");
        boundsX.Text = "invalid";
        testBounds.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, testBounds));
        var boundsRejected = boundsOutput.Text.StartsWith("Enter a finite X coordinate");
        var edgeButton = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run 3D edge cases"));
        var edgeOutput = Descendants(view).OfType<System.Windows.Controls.TextBlock>().Single(text => text.Text.StartsWith("Run the edge cases"));
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        edgeButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, edgeButton));
        string[] cases = ["DefaultMatrix", "DefaultQuaternion", "DefaultQuaternionAxis", "ProjectPoint3D", "ProjectPoint4D", "TinyHasInverse", "TinyInverse", "InfiniteHasInverse", "InfiniteInverse", "EmptyContainsEmpty", "UnboundedContainsInfinity", "LargeFiniteBoundsExcludeOne", "RoundedUnionWidth", "InfinitePointUnionHasNaNWidth", "SubnormalVectorDivisionOverflows", "NearParallelVectorAngle", "IntersectionHasNegativeZeroWidth", "FiniteContainsEmpty", "EmptySizeMutation", "EmptyRectMutation", "NegativeVectorToSize", "FrenchConverter", "FrenchConverterInvariantInput", "InvariantParseUnderFrenchCulture", "IdentityNumericFormatting", "SlerpNonUnit", "SlerpAntipodal", "ZeroQuaternionNormalize", "TinyQuaternionNormalize", "HugeQuaternionNormalize", "TinyQuaternionInverse", "HugeQuaternionInverse", "IdentityQuaternionMultiplyInfinity", "IdentityQuaternionAdditionKeepsNegativeZero", "ConjugatedIdentityMultiplyInfinity", "QuaternionNormalizedInsideTolerance", "QuaternionNormalizedAtTolerance", "Math3DTypesSerializable", "Geometry2DTypesSerializable", "ThicknessLocalizationUnreadable", "ThicknessInvariantText", "ThicknessFrenchAutoRoundTrip", "ThicknessGermanGrouped", "ThicknessBareUnit", "ThicknessHashUsesSides", "ScrollBarRequiredPatternSets", "ControlTypePropertyArraysAreDistinct", "ControlTypeFrenchButton", "ControlTypeEnglishViews", "AutomationIdentifierComparison", "AutomationIdentifierNullComparison", "AutomationProviderZeroHandle", "AutomationProviderInvalidNotification", "AutomationProviderGenericStructure", "CornerRadiusNumericConversion", "CornerRadiusGermanGrouped", "CornerRadiusDescriptor", "RectInflateNaNIsEmpty", "RectTransformRetainsGeneralMatrixPath", "RectReflectionHasNegativeZeroWidth", "ZeroAxisQuaternion", "TinyAxisQuaternion", "HugeAxisQuaternion", "NegativeIdentityAngle", "ZeroQuaternionAngle", "TinyQuaternionAngle", "InfiniteWQuaternionAngle", "NegativeZeroWQuaternionAngle", "NonUnitRotate"];
        var rows = edgeOutput.Text.Split('\n');
        var edgeResults = rows.Length == cases.Length && cases.All(name => rows.Count(row => row.StartsWith(name + ":", StringComparison.Ordinal)) == 1) &&
            rows.Contains("UnboundedContainsInfinity: True") && rows.Contains("InfinitePointUnionHasNaNWidth: True") &&
            rows.Contains("SubnormalVectorDivisionOverflows: True") && rows.Contains("IntersectionHasNegativeZeroWidth: True") &&
            rows.Contains("EmptySizeMutation: System.InvalidOperationException") && rows.Contains("TinyAxisQuaternion: System.InvalidOperationException") &&
            rows.Any(row => row.StartsWith("HugeAxisQuaternion: 0,0,0,", StringComparison.Ordinal)) && rows.Contains("TinyQuaternionAngle: 0") &&
            rows.Contains("InfiniteWQuaternionAngle: 0") && rows.Contains("NegativeZeroWQuaternionAngle: 360") &&
            rows.Contains("TinyQuaternionNormalize: Infinity,NaN,NaN,NaN") && rows.Contains("TinyQuaternionInverse: -Infinity,NaN,NaN,NaN") &&
            rows.Contains("IdentityQuaternionMultiplyInfinity: Infinity,0,0,1") &&
            rows.Contains("IdentityQuaternionAdditionKeepsNegativeZero: True") && rows.Contains("ConjugatedIdentityMultiplyInfinity: Infinity,0,0,1") &&
            rows.Contains("QuaternionNormalizedInsideTolerance: True") && rows.Contains("QuaternionNormalizedAtTolerance: False") &&
            rows.Contains("Math3DTypesSerializable: True") &&
            rows.Contains("Geometry2DTypesSerializable: True") &&
            rows.Contains("ThicknessLocalizationUnreadable: True") &&
            rows.Contains("ThicknessInvariantText: Auto,1.5,2,3") &&
            rows.Contains("ThicknessFrenchAutoRoundTrip: Auto;1,5;2;3") &&
            rows.Contains("ThicknessGermanGrouped: 1234.5,2,3,4") &&
            rows.Contains("ThicknessBareUnit: 0,0,0,0") &&
            rows.Contains("ThicknessHashUsesSides: True") &&
            rows.Contains("ScrollBarRequiredPatternSets: 0") &&
            rows.Contains("ControlTypePropertyArraysAreDistinct: True") &&
            rows.Contains("ControlTypeFrenchButton: bouton") &&
            rows.Contains("ControlTypeEnglishViews: list view|tree view|tree view item") &&
            rows.Contains("AutomationIdentifierComparison: True") &&
            rows.Contains("AutomationIdentifierNullComparison: System.ArgumentNullException") &&
            rows.Contains("AutomationProviderZeroHandle: System.ArgumentException") &&
            rows.Contains("AutomationProviderInvalidNotification: System.ArgumentException") &&
            rows.Contains("AutomationProviderGenericStructure: True") &&
            rows.Contains("CornerRadiusNumericConversion: 2,2,2,2") &&
            rows.Contains("CornerRadiusGermanGrouped: 1234.5,2,3,4") &&
            rows.Contains("CornerRadiusDescriptor: 1,2,3,4") &&
            rows.Contains("RectInflateNaNIsEmpty: True") &&
            rows.Contains("RectTransformRetainsGeneralMatrixPath: True") && rows.Contains("RectReflectionHasNegativeZeroWidth: True") &&
            ReferenceEquals(culture, System.Globalization.CultureInfo.CurrentCulture);
        var firstReport = edgeOutput.Text;
        edgeButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, edgeButton));
        edgeResults &= edgeOutput.Text == firstReport;
        var calculate = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Calculate"));
        angle.Text = "0";
        calculate.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, calculate));
        var updated = view.LastResult is { } zero && Math.Abs(zero.Halfway.Angle) < 1e-6;
        angle.Text = "not a number";
        calculate.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, calculate));
        var rejected = view.LastResult is null;
        values.Add($"math-3d-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"math-3d-contrast={HasReadableText(view, "3D mathematics")}");
        values.Add($"math-3d-scenario={initial && updated && rejected && converted && pointRejected && pointRecovered && inside && outside && boundsRejected && edgeResults}");
        view.Close();
        values.Add($"math-3d-close={!window.LiveViews.Contains(view)}");
    }

    private static void RunRuntimeXaml(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Runtime XAML"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var runtimeWindow = window.LiveViews.OfType<RuntimeXamlSample.MainWindow>().Single();
        var status = (System.Windows.Controls.TextBlock)runtimeWindow.FindName("StatusText");
        values.Add($"runtime-xaml-open={ReferenceEquals(runtimeWindow.Owner, window) && status.Text.Contains("Source round trip: PASS", StringComparison.Ordinal)}");
        var repeat = Descendants(runtimeWindow).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Round trip again"));
        repeat.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, repeat));
        values.Add($"runtime-xaml-repeat={status.Text.Contains("Repeated round trip: PASS", StringComparison.Ordinal)}");
        var actions = Descendants(runtimeWindow).OfType<System.Windows.Controls.Primitives.ButtonBase>().Where(button => Equals(button.Content, "Runtime routed event")).ToArray();
        foreach (var action in actions) action.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, action));
        values.Add($"runtime-xaml-event={actions.Length == 2 && status.Text.Contains("Activations: 2", StringComparison.Ordinal)}");
        var reload = Descendants(runtimeWindow).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Reload source"));
        reload.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, reload));
        values.Add($"runtime-xaml-reload={status.Text.Contains("Source round trip: PASS", StringComparison.Ordinal)}");
        runtimeWindow.Close();
        values.Add($"runtime-xaml-close={!window.LiveViews.Contains(runtimeWindow)}");
    }

    private static void RunProgressFeedback(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Progress feedback"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var progressWindow = window.LiveViews.Single(view => view.Content is ProgressFeedbackCard.ProgressFeedbackView);
        var view = (ProgressFeedbackCard.ProgressFeedbackView)progressWindow.Content;
        var progress = (System.Windows.Controls.ProgressBar)view.FindName("Feedback");
        var description = (System.Windows.Controls.TextBlock)view.FindName("FeedbackDescription");
        var initial = progress.IsIndeterminate && description.Text.StartsWith("Unknown duration", StringComparison.Ordinal);
        var actual = Descendants(view).OfType<System.Windows.Controls.Button>().Single(button => Equals(button.Content, "Use actual value"));
        actual.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, actual));
        var determinate = !progress.IsIndeterminate && progress.Value == 75 && description.Text == "Known duration: actual value 75%";
        var continuous = Descendants(view).OfType<System.Windows.Controls.Button>().Single(button => Equals(button.Content, "Show continuous feedback"));
        continuous.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, continuous));
        var restored = progress.IsIndeterminate && progress.Value == 75 && description.Text.StartsWith("Unknown duration", StringComparison.Ordinal);
        var fixedTrack = Descendants(view).OfType<System.Windows.Controls.ProgressBar>().Single(item => !ReferenceEquals(item, progress));
        values.Add($"progress-feedback-open={ReferenceEquals(progressWindow.Owner, window)}");
        values.Add($"progress-feedback-contrast={HasReadableText(progressWindow, "Reusable progress feedback", "Known duration: an actual range value")}");
        values.Add($"progress-feedback-scenario={initial && determinate && restored && !fixedTrack.IsIndeterminate && fixedTrack.Value == 75}");
        values.Add($"progress-feedback-detail=initial:{initial} determinate:{determinate} continuous:{restored} fixed:{fixedTrack.Value}");
        progressWindow.Close();
        values.Add($"progress-feedback-close={!window.LiveViews.Contains(progressWindow)}");
    }

    private static void RunCatalogPolicy(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Control catalog"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var catalogWindow = window.LiveViews.OfType<ControlCatalogWindow>().Single();
        catalogWindow.UpdateLayout();
        var catalog = (OperationsDashboard.Controls.ControlCatalog)catalogWindow.FindName("Catalog");
        var all = (System.Windows.Controls.RadioButton)catalog.FindName("CatalogAllAssets");
        var alarms = (System.Windows.Controls.RadioButton)catalog.FindName("CatalogAlarmAssets");
        var toggle = (System.Windows.Controls.Primitives.ToggleButton)catalog.FindName("CatalogToggleButton");
        var model = window.ViewModel;
        bool State(bool alarmsOnly) => model.AlarmsOnly == alarmsOnly && toggle.IsChecked == alarmsOnly && alarms.IsChecked == alarmsOnly && all.IsChecked == !alarmsOnly;
        var initial = State(false);
        toggle.IsChecked = true;
        var toggledOn = State(true);
        toggle.IsChecked = false;
        var toggledOff = State(false);
        alarms.IsChecked = true;
        var radioOn = State(true);
        all.IsChecked = true;
        var radioOff = State(false);
        model.AlarmsOnly = true;
        var modelOn = State(true);
        model.AlarmsOnly = false;
        var modelOff = State(false);
        values.Add($"catalog-policy-open={ReferenceEquals(catalogWindow.Owner, window)}");
        values.Add($"catalog-policy-contrast={HasLightText(catalogWindow, "WPF CONTROL CATALOG · incremental coverage")}");
        values.Add($"catalog-policy-scenario={initial && toggledOn && toggledOff && radioOn && radioOff && modelOn && modelOff}");
        values.Add($"catalog-policy-detail=initial:{initial} toggle-on:{toggledOn} toggle-off:{toggledOff} radio-on:{radioOn} radio-off:{radioOff} model-on:{modelOn} model-off:{modelOff}");
        catalogWindow.Close();
        values.Add($"catalog-policy-close={!window.LiveViews.Contains(catalogWindow)}");
    }

    private static void RunLayoutControls(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Layout lab"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var lab = window.LiveViews.OfType<LayoutControlsWindow>().Single();
        lab.UpdateLayout();
        var controls = Descendants(lab).OfType<System.Windows.Controls.Primitives.ButtonBase>().ToArray();
        void Click(string caption)
        {
            var button = controls.Single(item => Equals(item.Content, caption));
            button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
            lab.UpdateLayout();
        }

        var probe = Descendants(lab).OfType<RPF.Samples.LayoutControlLab.LayoutProbeControl>().Single();
        var initial = probe.DesiredSize == new System.Windows.Size(20, 10) && probe.MeasureCalls > 0 && probe.ArrangeCalls > 0;
        Click("Toggle content size");
        var expanded = probe.DesiredSize == new System.Windows.Size(90, 50);
        Click("Toggle content size");
        var restored = probe.DesiredSize == new System.Windows.Size(20, 10);
        var first = Descendants(lab).OfType<RPF.Samples.LayoutControlLab.IContentLayoutProbe>().Single();
        var seen = new HashSet<RPF.Samples.LayoutControlLab.IContentLayoutProbe> { first };
        var callbacks = first.MeasureCalls > 0 && first.ArrangeCalls > 0;
        for (var index = 0; index < 10; index++)
        {
            Click("Next content layout mode");
            var scene = Descendants(lab).OfType<RPF.Samples.LayoutControlLab.IContentLayoutProbe>().Single();
            seen.Add(scene);
            callbacks &= scene.MeasureCalls > 0 && scene.ArrangeCalls > 0;
        }

        var returned = ReferenceEquals(first, Descendants(lab).OfType<RPF.Samples.LayoutControlLab.IContentLayoutProbe>().Single());
#if RPF_PORTABLE
        var template = Descendants(lab).OfType<RPF.Samples.LayoutControlLab.TemplateProbeControl>().Single();
        var templateValid = template.FactoryCalls == 1 && template.ApplicationCalls == 1 && template.MeasureCalls > 0 && template.ArrangeCalls > 0 &&
            template.Child.RenderSize == new System.Windows.Size(20, 10);
        values.Add($"layout-controls-template-detail=factory:{template.FactoryCalls} applied:{template.ApplicationCalls} measure:{template.MeasureCalls} arrange:{template.ArrangeCalls} child:{template.Child.RenderSize}");
#else
        var templateValid = Descendants(lab).OfType<System.Windows.Controls.TextBlock>().Any(item => item.Text == "RPF template factory is a portable extension.");
#endif
        values.Add($"layout-controls-open={ReferenceEquals(lab.Owner, window)}");
        values.Add($"layout-controls-contrast={HasReadableText(lab, "The red control returns its own size from the canonical WPF overrides.")}");
        values.Add($"layout-controls-template={templateValid}");
        values.Add($"layout-controls-scenario={initial && expanded && restored && seen.Count == 10 && callbacks && returned}");
        values.Add($"layout-controls-detail=initial:{initial} expanded:{expanded} restored:{restored} modes:{seen.Count} callbacks:{callbacks} returned:{returned}");
        lab.Close();
        values.Add($"layout-controls-close={!window.LiveViews.Contains(lab)}");
    }

    private static void RunAssetHierarchy(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Asset hierarchy"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var hierarchy = window.LiveViews.OfType<AssetHierarchyWindow>().Single();
        hierarchy.UpdateLayout();
        var run = Descendants(hierarchy).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => button.Content is System.Windows.Controls.TextBlock { Text: "Run expand / select / remove" });
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var result = hierarchy.LastScenarioResult ?? throw new InvalidOperationException("Hierarchy scenario did not run.");
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var repeat = Equals(result, hierarchy.LastScenarioResult);
        var passed = result.SiteExpanded && result.LineExpanded && result.SensorSelected && result.SensorRemoved && result.RemainingSensors == 1 && result.DetailBeforeRemoval.Contains("Temperature", StringComparison.Ordinal) && repeat;
        values.Add($"asset-hierarchy-open={ReferenceEquals(hierarchy.Owner, window)}");
        values.Add($"asset-hierarchy-contrast={HasReadableText(hierarchy, "Asset hierarchy")}");
        values.Add($"asset-hierarchy-scenario={passed}");
        values.Add($"asset-hierarchy-state=site:{result.SiteExpanded} line:{result.LineExpanded} selected:{result.SensorSelected} removed:{result.SensorRemoved} remaining:{result.RemainingSensors} repeat:{repeat} before:{result.DetailBeforeRemoval}");
        values.Add($"asset-hierarchy-detail=selection:{result.SelectionAfterRemoval ?? "none"} detail:{result.DetailAfterRemoval}");
        var reset = Descendants(hierarchy).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => button.Content is System.Windows.Controls.TextBlock { Text: "Reset hierarchy" });
        var add = Descendants(hierarchy).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => button.Content is System.Windows.Controls.TextBlock { Text: "Add pressure sensor" });
        var remove = Descendants(hierarchy).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => button.Content is System.Windows.Controls.TextBlock { Text: "Remove selected sensor" });
        reset.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, reset));
        add.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, add));
        var added = hierarchy.LineItem.Items.Count == 3 && hierarchy.SiteItem.IsExpanded && hierarchy.LineItem.IsExpanded &&
            ReferenceEquals(hierarchy.AssetTree.SelectedItem, hierarchy.PressureSensorItem) && hierarchy.SelectedAssetDetail.Contains("4.2 bar", StringComparison.Ordinal);
        add.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, add));
        var duplicatePrevented = hierarchy.LineItem.Items.Count == 3;
        remove.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, remove));
        var removed = !hierarchy.LineItem.Items.Contains(hierarchy.PressureSensorItem) && hierarchy.LineItem.Items.Count == 2;
        add.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, add));
        var readded = hierarchy.LineItem.Items.Contains(hierarchy.PressureSensorItem) && ReferenceEquals(hierarchy.AssetTree.SelectedItem, hierarchy.PressureSensorItem);
        reset.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, reset));
        var resetRemoved = !hierarchy.LineItem.Items.Contains(hierarchy.PressureSensorItem) && hierarchy.LineItem.Items.Count == 2 && !hierarchy.SiteItem.IsExpanded;
        values.Add($"asset-hierarchy-pressure={added && duplicatePrevented && removed && readded && resetRemoved}");
        values.Add($"asset-hierarchy-pressure-detail=added:{added} duplicate-prevented:{duplicatePrevented} removed:{removed} readded:{readded} reset:{resetRemoved}");
        values.Add($"asset-hierarchy-summary={ExerciseHierarchySummary(hierarchy, add, reset)}");
        hierarchy.Close();
        values.Add($"asset-hierarchy-close={!window.LiveViews.Contains(hierarchy)}");
    }

    private static bool ExerciseHierarchySummary(AssetHierarchyWindow hierarchy, System.Windows.Controls.Primitives.ButtonBase add, System.Windows.Controls.Primitives.ButtonBase reset)
    {
        bool DetailContains(string expected) => hierarchy.SelectedAssetDetail.Contains(expected, StringComparison.Ordinal);
        hierarchy.SiteItem.IsSelected = true;
        var initial = DetailContains("2 monitored sensors");
        add.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, add));
        hierarchy.SiteItem.IsSelected = true;
        var added = DetailContains("3 monitored sensors");
        hierarchy.LineItem.Items.Remove(hierarchy.PressureSensorItem);
        var removed = DetailContains("2 monitored sensors");
        hierarchy.LineItem.Items.Remove(hierarchy.TemperatureSensorItem);
        var singular = DetailContains("1 monitored sensor.");
        hierarchy.LineItem.Items.Clear();
        var empty = DetailContains("0 monitored sensors.");
        reset.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, reset));
        hierarchy.SiteItem.IsSelected = true;
        var restored = DetailContains("2 monitored sensors");
        Mark($"hierarchy summary: initial={initial} added={added} removed={removed} singular={singular} empty={empty} reset={restored}");
        return initial && added && removed && singular && empty && restored;
    }

    private static async Task RunKeyboardNavigationAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Keyboard navigation"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var keyboard = window.LiveViews.OfType<KeyboardFocusSample.MainWindow>().Single();
        await Task.Yield();
        keyboard.UpdateLayout();
        var run = Descendants(keyboard).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run full parity scenario"));
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var receipt = ((System.Windows.Controls.TextBlock)keyboard.FindName("FullScenarioStatus")).Text;
        values.Add($"keyboard-navigation-open={ReferenceEquals(keyboard.Owner, window)}");
        values.Add($"keyboard-navigation-contrast={HasLightText(keyboard, "Advanced keyboard navigation compatibility")}");
        values.Add($"keyboard-navigation-scenario={receipt.Contains("scenario: PASS", StringComparison.Ordinal)}");
        values.Add($"keyboard-navigation-detail={receipt}");
        keyboard.Close();
        values.Add($"keyboard-navigation-close={!window.LiveViews.Contains(keyboard)}");
    }

    private static void RunStyleResources(MainWindow window, List<string> values)
    {
        var catalogWindow = new ControlCatalogWindow { Owner = window, DataContext = window.ViewModel };
        catalogWindow.Show();
        catalogWindow.UpdateLayout();
        var catalog = (OperationsDashboard.Controls.ControlCatalog)catalogWindow.FindName("Catalog");
        var direct = (System.Windows.Controls.Border)catalog.FindName("CatalogDecoratorFrame");
        var styled = (System.Windows.Controls.Border)catalog.FindName("CatalogStyledThemePreview");
        var typed = (System.Windows.Controls.Border)catalog.FindName("CatalogTypedThemePreview");
        var directTyped = (System.Windows.Controls.Border)catalog.FindName("CatalogDirectTypedPreview");
        var change = (System.Windows.Controls.Primitives.ButtonBase)catalog.FindName("CatalogThemeButton");
        var label = (System.Windows.Controls.Label)catalog.FindName("CatalogLabel");
        var original = catalog.Theme.Accent;
        var initial = ReferenceEquals(direct.BorderBrush, original) && ReferenceEquals(styled.BorderBrush, original) && ReferenceEquals(styled.Background, catalog.Theme.Surface) && ReferenceEquals(typed.BorderBrush, catalog.Theme.TypedAccent) && ReferenceEquals(directTyped.BorderBrush, catalog.Theme.TypedAccent);
        change.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, change));
        var updated = !ReferenceEquals(original, catalog.Theme.Accent) && ReferenceEquals(direct.BorderBrush, catalog.Theme.Accent) && ReferenceEquals(styled.BorderBrush, catalog.Theme.Accent) && ReferenceEquals(typed.BorderBrush, catalog.Theme.TypedAccent) && ReferenceEquals(directTyped.BorderBrush, catalog.Theme.TypedAccent);
        change.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, change));
        var restored = catalog.Theme.Accent.Color == original.Color && ReferenceEquals(styled.BorderBrush, catalog.Theme.Accent) && ReferenceEquals(typed.BorderBrush, catalog.Theme.TypedAccent) && ReferenceEquals(directTyped.BorderBrush, catalog.Theme.TypedAccent);
        values.Add($"style-resources-open={ReferenceEquals(catalogWindow.Owner, window)}");
        values.Add($"style-resources-contrast={HasLightText(catalogWindow, "Style setter follows the shift accent") && label.Foreground is System.Windows.Media.SolidColorBrush textBrush && textBrush.Color.R > 160 && textBrush.Color.G > 160 && textBrush.Color.B > 160}");
        values.Add($"style-resources-scenario={initial && updated && restored}");
        values.Add($"style-resources-detail=initial:{initial} updated:{updated} restored:{restored}");
        catalogWindow.Close();
        values.Add($"style-resources-close={!catalogWindow.IsVisible}");
    }

    private static async Task RunViewportPickingAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Media and 3D lab"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var lab = window.LiveViews.OfType<DesktopControlLab.MediaViewportLabWindow>().Single();
        await lab.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        lab.UpdateLayout();
        var buttons = Descendants(lab).OfType<System.Windows.Controls.Primitives.ButtonBase>().ToArray();
        void Click(string caption)
        {
            var button = buttons.Single(item => Equals(item.Content, caption));
            button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        }

        values.Add($"viewport-picking-open={ReferenceEquals(lab.Owner, window)}");
        values.Add($"viewport-picking-layout={lab.SceneViewport.ActualWidth > 0 && lab.SceneViewport.ActualHeight > 0}");
        var initialWidth = lab.SceneViewport.ActualWidth;
        var initialPerspective = lab.SceneViewport.Camera is System.Windows.Media.Media3D.PerspectiveCamera;
        Click("Pick viewport center");
        values.Add($"viewport-picking-perspective-observation={lab.LastScenarioObservation}");
        Click("Perspective / orthographic");
        Click("Change viewport layout");
        lab.UpdateLayout();
        values.Add($"viewport-picking-projection={initialPerspective && lab.SceneViewport.Camera is System.Windows.Media.Media3D.OrthographicCamera}");
        values.Add($"viewport-picking-resize={lab.SceneViewport.ActualWidth > 0 && lab.SceneViewport.ActualWidth != initialWidth}");
        Click("Pick viewport center");
        values.Add($"viewport-picking-orthographic-observation={lab.LastScenarioObservation}");
        lab.SceneViewport.Children.Clear();
        Click("Pick viewport center");
        values.Add($"viewport-picking-empty-observation={lab.LastScenarioObservation}");
        values.Add($"viewport-picking-empty={lab.LastScenarioObservation == "Center pick: no triangle result."}");
        lab.Close();
        values.Add($"viewport-picking-close={!window.LiveViews.Contains(lab)}");
        var closedRejected = false;
        try
        {
            lab.PickViewportCenter();
        }
        catch (InvalidOperationException)
        {
            closedRejected = true;
        }
        values.Add($"viewport-picking-closed-rejected={closedRejected}");
    }

    private static async Task RunInspectionGalleryAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Inspection gallery"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var gallery = window.LiveViews.OfType<InspectionGalleryWindow>().Single();
        var toggle = Descendants(gallery).OfType<System.Windows.Controls.CheckBox>().Single(item => Equals(item.Tag, "GalleryGrayscale"));
        var crop = Descendants(gallery).OfType<System.Windows.Controls.CheckBox>().Single(item => Equals(item.Tag, "GalleryCrop"));
        var image = Descendants(gallery).OfType<System.Windows.Controls.Image>().Single();
        var next = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Next image");
        var original = (System.Windows.Media.Imaging.BitmapSource)image.Source!;
        var colorPixels = new byte[original.PixelWidth * original.PixelHeight * 4];
        original.CopyPixels(colorPixels, original.PixelWidth * 4, 0);
        toggle.IsChecked = true;
        var firstGray = (System.Windows.Media.Imaging.BitmapSource)image.Source!;
        var firstPixels = new byte[firstGray.PixelWidth * firstGray.PixelHeight];
        firstGray.CopyPixels(firstPixels, firstGray.PixelWidth, 0);
        crop.IsChecked = true;
        var cropped = (System.Windows.Media.Imaging.BitmapSource)image.Source!;
        var cropMatches = MatchesGalleryCrop(cropped, firstGray, firstPixels);
        next.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, next));
        var nextCropped = (System.Windows.Media.Imaging.BitmapSource)image.Source!;
        crop.IsChecked = false;
        var secondGray = (System.Windows.Media.Imaging.BitmapSource)image.Source!;
        var secondPixels = new byte[secondGray.PixelWidth * secondGray.PixelHeight];
        secondGray.CopyPixels(secondPixels, secondGray.PixelWidth, 0);
        cropMatches &= MatchesGalleryCrop(nextCropped, secondGray, secondPixels);
        var converted = firstGray.Format == System.Windows.Media.PixelFormats.Gray8 && secondGray.Format == System.Windows.Media.PixelFormats.Gray8 &&
            firstGray.PixelWidth == original.PixelWidth && firstGray.PixelHeight == original.PixelHeight &&
            secondPixels[0] == byte.MaxValue && !firstPixels.SequenceEqual(secondPixels);
        next.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, next));
        next.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, next));
        toggle.IsChecked = false;
        var restored = (System.Windows.Media.Imaging.BitmapSource)image.Source!;
        var restoredPixels = new byte[restored.PixelWidth * restored.PixelHeight * 4];
        restored.CopyPixels(restoredPixels, restored.PixelWidth * 4, 0);
        var restoredColor = restored.Format == System.Windows.Media.PixelFormats.Bgra32 && restored.PixelWidth == original.PixelWidth && restored.PixelHeight == original.PixelHeight && colorPixels.SequenceEqual(restoredPixels);
        values.Add($"inspection-gallery-open={ReferenceEquals(gallery.Owner, window)}");
        values.Add($"inspection-gallery-contrast={HasReadableText(gallery, "Inspection gallery · deterministic sample imagery")}");
        values.Add($"inspection-gallery-scenario={converted && restoredColor && cropMatches}");
        values.Add($"inspection-gallery-crop={cropMatches}");
        values.Add($"inspection-gallery-sizing={await ExerciseGallerySizingAsync(gallery, image, crop)}");
        var profile = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile example");
        profile.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, profile));
        var profileSource = image.Source as System.Windows.Media.Imaging.ColorConvertedBitmap;
        var profileFormat = profileSource?.Source as System.Windows.Media.Imaging.FormatConvertedBitmap;
        values.Add($"inspection-gallery-profile={profileFormat?.Source is System.Windows.Media.Imaging.BitmapFrame && profileSource?.PixelWidth == 320}");
        values.Add($"inspection-gallery-profile-clr={ExerciseClrProfile(gallery, image, profileSource)}");
        values.Add($"inspection-gallery-profile-resource={ExerciseResourceProfile(gallery, image, profileSource)}");
        values.Add($"inspection-gallery-profile-static={ExerciseStaticProfile(gallery, image, profileSource)}");
        values.AddRange(ExerciseContentProfiles(gallery, image));
        var decodedButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Decoded bitmap");
        decodedButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, decodedButton));
        var decodedBitmap = image.Source as System.Windows.Media.Imaging.BitmapImage;
        values.Add($"inspection-gallery-decoded-bitmap={decodedBitmap?.PixelWidth == 80 && decodedBitmap.PixelHeight == 45 && ProfileBrushRenders(new System.Windows.Media.ImageBrush(decodedBitmap))}");
        values.Add($"inspection-gallery-resource-bitmap={ExerciseImageResources(gallery, image)}");
        var brushButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile (brush)");
        brushButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, brushButton));
        var swatch = Descendants(gallery).OfType<System.Windows.Controls.Border>().Single(border => Equals(border.Tag, "GalleryProfileSwatch"));
        var brush = swatch.Background as System.Windows.Media.ImageBrush;
        var brushSource = brush?.ImageSource as System.Windows.Media.Imaging.ColorConvertedBitmap;
        values.Add($"inspection-gallery-profile-brush={brushSource?.Source is System.Windows.Media.Imaging.FormatConvertedBitmap && brushSource.PixelWidth == 320}");
        values.Add($"inspection-gallery-profile-brush-rendered={ProfileBrushRenders(brush)}");
        values.Add($"inspection-gallery-scoped-brush={ExerciseScopedProfileBrush(gallery, swatch)}");
        values.Add($"inspection-gallery-scoped-image-brush={ExerciseScopedImageBrush(gallery, swatch)}");
        values.Add($"inspection-gallery-named-static-brush={ExerciseNamedStaticBrush(gallery, swatch)}");
        var originalBrushButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Original image (brush)");
        originalBrushButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, originalBrushButton));
        var originalBrush = swatch.Background as System.Windows.Media.ImageBrush;
        var originalFrame = originalBrush?.ImageSource as System.Windows.Media.Imaging.BitmapFrame;
        values.Add($"inspection-gallery-original-brush={originalFrame?.PixelWidth == 320 && ProfileBrushRenders(originalBrush)}");
        var sharedButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Shared image (brush)");
        sharedButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, sharedButton));
        var sharedBrush = swatch.Background as System.Windows.Media.ImageBrush;
        var resourceProfile = new InspectionProfile();
        values.Add($"inspection-gallery-shared-brush={sharedBrush?.ImageSource is System.Windows.Media.Imaging.BitmapImage bitmap && bitmap.PixelWidth == 80 && bitmap.PixelHeight == 45 &&
            bitmap.DecodePixelWidth == 80 && bitmap.DecodePixelHeight == 45 &&
            bitmap.UriSource is { IsAbsoluteUri: false, OriginalString: "Assets/profile-gradient.bmp" } &&
            ReferenceEquals(resourceProfile.SharedImageBrush.ImageSource, resourceProfile.Resources["SharedImage"]) && ProfileBrushRenders(sharedBrush)}");
        var nativeButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Native image (brush)");
        nativeButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, nativeButton));
        var nativeBrush = swatch.Background as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-native-brush={nativeBrush?.ImageSource is System.Windows.Media.Imaging.BitmapImage native && native.PixelWidth == 320 &&
            native.CacheOption == System.Windows.Media.Imaging.BitmapCacheOption.OnLoad && native.CreateOptions == System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat &&
            native.Format == System.Windows.Media.PixelFormats.Bgr24 && ProfileBrushRenders(nativeBrush)}");
        var nestedButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Nested image (brush)");
        nestedButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, nestedButton));
        var nestedBrush = swatch.Background as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-nested-brush={nestedBrush?.ImageSource is System.Windows.Media.Imaging.BitmapImage nested && nested.PixelWidth == 80 && nested.PixelHeight == 45 &&
            nested.Rotation == System.Windows.Media.Imaging.Rotation.Rotate180 && ProfileBrushRenders(nestedBrush) && BitmapRotationMatches(sharedBrush, nested)}");
        var croppedButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Cropped image (brush)");
        croppedButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, croppedButton));
        var croppedBrush = swatch.Background as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-cropped-brush={croppedBrush?.ImageSource is System.Windows.Media.Imaging.BitmapImage croppedSource && croppedSource.PixelWidth == 80 && croppedSource.PixelHeight == 45 &&
            croppedSource.SourceRect == new System.Windows.Int32Rect(80, 45, 160, 90) && ProfileBrushRenders(croppedBrush) && BitmapCropMatches(sharedBrush, croppedSource)}");
        var tiledButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile (tiled)");
        tiledButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, tiledButton));
        var tiledBrush = swatch.Background as System.Windows.Media.ImageBrush;
        var tiledSource = tiledBrush?.ImageSource as System.Windows.Media.Imaging.ColorConvertedBitmap;
        values.Add($"inspection-gallery-tiled-brush={tiledSource?.PixelWidth == 320 && tiledBrush?.TileMode == System.Windows.Media.TileMode.Tile && ProfileBrushRenders(tiledBrush, tiled: true)}");
        var inlineButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile (inline)");
        inlineButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, inlineButton));
        var inlineBrush = swatch.Background as System.Windows.Media.ImageBrush;
        var inlineSource = inlineBrush?.ImageSource as System.Windows.Media.Imaging.ColorConvertedBitmap;
        values.Add($"inspection-gallery-inline-brush={inlineSource?.PixelWidth == 320 && ProfileBrushRenders(inlineBrush)}");
        inlineButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, inlineButton));
        var inlinePanel = swatch.Background as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-inline-panel={inlinePanel?.ImageSource is System.Windows.Media.Imaging.ColorConvertedBitmap && ProfileBrushRenders(inlinePanel)}");
        inlineButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, inlineButton));
        var inlineControl = swatch.Background as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-inline-control={inlineControl?.ImageSource is System.Windows.Media.Imaging.ColorConvertedBitmap && ProfileBrushRenders(inlineControl)}");
        inlineButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, inlineButton));
        var inlineControlBorder = swatch.Background as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-inline-control-border={inlineControlBorder?.ImageSource is System.Windows.Media.Imaging.BitmapImage && ProfileBrushRenders(inlineControlBorder) &&
            ReferenceEquals(resourceProfile.InlineControlBorderBrush.ImageSource, resourceProfile.Resources["NativeImage"])}");
        inlineButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, inlineButton));
        var inlineCanvas = swatch.Background as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-inline-canvas={inlineCanvas?.ImageSource is System.Windows.Media.Imaging.ColorConvertedBitmap && ProfileBrushRenders(inlineCanvas)}");
        inlineButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, inlineButton));
        var inlineCheckBox = swatch.Background as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-inline-checkbox={inlineCheckBox?.ImageSource is System.Windows.Media.Imaging.ColorConvertedBitmap && ProfileBrushRenders(inlineCheckBox)}");
        inlineButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, inlineButton));
        var inlineCheckBoxBorder = swatch.Background as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-inline-checkbox-border={inlineCheckBoxBorder?.ImageSource is System.Windows.Media.Imaging.BitmapFrame && ProfileBrushRenders(inlineCheckBoxBorder)}");
        var profileText = Descendants(gallery).OfType<System.Windows.Controls.TextBlock>().Single(text => Equals(text.Tag, "GalleryProfileText"));
        inlineButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, inlineButton));
        var inlineText = profileText.Foreground as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-inline-text-foreground={inlineText?.ImageSource is System.Windows.Media.Imaging.ColorConvertedBitmap && ProfileBrushRenders(inlineText)}");
        values.Add($"inspection-gallery-inline-text-pixels={TextImageBrushRenders(inlineText)}");
        inlineButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, inlineButton));
        var inlineForeground = profileText.Foreground as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-inline-control-foreground={inlineForeground?.ImageSource is System.Windows.Media.Imaging.BitmapFrame && ProfileBrushRenders(inlineForeground)}");
        inlineButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, inlineButton));
        var inlineTextBackground = profileText.Background as System.Windows.Media.ImageBrush;
        values.Add($"inspection-gallery-inline-text-background={inlineTextBackground?.ImageSource is System.Windows.Media.Imaging.BitmapImage nestedBackground &&
            nestedBackground.PixelWidth == 80 && ProfileBrushRenders(inlineTextBackground)}");
        values.Add($"inspection-gallery-bound-brush={ExerciseBoundBrush(gallery, swatch, resource: false)}");
        values.Add($"inspection-gallery-bound-resource-brush={ExerciseBoundBrush(gallery, swatch, resource: true)}");
        values.Add($"inspection-gallery-qualified-bound-brush={ExerciseQualifiedBoundBrush(gallery, swatch)}");
        values.Add($"inspection-gallery-dynamic-brush={ExerciseDynamicBrush(gallery, swatch, resource: false)}");
        values.Add($"inspection-gallery-dynamic-resource-brush={ExerciseDynamicBrush(gallery, swatch, resource: true)}");
        values.Add($"inspection-gallery-dynamic-opacity-brush={ExerciseDynamicOpacityBrush(gallery, swatch, objectForm: false)}");
        values.Add($"inspection-gallery-dynamic-opacity-object={ExerciseDynamicOpacityBrush(gallery, swatch, objectForm: true)}");
        values.Add($"inspection-gallery-static-opacity-brush={ExerciseStaticOpacityBrush(gallery, swatch)}");
        values.Add($"inspection-gallery-static-opacity-object={ExerciseStaticOpacityObject(gallery, swatch)}");
        values.Add($"inspection-gallery-literal-opacity-brush={ExerciseLiteralOpacityBrush(gallery, swatch)}");
        values.Add($"inspection-gallery-bound-opacity-brush={ExerciseBoundOpacityBrush(gallery, swatch, objectBinding: false)}");
        values.Add($"inspection-gallery-bound-opacity-object={ExerciseBoundOpacityBrush(gallery, swatch, objectBinding: true)}");
        values.Add($"inspection-gallery-bound-validation={ExerciseBoundValidation(gallery, swatch)}");
        var selfButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Self-bound image");
        selfButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, selfButton));
        var selfNative = image.Source as System.Windows.Media.Imaging.BitmapSource;
        selfButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, selfButton));
        var selfPreview = image.Source as System.Windows.Media.Imaging.BitmapSource;
        values.Add($"inspection-gallery-self-bound={selfNative?.PixelWidth == 320 && selfPreview?.PixelWidth == 80 && ProfileBrushRenders(new System.Windows.Media.ImageBrush(selfPreview))}");
        var templateButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile (template)");
        templateButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, templateButton));
        var templateSwatch = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => Equals(button.Tag, "GalleryTemplateSwatch"));
        values.AddRange(ExerciseTemplateProfiles(templateSwatch));
        values.Add($"inspection-gallery-dynamic-template-brush={ExerciseDynamicTemplateBrush(gallery, templateSwatch)}");
        values.Add($"inspection-gallery-deferred-decoder={ExerciseDeferredDecoder(gallery, image, original)}");
        values.Add($"inspection-gallery-png-metadata={ExercisePngMetadataEdit(gallery, image, original)}");
        AddMetadataResults(gallery, image, values);
        values.Add($"inspection-gallery-embedded-profile={ExerciseEmbeddedProfile(gallery, image)}");
        values.Add($"inspection-gallery-detail=converted:{converted} restored:{restoredColor} crop:{cropMatches}");
        gallery.Close();
        values.Add($"inspection-gallery-close={!window.LiveViews.Contains(gallery)}");
    }

    private static void AddMetadataResults(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, List<string> values)
    {
        values.Add($"inspection-gallery-jpeg-metadata={ExerciseExifMetadataEdit(gallery, image, tiff: false)}");
        values.Add($"inspection-gallery-tiff-metadata={ExerciseExifMetadataEdit(gallery, image, tiff: true)}");
        values.Add($"inspection-gallery-gif-metadata={ExerciseGifMetadataEdit(gallery, image)}");
        values.Add($"inspection-gallery-grayscale-tiff={ExerciseGrayscaleTiff(gallery, image, alpha: false)}");
        values.Add($"inspection-gallery-grayscale-alpha-tiff={ExerciseGrayscaleTiff(gallery, image, alpha: true)}");
        values.Add($"inspection-gallery-inverted-grayscale-tiff={ExerciseInvertedGrayscaleTiff(gallery, image)}");
        values.Add($"inspection-gallery-planar-tiff={ExercisePlanarTiff(gallery, image, alpha: false)}");
        values.Add($"inspection-gallery-planar-alpha-tiff={ExercisePlanarTiff(gallery, image, alpha: true)}");
        values.Add($"inspection-gallery-planar-gray-tiff={ExercisePlanarGrayscaleTiff(gallery, image)}");
        values.Add($"inspection-gallery-packbits-tiff={ExercisePackBitsTiff(gallery, image)}");
        values.Add($"inspection-gallery-packbits-alpha-tiff={ExercisePackBitsAlphaTiff(gallery, image)}");
        values.Add($"inspection-gallery-packbits-planar-tiff={ExercisePackBitsPlanarTiff(gallery, image)}");
        values.Add($"inspection-gallery-predicted-tiff={ExercisePredictedTiff(gallery, image)}");
        values.Add($"inspection-gallery-deflate-tiff={ExerciseDeflateTiff(gallery, image, legacy: false)}");
        values.Add($"inspection-gallery-legacy-deflate-tiff={ExerciseDeflateTiff(gallery, image, legacy: true)}");
        values.Add($"inspection-gallery-lzw-tiff={ExerciseLzwTiff(gallery, image, rgba: false)}");
        values.Add($"inspection-gallery-lzw-rgba-tiff={ExerciseLzwTiff(gallery, image, rgba: true)}");
        values.Add($"inspection-gallery-palette-tiff={ExercisePaletteTiff(gallery, image, packed: false)}");
        values.Add($"inspection-gallery-packed-palette-tiff={ExercisePaletteTiff(gallery, image, packed: true)}");
        values.Add($"inspection-gallery-low-order-palette-tiff={ExerciseLowOrderPaletteTiff(gallery, image)}");
        values.Add($"inspection-gallery-low-order-grayscale-tiff={ExerciseLowOrderGrayscaleTiff(gallery, image)}");
    }

    private static bool ExerciseLowOrderGrayscaleTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Low-order grayscale TIFF");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != 128 || frame.PixelHeight != 64) return false;
        byte[] pixels = new byte[128 * 64 * 4];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 128 * 4, 0);
        return pixels.AsSpan(0, 12).SequenceEqual(Convert.FromHexString("000000FF494949FF929292FF")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExerciseLowOrderPaletteTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Low-order palette TIFF");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != 17 || frame.PixelHeight != 19) return false;
        byte[] pixels = new byte[17 * 19 * 4];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 17 * 4, 0);
        return pixels.AsSpan(0, 12).SequenceEqual(Convert.FromHexString("55FF00FF44EE11FF77DD22FF")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExercisePaletteTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, bool packed)
    {
        string label = packed ? "Packed palette TIFF" : "Palette TIFF";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == label);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        int width = packed ? 17 : 64;
        int height = packed ? 19 : 32;
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != width || frame.PixelHeight != height) return false;
        byte[] pixels = new byte[width * height * 4];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, width * 4, 0);
        return pixels.AsSpan(0, 12).SequenceEqual(Convert.FromHexString(packed ? "55FF00FF44EE11FF77DD22FF" : "000000FF1F4901FF3E9202FF")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExerciseLzwTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, bool rgba)
    {
        string label = rgba ? "LZW RGBA TIFF" : "LZW TIFF";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == label);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        int width = rgba ? 64 : 128;
        int height = rgba ? 32 : 64;
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != width || frame.PixelHeight != height) return false;
        byte[] pixels = new byte[width * height * 4];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, width * 4, 0);
        return pixels.AsSpan(0, 12).SequenceEqual(Convert.FromHexString(rgba ? "1709007F5E2E118CA5532299" : "000000FF494949FF929292FF")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExerciseDeflateTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, bool legacy)
    {
        string label = legacy ? "Legacy Deflate TIFF" : "Deflate TIFF";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == label);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != 2 || frame.PixelHeight != 2) return false;
        byte[] pixels = new byte[16];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 8, 0);
        return pixels.SequenceEqual(Convert.FromHexString("000000FF404040FF808080FFFFFFFFFF")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExercisePredictedTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Predicted TIFF");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != 2 || frame.PixelHeight != 2) return false;
        byte[] pixels = new byte[16];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 8, 0);
        byte[] expected = Convert.FromHexString("0000FFFF00FF00FFFF0000FF102040FF");
#if RPF_PORTABLE
        bool matches = pixels.SequenceEqual(expected);
#else
        // The Windows codec decodes some predicted channels one step higher.
        bool matches = pixels.Zip(expected).All(static pair => Math.Abs(pair.First - pair.Second) <= 1);
#endif
        return matches && ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExercisePackBitsPlanarTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "PackBits planar TIFF");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != 2 || frame.PixelHeight != 2) return false;
        byte[] pixels = new byte[16];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 8, 0);
        return pixels.SequenceEqual(Convert.FromHexString("0000FFFF00FF00FFFF0000FF102040FF")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExercisePackBitsAlphaTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "PackBits RGBA TIFF");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != 2 || frame.PixelHeight != 2) return false;
        byte[] pixels = new byte[16];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 8, 0);
        return pixels.SequenceEqual(Convert.FromHexString("0000FF8000FF00FFFF000040102040FF")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExercisePackBitsTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "PackBits TIFF");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != 2 || frame.PixelHeight != 2) return false;
        byte[] pixels = new byte[16];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 8, 0);
        return pixels.SequenceEqual(Convert.FromHexString("000000FF000000FF404040FFFFFFFFFF")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExercisePlanarGrayscaleTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Planar grayscale TIFF");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != 2 || frame.PixelHeight != 2) return false;
        byte[] pixels = new byte[16];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 8, 0);
        return pixels.SequenceEqual(Convert.FromHexString("FFFFFF80BFBFBFFF7F7F7F4000000000")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExercisePlanarTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, bool alpha)
    {
        string label = alpha ? "Planar RGBA TIFF" : "Planar RGB TIFF";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == label);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != 2 || frame.PixelHeight != 2) return false;
        byte[] pixels = new byte[16];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 8, 0);
        return pixels.SequenceEqual(Convert.FromHexString(alpha ? "0000FF8000FF00FFFF00004010204000" : "0000FFFF00FF00FFFF0000FF102040FF")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExerciseInvertedGrayscaleTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Inverted grayscale TIFF");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != 2 || frame.PixelHeight != 2) return false;
        byte[] pixels = new byte[16];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 8, 0);
        return pixels.SequenceEqual(Convert.FromHexString("FFFFFFFFBFBFBFFF7F7F7FFF000000FF")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExerciseGrayscaleTiff(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, bool alpha)
    {
        string label = alpha ? "Grayscale TIFF with alpha" : "Grayscale TIFF";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == label);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapSource frame || frame.PixelWidth != 2 || frame.PixelHeight != 2) return false;
        byte[] pixels = new byte[16];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 8, 0);
        return pixels.SequenceEqual(Convert.FromHexString(alpha ? "00000080404040FF80808080FFFFFF40" : "000000FF404040FF808080FFFFFFFFFF")) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame));
    }

    private static bool ExerciseGifMetadataEdit(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Edit GIF timing");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapFrame frame || frame.Metadata is not System.Windows.Media.Imaging.BitmapMetadata metadata ||
            !Equals(metadata.GetQuery("/grctlext/Delay"), (ushort)20)) return false;
        return frame.PixelWidth == 480 && frame.PixelHeight == 270 && ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame)) &&
            Descendants(gallery).OfType<System.Windows.Controls.TextBlock>().Any(text => text.Text == "GIF timing · 100 ms → 200 ms in place");
    }

    private static bool ExerciseExifMetadataEdit(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, bool tiff)
    {
        string format = tiff ? "TIFF" : "JPEG";
        string query = tiff ? "/ifd/{ushort=271}" : "/app1/ifd/{ushort=271}";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == $"Edit {format} metadata");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapFrame frame || frame.Metadata is not System.Windows.Media.Imaging.BitmapMetadata metadata ||
            !Equals(metadata.GetQuery(query), "Nexus01")) return false;
        return frame.PixelWidth == 480 && frame.PixelHeight == 270 && ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame)) &&
            Descendants(gallery).OfType<System.Windows.Controls.TextBlock>().Any(text => text.Text == $"{format} metadata · Contoso → Nexus01 in place");
    }

    private static bool ExerciseEmbeddedProfile(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Embedded color profile");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapFrame frame || frame.ColorContexts is not { Count: 1 } contexts ||
            contexts[0].ProfileUri is not null || frame.PixelWidth != 320 || frame.PixelHeight != 180) return false;
        using var profile = contexts[0].OpenProfileStream();
        using var copy = new System.IO.MemoryStream();
        profile.CopyTo(copy);
        byte[] expected = System.IO.File.ReadAllBytes(System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "sRGB-v2-nano.icc"));
        return copy.ToArray().SequenceEqual(expected) && ProfileBrushRenders(new System.Windows.Media.ImageBrush(frame)) &&
            Descendants(gallery).OfType<System.Windows.Controls.TextBlock>().Any(text => text.Text == $"Embedded profile · 1 context, {expected.Length} bytes");
    }

    private static bool ExercisePngMetadataEdit(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, System.Windows.Media.Imaging.BitmapSource expected)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Edit PNG metadata");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.BitmapFrame frame || frame.Metadata is not System.Windows.Media.Imaging.BitmapMetadata metadata ||
            !Equals(metadata.GetQuery("/tEXt/{str=Title}"), "Checked")) return false;
        return Descendants(gallery).OfType<System.Windows.Controls.TextBlock>().Any(text => text.Text == "PNG metadata · Pending → Checked in place") &&
            GalleryPixelsMatch(frame, expected);
    }

    private static bool ExerciseDeferredDecoder(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, System.Windows.Media.Imaging.BitmapSource expected)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Deferred PNG");
        var before = image.Source;
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        bool pending = ReferenceEquals(before, image.Source) && Descendants(gallery).OfType<System.Windows.Controls.TextBlock>()
            .Any(text => text.Text == "Deferred decode · PNG ready; press again to display");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        return pending && image.Source is System.Windows.Media.Imaging.BitmapFrame frame && GalleryPixelsMatch(frame, expected);
    }

    private static bool GalleryPixelsMatch(System.Windows.Media.Imaging.BitmapSource frame, System.Windows.Media.Imaging.BitmapSource expected)
    {
        if (frame.PixelWidth != expected.PixelWidth || frame.PixelHeight != expected.PixelHeight) return false;
        int stride = expected.PixelWidth * 4;
        var expectedPixels = new byte[stride * expected.PixelHeight];
        var actualPixels = new byte[expectedPixels.Length];
        expected.CopyPixels(expectedPixels, stride, 0);
        new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(actualPixels, stride, 0);
        return expectedPixels.SequenceEqual(actualPixels);
    }

    private static bool ExerciseScopedProfileBrush(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile (scopes)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var local = swatch.Background as System.Windows.Media.ImageBrush;
        var localSource = local?.ImageSource as System.Windows.Media.Imaging.ColorConvertedBitmap;
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var parent = swatch.Background as System.Windows.Media.ImageBrush;
        var parentSource = parent?.ImageSource as System.Windows.Media.Imaging.ColorConvertedBitmap;
        return localSource?.SourceColorContext?.ProfileUri.OriginalString.Contains("AdobeCompat-v2.icc", StringComparison.Ordinal) == true &&
            parentSource?.SourceColorContext?.ProfileUri.OriginalString.Contains("sRGB-v2-nano.icc", StringComparison.Ordinal) == true &&
            ProfileBrushRenders(local) && ProfileBrushRenders(parent);
    }

    private static bool ExerciseScopedImageBrush(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Image brush (scopes)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var local = swatch.Background as System.Windows.Media.ImageBrush;
        bool localRenders = local?.ImageSource is System.Windows.Media.Imaging.BitmapImage bitmap && bitmap.PixelWidth == 160 && ProfileBrushRenders(local);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var parent = swatch.Background as System.Windows.Media.ImageBrush;
        return localRenders && parent?.ImageSource is System.Windows.Media.Imaging.BitmapImage image && image.PixelWidth == 80 && ProfileBrushRenders(parent);
    }

    private static bool ExerciseNamedStaticBrush(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Named resource (brush)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var brush = swatch.Background as System.Windows.Media.ImageBrush;
        var profile = new InspectionProfile();
        return brush?.ImageSource is System.Windows.Media.Imaging.BitmapImage bitmap && bitmap.PixelWidth == 320 && ProfileBrushRenders(brush) &&
            ReferenceEquals(profile.NamedStaticBrush.ImageSource, profile.Resources["NativeImage"]);
    }

    private static string[] ExerciseContentProfiles(InspectionGalleryWindow gallery, System.Windows.Controls.Image image) =>
    [
        $"inspection-gallery-profile-content={ExerciseContentProfile(gallery, image, checkbox: false)}",
        $"inspection-gallery-profile-checkbox={ExerciseContentProfile(gallery, image, checkbox: true)}",
        $"inspection-gallery-profile-header={ExerciseHeaderProfile(gallery, image)}",
        $"inspection-gallery-profile-custom={ExerciseCustomProfile(gallery, image)}",
        $"inspection-gallery-profile-bitmap-property={ExerciseTypedProfile(gallery, image, converted: false)}",
        $"inspection-gallery-profile-converted-property={ExerciseTypedProfile(gallery, image, converted: true)}",
        $"inspection-gallery-profile-fallback={ExerciseFallbackProfile(gallery, image)}",
        $"inspection-gallery-profile-signed-component={ExerciseSignedProfile(gallery, image, "Color profile (signed component)")}",
        $"inspection-gallery-profile-semicolon-resource={ExerciseSignedProfile(gallery, image, "Color profile (semicolon resource)")}",
        $"inspection-gallery-profile-escaped-resource={ExerciseSignedProfile(gallery, image, "Color profile (escaped resource)")}",
    ];

    private static bool ExerciseSignedProfile(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, string label)
    {
        const int Width = 2;
        const int Stride = 8;
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == label);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        if (image.Source is not System.Windows.Media.Imaging.ColorConvertedBitmap converted || converted.PixelWidth != Width) return false;
        var pixels = new byte[Stride];
        converted.Source.CopyPixels(pixels, Stride, 0);
        return Convert.ToHexString(pixels) == "0000FFFF0000FFFF";
    }

    private static bool ExerciseFallbackProfile(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile (fallback)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var profile = new InspectionProfile();
        var fallback = profile.CreateFallbackImage();
        if (image.Source is not System.Windows.Media.Imaging.FormatConvertedBitmap displayed || displayed.PixelWidth != 320 ||
            fallback.FallbackObject is not System.Windows.Media.Imaging.FormatConvertedBitmap ||
            fallback.FallbackImage is not System.Windows.Media.Imaging.FormatConvertedBitmap ||
            fallback.FallbackBitmap is not System.Windows.Media.Imaging.FormatConvertedBitmap ||
            !ProfileBrushRenders(new System.Windows.Media.ImageBrush(displayed))) return false;
        try
        {
            _ = profile.IncompatibleFallbackTemplate.LoadContent();
            return false;
        }
        catch (System.Windows.Markup.XamlParseException error) when (error.InnerException is ArgumentException)
        {
            return true;
        }
    }

    private static bool ExerciseTypedProfile(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, bool converted)
    {
        string label = converted ? "Color profile (converted property)" : "Color profile (bitmap property)";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == label);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        return image.Source is System.Windows.Media.Imaging.ColorConvertedBitmap profile && profile.PixelWidth == 320 && ProfileBrushRenders(new System.Windows.Media.ImageBrush(profile));
    }

    private static bool ExerciseCustomProfile(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile (custom)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        return image.Source is System.Windows.Media.Imaging.ColorConvertedBitmap profile && profile.PixelWidth == 320 && ProfileBrushRenders(new System.Windows.Media.ImageBrush(profile));
    }

    private static bool ExerciseHeaderProfile(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile (header)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        return image.Source is System.Windows.Media.Imaging.ColorConvertedBitmap profile && profile.PixelWidth == 320 && ProfileBrushRenders(new System.Windows.Media.ImageBrush(profile));
    }

    private static bool ExerciseContentProfile(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, bool checkbox)
    {
        string label = checkbox ? "Color profile (checkbox)" : "Color profile (content)";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == label);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        return image.Source is System.Windows.Media.Imaging.ColorConvertedBitmap profile && profile.PixelWidth == 320 && ProfileBrushRenders(new System.Windows.Media.ImageBrush(profile));
    }

    private static bool ExerciseStaticProfile(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, System.Windows.Media.Imaging.ColorConvertedBitmap? original)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile (static)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var source = image.Source as System.Windows.Media.Imaging.ColorConvertedBitmap;
        return source?.Source is System.Windows.Media.Imaging.FormatConvertedBitmap && source.PixelWidth == 320 && !ReferenceEquals(original, source) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(source));
    }

    private static bool ExerciseClrProfile(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, System.Windows.Media.Imaging.ColorConvertedBitmap? original)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile (CLR XAML)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var source = image.Source as System.Windows.Media.Imaging.ColorConvertedBitmap;
        var format = source?.Source as System.Windows.Media.Imaging.FormatConvertedBitmap;
        return format?.Source is System.Windows.Media.Imaging.BitmapFrame && source?.PixelWidth == 320 && !ReferenceEquals(original, source) &&
            ProfileBrushRenders(new System.Windows.Media.ImageBrush(source));
    }

    private static bool ExerciseResourceProfile(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, System.Windows.Media.Imaging.ColorConvertedBitmap? original)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Color profile (resource)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var source = image.Source as System.Windows.Media.Imaging.ColorConvertedBitmap;
        return source?.Source is System.Windows.Media.Imaging.FormatConvertedBitmap && source.PixelWidth == 320 && !ReferenceEquals(original, source);
    }

    private static bool ExerciseImageResources(InspectionGalleryWindow gallery, System.Windows.Controls.Image image)
    {
        var resourceButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Resource bitmap");
        resourceButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, resourceButton));
        var staticBitmap = image.Source as System.Windows.Media.Imaging.BitmapImage;
        var dynamicButton = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Dynamic bitmap");
        dynamicButton.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, dynamicButton));
        var dynamicBitmap = image.Source as System.Windows.Media.Imaging.BitmapImage;
        var imageResources = new InspectionProfile();
        var originalResource = imageResources.StaticBitmap;
        var staticBrush = imageResources.SharedImageBrush;
        bool initiallyShared = ReferenceEquals(originalResource, imageResources.DynamicBitmap);
        imageResources.UseNativeSharedImage();
        return staticBitmap?.PixelWidth == 80 && dynamicBitmap?.PixelWidth == 320 && initiallyShared &&
            ReferenceEquals(imageResources.StaticBitmap, originalResource) && ReferenceEquals(staticBrush.ImageSource, originalResource) &&
            ReferenceEquals(imageResources.DynamicBitmap, imageResources.Resources["NativeImage"]);
    }

    private static bool ExerciseBoundBrush(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch, bool resource)
    {
        string caption = resource ? "Bound resource (brush)" : "Bound image (brush)";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == caption);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var brush = swatch.Background as System.Windows.Media.ImageBrush;
        var native = brush?.ImageSource as System.Windows.Media.Imaging.BitmapImage;
        bool first = native?.PixelWidth == 320 && ProfileBrushRenders(brush);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var decoded = (swatch.Background as System.Windows.Media.ImageBrush)?.ImageSource as System.Windows.Media.Imaging.BitmapImage;
        var profile = new InspectionProfile();
        var converter = (InspectionImageConverter)profile.Resources["ImageConverter"];
        var example = resource ? profile.BoundResourceBrush : profile.BoundImageBrush;
        var binding = System.Windows.Data.BindingOperations.GetBinding(example, System.Windows.Media.ImageBrush.ImageSourceProperty);
        var rule = binding?.ValidationRules.OfType<InspectionImageRule>().SingleOrDefault();
        int previousValidations = rule?.Calls ?? 0;
        int previousCalls = converter.Calls;

        // Microsoft WPF activates the binding of a profile outside a window only when the dispatcher runs its binding work.
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(static () => { }, System.Windows.Threading.DispatcherPriority.DataBind);
        profile.SetBoundImage(native: true);
        return first && ReferenceEquals(brush, swatch.Background) && decoded?.PixelWidth == 80 && !ReferenceEquals(native, decoded) &&
            ReferenceEquals(binding?.Converter, converter) && converter.Calls > previousCalls && rule?.Calls > previousValidations;
    }

    private static bool ExerciseQualifiedBoundBrush(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Bound qualified (brush)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var brush = swatch.Background as System.Windows.Media.ImageBrush;
        var native = brush?.ImageSource as System.Windows.Media.Imaging.BitmapImage;
        bool first = native?.PixelWidth == 320 && ProfileBrushRenders(brush);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var decoded = (swatch.Background as System.Windows.Media.ImageBrush)?.ImageSource as System.Windows.Media.Imaging.BitmapImage;
        return first && ReferenceEquals(brush, swatch.Background) && decoded?.PixelWidth == 80 && ProfileBrushRenders(brush);
    }

    private static bool ExerciseDynamicBrush(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch, bool resource)
    {
        string caption = resource ? "Dynamic resource (brush)" : "Dynamic image (brush)";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == caption);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var brush = swatch.Background as System.Windows.Media.ImageBrush;
        var native = brush?.ImageSource as System.Windows.Media.Imaging.BitmapImage;
        bool firstRender = ProfileVisualRenders(swatch);
        bool first = native?.PixelWidth == 320 && firstRender;
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var decoded = brush?.ImageSource as System.Windows.Media.Imaging.BitmapImage;
        return first && ReferenceEquals(brush, swatch.Background) && decoded?.PixelWidth == 80 && !ReferenceEquals(native, decoded) &&
            ProfileVisualRenders(swatch);
    }

    private static bool ExerciseDynamicOpacityBrush(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch, bool objectForm)
    {
        string caption = objectForm ? "Dynamic opacity (object)" : "Dynamic opacity (brush)";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == caption);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var brush = swatch.Background as System.Windows.Media.ImageBrush;
        if (brush is null || Math.Abs(brush.Opacity - 0.35) > 0.001) return false;
        byte dim = SampleBorderAlpha(swatch);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        byte full = SampleBorderAlpha(swatch);
        return ReferenceEquals(brush, swatch.Background) && Math.Abs(brush.Opacity - 1.0) < 0.001 && dim is > 60 and < 120 && full > 240;
    }

    private static bool ExerciseStaticOpacityBrush(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Static opacity (brush)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var keyed = swatch.Background as System.Windows.Media.ImageBrush;
        bool first = keyed is not null && Math.Abs(keyed.Opacity - 0.5) < 0.001 && SampleBorderAlpha(swatch) is > 110 and < 145;
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var inline = swatch.Background as System.Windows.Media.ImageBrush;
        var profile = new InspectionProfile();
        profile.Resources["StaticBrushOpacity"] = 0.8;
        return first && inline is not null && Math.Abs(inline.Opacity - 0.5) < 0.001 && SampleBorderAlpha(swatch) is > 110 and < 145 &&
            Math.Abs(profile.StaticOpacityBrush.Opacity - 0.5) < 0.001 && Math.Abs(profile.InlineStaticOpacityBrush.Opacity - 0.5) < 0.001;
    }

    private static bool ExerciseStaticOpacityObject(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Static opacity (object)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var brush = swatch.Background as System.Windows.Media.ImageBrush;
        var profile = new InspectionProfile();
        profile.Resources["StaticBrushOpacity"] = 0.8;
        return brush is not null && Math.Abs(brush.Opacity - 0.5) < 0.001 && SampleBorderAlpha(swatch) is > 110 and < 145 &&
            Math.Abs(profile.StaticOpacityObjectBrush.Opacity - 0.5) < 0.001;
    }

    private static bool ExerciseLiteralOpacityBrush(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Literal opacity (brush)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var literal = swatch.Background as System.Windows.Media.ImageBrush;
        bool first = literal is not null && Math.Abs(literal.Opacity - 0.5) < 0.001 && SampleBorderAlpha(swatch) is > 110 and < 145;
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var value = swatch.Background as System.Windows.Media.ImageBrush;
        return first && value is not null && Math.Abs(value.Opacity - 0.35) < 0.001 && SampleBorderAlpha(swatch) is > 60 and < 120;
    }

    private static bool ExerciseBoundOpacityBrush(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch, bool objectBinding)
    {
        string caption = objectBinding ? "Bound opacity (object)" : "Bound opacity (brush)";
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == caption);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var brush = swatch.Background as System.Windows.Media.ImageBrush;
        if (brush is null || Math.Abs(brush.Opacity - 0.35) > 0.001) return false;
        byte dim = SampleBorderAlpha(swatch);
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        byte full = SampleBorderAlpha(swatch);
        var binding = System.Windows.Data.BindingOperations.GetBinding(brush, System.Windows.Media.Brush.OpacityProperty);
        return binding is not null && ReferenceEquals(brush, swatch.Background) && Math.Abs(brush.Opacity - 1.0) < 0.001 && dim is > 60 and < 120 && full > 240;
    }

    private static byte SampleBorderAlpha(System.Windows.Controls.Border target)
    {
        const int width = 80;
        const int height = 32;
        target.Measure(new System.Windows.Size(width, height));
        target.Arrange(new System.Windows.Rect(0, 0, width, height));
        target.UpdateLayout();
#if RPF_PORTABLE
        using var image = new SkiaSharp.SKBitmap(width, height);
        using var canvas = new SkiaSharp.SKCanvas(image);
        canvas.Clear(SkiaSharp.SKColors.Transparent);
        new RPF.Wpf.Skia.SkiaVisualRenderer().Render(target, canvas);
        return image.GetPixel(width / 2, height / 2).Alpha;
#else
        var image = new System.Windows.Media.Imaging.RenderTargetBitmap(width, height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        image.Render(target);
        var pixels = new byte[width * height * 4];
        image.CopyPixels(pixels, width * 4, 0);
        return pixels[(((height / 2) * width) + (width / 2)) * 4 + 3];
#endif
    }

    private static bool ExerciseBoundValidation(InspectionGalleryWindow gallery, System.Windows.Controls.Border swatch)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Validate bound image");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var brush = swatch.Background as System.Windows.Media.ImageBrush;
        bool rejected = brush is not null && System.Windows.Controls.Validation.GetHasError(brush) &&
            System.Windows.Controls.Validation.GetErrors(brush).Any(error => Equals(error.ErrorContent, "Image exceeds the preview size."));
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        return rejected && ReferenceEquals(brush, swatch.Background) && brush is not null && !System.Windows.Controls.Validation.GetHasError(brush);
    }

    private static bool ExerciseDynamicTemplateBrush(InspectionGalleryWindow gallery, System.Windows.Controls.Button owner)
    {
        var button = Descendants(gallery).OfType<System.Windows.Controls.Button>().Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == "Dynamic image (template)");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var border = owner.Template?.FindName("DynamicTemplateSurface", owner) as System.Windows.Controls.Border;
        if (border?.Background is not System.Windows.Media.ImageBrush brush || brush.ImageSource is not System.Windows.Media.Imaging.BitmapImage native ||
            native.PixelWidth != 320 || !ProfileVisualRenders(border)) return false;
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        var decoded = brush.ImageSource as System.Windows.Media.Imaging.BitmapImage;
        bool updated = ReferenceEquals(border.Background, brush) && decoded?.PixelWidth == 80 && !ReferenceEquals(native, decoded) && ProfileVisualRenders(border);
        border.Background = System.Windows.Media.Brushes.Red;
        bool overridden = ReferenceEquals(border.Background, System.Windows.Media.Brushes.Red);
        border.ClearValue(System.Windows.Controls.Border.BackgroundProperty);
        return updated && overridden && ReferenceEquals(border.Background, brush) && ReferenceEquals(brush.ImageSource, decoded);
    }

    private static string[] ExerciseTemplateProfiles(System.Windows.Controls.Button owner) =>
    [
        $"inspection-gallery-template-brush={TemplateBrushHasPrecedence(owner)}",
        $"inspection-gallery-template-custom={TemplateCustomImagesHavePrecedence(owner)}",
    ];

    private static bool TemplateCustomImagesHavePrecedence(System.Windows.Controls.Button owner)
    {
        var literal = owner.Template?.FindName("TemplateCustomLiteral", owner) as InspectionImageReceiver;
        var resource = owner.Template?.FindName("TemplateCustomResource", owner) as InspectionImageReceiver;
        if (literal?.TemplatePicture is not System.Windows.Media.Imaging.ColorConvertedBitmap first ||
            resource?.TemplatePicture is not System.Windows.Media.Imaging.ColorConvertedBitmap second || !IsTemplateProfileImage(first) || !IsTemplateProfileImage(second)) return false;
        literal.TemplatePicture = null;
        resource.TemplatePicture = null;
        bool overridden = literal.TemplatePicture is null && resource.TemplatePicture is null;
        literal.ClearValue(InspectionImageReceiver.TemplatePictureProperty);
        resource.ClearValue(InspectionImageReceiver.TemplatePictureProperty);
        return overridden && ReferenceEquals(literal.TemplatePicture, first) && ReferenceEquals(resource.TemplatePicture, second);
    }

    private static bool IsTemplateProfileImage(System.Windows.Media.Imaging.ColorConvertedBitmap image) =>
        image.PixelWidth == 320 && ProfileBrushRenders(new System.Windows.Media.ImageBrush(image));

    private static bool TemplateBrushHasPrecedence(System.Windows.Controls.Button button)
    {
        _ = button.ApplyTemplate();
        var border = button.Template?.FindName("TemplateBrushSurface", button) as System.Windows.Controls.Border;
        if (border?.Background is not System.Windows.Media.ImageBrush background || border.BorderBrush is not System.Windows.Media.ImageBrush outline ||
            background.ImageSource is not System.Windows.Media.Imaging.ColorConvertedBitmap converted || converted.PixelWidth != 320 ||
            outline.ImageSource is not System.Windows.Media.Imaging.BitmapFrame || !ProfileBrushRenders(background)) return false;
        border.Background = System.Windows.Media.Brushes.Red;
        border.BorderBrush = System.Windows.Media.Brushes.Blue;
        var overridden = ReferenceEquals(border.Background, System.Windows.Media.Brushes.Red) && ReferenceEquals(border.BorderBrush, System.Windows.Media.Brushes.Blue);
        border.ClearValue(System.Windows.Controls.Border.BackgroundProperty);
        border.ClearValue(System.Windows.Controls.Border.BorderBrushProperty);
        return overridden && ReferenceEquals(border.Background, background) && ReferenceEquals(border.BorderBrush, outline) &&
            TemplateBaseBrushesHavePrecedence(button);
    }

    private static bool TemplateBaseBrushesHavePrecedence(System.Windows.Controls.Button owner)
    {
        var panel = owner.Template?.FindName("TemplatePanel", owner) as System.Windows.Controls.Grid;
        var control = owner.Template?.FindName("TemplateControl", owner) as System.Windows.Controls.Button;
        var staticImage = owner.Template?.FindName("TemplateStaticImage", owner) as System.Windows.Controls.Image;
        if (panel?.Background is not System.Windows.Media.ImageBrush panelBrush || control?.Background is not System.Windows.Media.ImageBrush controlBrush ||
            control.BorderBrush is not System.Windows.Media.ImageBrush borderBrush ||
            panelBrush.ImageSource is not System.Windows.Media.Imaging.ColorConvertedBitmap ||
            controlBrush.ImageSource is not System.Windows.Media.Imaging.ColorConvertedBitmap ||
            borderBrush.ImageSource is not System.Windows.Media.Imaging.BitmapImage || !ReferenceEquals(borderBrush.ImageSource, staticImage?.Source)) return false;
        panel.Background = System.Windows.Media.Brushes.Green;
        control.Background = System.Windows.Media.Brushes.Red;
        control.BorderBrush = System.Windows.Media.Brushes.Blue;
        var overridden = ReferenceEquals(panel.Background, System.Windows.Media.Brushes.Green) &&
            ReferenceEquals(control.Background, System.Windows.Media.Brushes.Red) && ReferenceEquals(control.BorderBrush, System.Windows.Media.Brushes.Blue);
        panel.ClearValue(System.Windows.Controls.Panel.BackgroundProperty);
        control.ClearValue(System.Windows.Controls.Control.BackgroundProperty);
        control.ClearValue(System.Windows.Controls.Control.BorderBrushProperty);
        return overridden && ReferenceEquals(panel.Background, panelBrush) && ReferenceEquals(control.Background, controlBrush) &&
            ReferenceEquals(control.BorderBrush, borderBrush) && TemplateTextBrushesHavePrecedence(owner);
    }

    private static bool TemplateTextBrushesHavePrecedence(System.Windows.Controls.Button owner)
    {
        var text = owner.Template?.FindName("TemplateText", owner) as System.Windows.Controls.TextBlock;
        if (text?.Background is not System.Windows.Media.ImageBrush background || text.Foreground is not System.Windows.Media.ImageBrush foreground ||
            background.ImageSource is not System.Windows.Media.Imaging.BitmapImage || foreground.ImageSource is not System.Windows.Media.Imaging.ColorConvertedBitmap) return false;
        text.Background = System.Windows.Media.Brushes.Red;
        text.Foreground = System.Windows.Media.Brushes.Blue;
        bool overridden = ReferenceEquals(text.Background, System.Windows.Media.Brushes.Red) && ReferenceEquals(text.Foreground, System.Windows.Media.Brushes.Blue);
        text.ClearValue(System.Windows.Controls.TextBlock.BackgroundProperty);
        text.ClearValue(System.Windows.Controls.TextBlock.ForegroundProperty);
        return overridden && ReferenceEquals(text.Background, background) && ReferenceEquals(text.Foreground, foreground) && TemplateImageHasPrecedence(owner);
    }

    private static bool TemplateImageHasPrecedence(System.Windows.Controls.Button owner)
    {
        var image = owner.Template?.FindName("TemplateImage", owner) as System.Windows.Controls.Image;
        if (image?.Source is not System.Windows.Media.Imaging.BitmapImage source || source.PixelWidth != 80 || source.PixelHeight != 45) return false;
        var replacement = new System.Windows.Media.Imaging.BitmapImage();
        image.Source = replacement;
        bool overridden = ReferenceEquals(image.Source, replacement);
        image.ClearValue(System.Windows.Controls.Image.SourceProperty);
        return overridden && ReferenceEquals(image.Source, source) && TemplateImageResourcesHavePrecedence(owner);
    }

    private static bool TemplateImageResourcesHavePrecedence(System.Windows.Controls.Button owner)
    {
        var staticImage = owner.Template?.FindName("TemplateStaticImage", owner) as System.Windows.Controls.Image;
        var dynamicImage = owner.Template?.FindName("TemplateDynamicImage", owner) as System.Windows.Controls.Image;
        if (staticImage?.Source is not System.Windows.Media.Imaging.BitmapImage fixedSource || fixedSource.PixelWidth != 320 ||
            dynamicImage?.Source is not System.Windows.Media.Imaging.BitmapImage initial || !ReferenceEquals(initial, owner.Resources["TemplatePicture"])) return false;
        owner.Resources["TemplatePicture"] = fixedSource;
        bool updated = ReferenceEquals(dynamicImage.Source, fixedSource) && ReferenceEquals(staticImage.Source, fixedSource);
        var local = new System.Windows.Media.Imaging.BitmapImage();
        dynamicImage.Source = local;
        bool overridden = ReferenceEquals(dynamicImage.Source, local);
        dynamicImage.ClearValue(System.Windows.Controls.Image.SourceProperty);
        return updated && overridden && ReferenceEquals(dynamicImage.Source, fixedSource) && TemplateBoundBrushFollowsContext(owner);
    }

    private static bool TemplateBoundBrushFollowsContext(System.Windows.Controls.Button owner)
    {
        var border = owner.Template?.FindName("TemplateBoundBrush", owner) as System.Windows.Controls.Border;
        if (owner.DataContext is not InspectionProfile profile || border?.Background is not System.Windows.Media.ImageBrush brush ||
            !ReferenceEquals(brush.ImageSource, profile.Picture)) return false;
        var converter = (InspectionImageConverter)profile.Resources["ImageConverter"];
        var binding = System.Windows.Data.BindingOperations.GetBinding(brush, System.Windows.Media.ImageBrush.ImageSourceProperty);
        var rule = binding?.ValidationRules.OfType<InspectionImageRule>().SingleOrDefault();
        int previousValidations = rule?.Calls ?? 0;
        int previousCalls = converter.Calls;
        profile.SetBoundImage(native: true);
        var full = brush.ImageSource;
        bool updated = ReferenceEquals(full, profile.Picture) && ReferenceEquals(binding?.Converter, converter) && converter.Calls > previousCalls && rule?.Calls > previousValidations;
        profile.SetBoundImage(native: false);
        return updated && ReferenceEquals(brush.ImageSource, profile.Picture) && !ReferenceEquals(full, brush.ImageSource) && ProfileBrushRenders(brush);
    }

    private static bool BitmapRotationMatches(System.Windows.Media.ImageBrush? originalBrush, System.Windows.Media.Imaging.BitmapImage rotated)
    {
        if (originalBrush?.ImageSource is not System.Windows.Media.Imaging.BitmapSource original) return false;
        const int width = 80;
        const int height = 45;
        var originalPixels = new byte[width * height * 4];
        var rotatedPixels = new byte[width * height * 4];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(original, System.Windows.Media.PixelFormats.Bgra32, null, 0)
            .CopyPixels(originalPixels, width * 4, 0);
        new System.Windows.Media.Imaging.FormatConvertedBitmap(rotated, System.Windows.Media.PixelFormats.Bgra32, null, 0)
            .CopyPixels(rotatedPixels, width * 4, 0);
        int actual = ((10 * width) + 40) * 4;
        int expected = (((height - 11) * width) + 39) * 4;
        int difference = 0;
        for (int channel = 0; channel < 3; channel++) difference += Math.Abs(rotatedPixels[actual + channel] - originalPixels[expected + channel]);
        return rotatedPixels[actual + 3] == 255 && difference < 30;
    }

    private static bool BitmapCropMatches(System.Windows.Media.ImageBrush? originalBrush, System.Windows.Media.Imaging.BitmapImage cropped)
    {
        if (originalBrush?.ImageSource is not System.Windows.Media.Imaging.BitmapSource original) return false;
        const int width = 80;
        const int height = 45;
        var originalPixels = new byte[width * height * 4];
        var croppedPixels = new byte[width * height * 4];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(original, System.Windows.Media.PixelFormats.Bgra32, null, 0)
            .CopyPixels(originalPixels, width * 4, 0);
        new System.Windows.Media.Imaging.FormatConvertedBitmap(cropped, System.Windows.Media.PixelFormats.Bgra32, null, 0)
            .CopyPixels(croppedPixels, width * 4, 0);
        int actual = ((10 * width) + 20) * 4;
        int expected = ((16 * width) + 30) * 4;
        int difference = 0;
        for (int channel = 0; channel < 3; channel++) difference += Math.Abs(croppedPixels[actual + channel] - originalPixels[expected + channel]);
        return croppedPixels[actual + 3] == 255 && difference < 30;
    }

    private static bool ProfileBrushRenders(System.Windows.Media.ImageBrush? brush, bool tiled = false)
    {
        if (brush is null) return false;
        return ProfileVisualRenders(new System.Windows.Controls.Border { Background = brush }, tiled);
    }

    private static bool ProfileVisualRenders(System.Windows.Controls.Border target, bool tiled = false)
    {
        const int width = 80;
        const int height = 32;
        target.Measure(new System.Windows.Size(width, height));
        target.Arrange(new System.Windows.Rect(0, 0, width, height));
        target.UpdateLayout();
#if RPF_PORTABLE
        using var image = new SkiaSharp.SKBitmap(width, height);
        using var canvas = new SkiaSharp.SKCanvas(image);
        canvas.Clear(SkiaSharp.SKColors.Transparent);
        new RPF.Wpf.Skia.SkiaVisualRenderer().Render(target, canvas);
        var top = image.GetPixel(width / 2, 4);
        var bottom = image.GetPixel(width / 2, height - 5);
        return top.Alpha > 0 && bottom.Alpha > 0 && top != bottom && (!tiled || top == image.GetPixel(width / 2, 20));
#else
        var image = new System.Windows.Media.Imaging.RenderTargetBitmap(width, height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        image.Render(target);
        var pixels = new byte[width * height * 4];
        image.CopyPixels(pixels, width * 4, 0);
        int top = ((4 * width) + (width / 2)) * 4;
        int bottom = (((height - 5) * width) + (width / 2)) * 4;
        int repeated = ((20 * width) + (width / 2)) * 4;
        return pixels[top + 3] > 0 && pixels[bottom + 3] > 0 &&
            !pixels.AsSpan(top, 4).SequenceEqual(pixels.AsSpan(bottom, 4)) &&
            (!tiled || pixels.AsSpan(top, 4).SequenceEqual(pixels.AsSpan(repeated, 4)));
#endif
    }

    private static bool TextImageBrushRenders(System.Windows.Media.ImageBrush? brush)
    {
        if (brush is null) return false;
        const int width = 160;
        const int height = 48;
        var target = new System.Windows.Controls.TextBlock { Text = "MMMMMM", FontSize = 32, Foreground = brush };
        target.Measure(new System.Windows.Size(width, height));
        target.Arrange(new System.Windows.Rect(0, 0, width, height));
        target.UpdateLayout();
#if RPF_PORTABLE
        using var image = new SkiaSharp.SKBitmap(width, height);
        using var canvas = new SkiaSharp.SKCanvas(image);
        canvas.Clear(SkiaSharp.SKColors.Transparent);
        new RPF.Wpf.Skia.SkiaVisualRenderer().Render(target, canvas);
        var colors = new System.Collections.Generic.HashSet<int>();
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var pixel = image.GetPixel(x, y);
                if (pixel.Alpha == 255) colors.Add((pixel.Red << 16) | (pixel.Green << 8) | pixel.Blue);
            }
        }
#else
        var image = new System.Windows.Media.Imaging.RenderTargetBitmap(width, height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        image.Render(target);
        var pixels = new byte[width * height * 4];
        image.CopyPixels(pixels, width * 4, 0);
        var colors = new System.Collections.Generic.HashSet<int>();
        for (int i = 0; i < pixels.Length; i += 4)
        {
            if (pixels[i + 3] == 255) colors.Add((pixels[i + 2] << 16) | (pixels[i + 1] << 8) | pixels[i]);
        }
#endif
        return colors.Count > 1;
    }

    private static async Task<bool> ExerciseGallerySizingAsync(InspectionGalleryWindow gallery, System.Windows.Controls.Image image, System.Windows.Controls.CheckBox crop)
    {
        var buttons = Descendants(gallery).OfType<System.Windows.Controls.Button>().ToArray();
        var scroll = Descendants(gallery).OfType<System.Windows.Controls.ScrollViewer>().Single(item => Equals(item.Tag, "GalleryImageViewport"));
        var frame = (System.Windows.Controls.Border)((System.Windows.Controls.Border)scroll.Content).Child;
        bool HasStatus(string suffix) => Descendants(gallery).OfType<System.Windows.Controls.TextBlock>().Any(text => text.Text.StartsWith("Image ", StringComparison.Ordinal) && text.Text.EndsWith(suffix, StringComparison.Ordinal));
        void Click(string caption)
        {
            var button = buttons.Single(item => item.Content is System.Windows.Controls.TextBlock text && text.Text == caption);
            button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
            gallery.UpdateLayout();
        }

        Click("Zoom 1× / 2× / 3×");
        var zoomed = frame.ActualWidth == 960 && frame.ActualHeight == 540 && scroll.ScrollableWidth > 0 && scroll.ScrollableHeight > 0 && HasStatus("zoom 2×");
        Click("Zoom 1× / 2× / 3×");
        var zoomThree = frame.ActualWidth == 1440 && frame.ActualHeight == 810;
        Click("Fit frame");
        var fit = image.Stretch == System.Windows.Media.Stretch.Uniform && Math.Abs(frame.ActualWidth - (scroll.ViewportWidth - 16)) < 1 && Math.Abs(frame.ActualHeight - (scroll.ViewportHeight - 16)) < 1 &&
            image.ActualWidth <= frame.ActualWidth + 1 && image.ActualHeight <= frame.ActualHeight + 1 && Math.Abs((image.ActualWidth / image.ActualHeight) - (480.0 / 270)) < 0.01 && HasStatus("fit frame");
        crop.IsChecked = true;
        gallery.UpdateLayout();
        var croppedFit = ((System.Windows.Media.Imaging.BitmapSource)image.Source!).PixelWidth == 240 && Math.Abs(frame.ActualWidth - (scroll.ViewportWidth - 16)) < 1;
        crop.IsChecked = false;
        Click("Fill frame");
        var fill = image.Stretch == System.Windows.Media.Stretch.UniformToFill && frame.ClipToBounds && Math.Abs(frame.ActualWidth - (scroll.ViewportWidth - 16)) < 1 && Math.Abs(frame.ActualHeight - (scroll.ViewportHeight - 16)) < 1 &&
            image.ActualWidth >= frame.ActualWidth - 1 && image.ActualHeight >= frame.ActualHeight - 1 && HasStatus("fill frame");
        gallery.Width = 700;
        gallery.Height = 500;
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        while ((gallery.ActualWidth > 720 || gallery.ActualHeight > 520) && deadline.Elapsed < TimeSpan.FromSeconds(5)) await Task.Delay(50);
        gallery.UpdateLayout();
        var resized = gallery.ActualWidth <= 720 && gallery.ActualHeight <= 520 && Math.Abs(frame.ActualWidth - (scroll.ViewportWidth - 16)) < 1 && Math.Abs(frame.ActualHeight - (scroll.ViewportHeight - 16)) < 1;
        Click("Fit frame");
        resized &= Math.Abs(frame.ActualWidth - (scroll.ViewportWidth - 16)) < 1 && Math.Abs(frame.ActualHeight - (scroll.ViewportHeight - 16)) < 1;
        Click("Actual pixels");
        var actual = image.Stretch == System.Windows.Media.Stretch.None && frame.ActualWidth == 480 && frame.ActualHeight == 270 && HasStatus("actual pixels");
        Click("Zoom 1× / 2× / 3×");
        Click("Zoom 1× / 2× / 3×");
        Click("Zoom 1× / 2× / 3×");
        var zoomReset = frame.ActualWidth == 480 && frame.ActualHeight == 270;
        Mark($"gallery sizing: zoom={zoomed} zoom3={zoomThree} fit={fit} crop={croppedFit} fill={fill} resize={resized} actual={actual} reset={zoomReset} viewport={scroll.ViewportWidth},{scroll.ViewportHeight}");
        return zoomed && zoomThree && fit && croppedFit && fill && resized && actual && zoomReset;
    }

    private static bool MatchesGalleryCrop(System.Windows.Media.Imaging.BitmapSource cropped, System.Windows.Media.Imaging.BitmapSource source, byte[] sourcePixels)
    {
        if (cropped.PixelWidth != 240 || cropped.PixelHeight != 135 || cropped.Format != System.Windows.Media.PixelFormats.Gray8 || source.PixelWidth != 480 || source.PixelHeight != 270)
        {
            return false;
        }

        var pixels = new byte[cropped.PixelWidth * cropped.PixelHeight];
        cropped.CopyPixels(pixels, cropped.PixelWidth, 0);
        for (var y = 0; y < cropped.PixelHeight; y++)
        {
            if (!pixels.AsSpan(y * cropped.PixelWidth, cropped.PixelWidth).SequenceEqual(sourcePixels.AsSpan((y + 67) * source.PixelWidth + 120, cropped.PixelWidth)))
            {
                return false;
            }
        }

        return true;
    }

    private static async Task RunRelativeBindingsAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Relative bindings"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var relative = window.LiveViews.OfType<RelativeSourcesWindow>().Single();
        relative.UpdateLayout();
        var self = (System.Windows.Controls.Border)relative.FindName("SelfSample");
        var ancestor = (System.Windows.Controls.Border)relative.FindName("AncestorSample");
        var items = (System.Windows.Controls.ItemsControl)relative.FindName("PreviousItems");
        System.Windows.DependencyObject[] Containers() => Enumerable.Range(0, items.Items.Count).Select(index => items.ItemContainerGenerator.ContainerFromIndex(index)!).ToArray();
        string Rows() => string.Join('|', Containers().SelectMany(container => VisualDescendants(container).OfType<System.Windows.Controls.TextBlock>().Select(block => block.Text)));
        async Task ClickAsync(string caption)
        {
            var button = Descendants(relative).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(item => Equals(item.Content, caption));
            button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
            await relative.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            relative.UpdateLayout();
        }

        var initial = self.Width == 48 && self.Height == 48 && ancestor.Height == 110 && Rows() == "Alpha||Beta|Alpha|Gamma|Beta";
        var beforeContainers = Containers();
        await ClickAsync("Resize self-bound square");
        await ClickAsync("Move sample between ancestor owners");
        await ClickAsync("Move the last item to the front");
        var afterContainers = Containers();
        var movedContainers = ReferenceEquals(beforeContainers[2], afterContainers[0]) && ReferenceEquals(beforeContainers[0], afterContainers[1]) && ReferenceEquals(beforeContainers[1], afterContainers[2]);
        var changed = self.Width == 72 && self.Height == 72 && ancestor.Height == 110 && Rows() == "Gamma|Beta|Alpha||Beta|Alpha";
        var movedRows = Rows();
        var source = (System.Collections.ObjectModel.ObservableCollection<string>)items.ItemsSource;
        source.Insert(0, "Delta");
        await relative.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        relative.UpdateLayout();
        var insertedRows = Rows();
        source.RemoveAt(0);
        await relative.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        relative.UpdateLayout();
        var removedRows = Rows();
        var previousTarget = VisualDescendants(afterContainers[1]).OfType<System.Windows.Controls.TextBlock>().Last();
        source[1] = "Echo";
        await relative.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        relative.UpdateLayout();
        var replacedRows = Rows();
        var retainedReplacement = ReferenceEquals(afterContainers[1], Containers()[1]);
        var retainedTarget = ReferenceEquals(previousTarget, VisualDescendants(Containers()[1]).OfType<System.Windows.Controls.TextBlock>().Last());
        source.Move(2, 0);
        await relative.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        relative.UpdateLayout();
        var movedAgainRows = Rows();
        source.Clear();
        source.Add("First");
        source.Add("Second");
        await relative.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        relative.UpdateLayout();
        var resetRows = Rows();
        source.RemoveAt(0);
        await relative.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        relative.UpdateLayout();
        var removedSourceRows = Rows();
        source.Insert(0, "First");
        await relative.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        relative.UpdateLayout();
        var reinsertedSourceRows = Rows();
        var selfItems = new System.Windows.Controls.ItemsControl();
        var firstText = new System.Windows.Controls.TextBlock();
        var secondText = new System.Windows.Controls.TextBlock();
        var firstContainer = new System.Windows.Controls.Border { DataContext = "one", Child = firstText };
        var secondContainer = new System.Windows.Controls.Border { DataContext = "two", Child = secondText };
        firstText.SetBinding(System.Windows.Controls.TextBlock.TextProperty, new System.Windows.Data.Binding { RelativeSource = System.Windows.Data.RelativeSource.PreviousData, FallbackValue = "MISSING", TargetNullValue = "NULL" });
        secondText.SetBinding(System.Windows.Controls.TextBlock.TextProperty, new System.Windows.Data.Binding { RelativeSource = System.Windows.Data.RelativeSource.PreviousData, FallbackValue = "MISSING", TargetNullValue = "NULL" });
        selfItems.Items.Add(firstContainer);
        selfItems.Items.Add(secondContainer);
        ((System.Windows.Controls.StackPanel)relative.Content).Children.Add(selfItems);
        await relative.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        relative.UpdateLayout();
        var selfInitial = $"{firstText.Text}/{secondText.Text}";
        System.Windows.Data.BindingOperations.ClearBinding(firstText, System.Windows.Controls.TextBlock.TextProperty);
        System.Windows.Data.BindingOperations.ClearBinding(secondText, System.Windows.Controls.TextBlock.TextProperty);
        firstText.SetBinding(System.Windows.Controls.TextBlock.TextProperty, new System.Windows.Data.Binding { RelativeSource = System.Windows.Data.RelativeSource.PreviousData, FallbackValue = "MISSING", TargetNullValue = "NULL" });
        secondText.SetBinding(System.Windows.Controls.TextBlock.TextProperty, new System.Windows.Data.Binding { RelativeSource = System.Windows.Data.RelativeSource.PreviousData, FallbackValue = "MISSING", TargetNullValue = "NULL" });
        var selfLate = $"{firstText.Text}/{secondText.Text}";
        firstContainer.DataContext = null;
        var selfNull = secondText.Text;
        selfItems.Items.Remove(firstContainer);
        await relative.Dispatcher.InvokeAsync(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        relative.UpdateLayout();
        firstContainer.DataContext = "detached";
        var selfDetached = secondText.Text;
        values.Add($"relative-bindings-open={ReferenceEquals(relative.Owner, window)}");
        values.Add($"relative-bindings-contrast={HasReadableText(relative, "Relative binding sources")}");
        values.Add($"relative-bindings-limitation={HasReadableText(relative, "After moving, the binding keeps its original ancestor, matching native WPF.")}");
        var mutations = movedContainers && retainedReplacement && retainedTarget && insertedRows == "Delta||Gamma|Beta|Alpha||Beta|Alpha" &&
            removedRows == "Gamma|Beta|Alpha||Beta|Alpha" && replacedRows == "Gamma|Beta|Echo||Beta|Echo" && movedAgainRows == "Beta|Echo|Gamma|Beta|Echo|" &&
            resetRows == "First||Second|First" && removedSourceRows == "Second|First" && reinsertedSourceRows == "First||Second|First" &&
            selfInitial == "NULL/NULL" && selfLate == "MISSING/MISSING" && selfNull == "MISSING" && selfDetached == "NULL";
        values.Add($"relative-bindings-scenario={initial && changed && mutations}");
        values.Add($"relative-bindings-detail=initial:{initial} changed:{changed} rows:{movedRows} inserted:{insertedRows} removed:{removedRows} replaced:{replacedRows} retained-replacement:{retainedReplacement} retained-target:{retainedTarget} moved-again:{movedAgainRows} reset:{resetRows} removed-source:{removedSourceRows} reinserted-source:{reinsertedSourceRows} self:{self.Width}/{self.Height} ancestor:{ancestor.Height} moved-containers:{movedContainers}");
        values.Add($"relative-bindings-self-containers=initial:{selfInitial} late:{selfLate} null:{selfNull} detached:{selfDetached}");
        relative.Close();
        values.Add($"relative-bindings-close={!window.LiveViews.Contains(relative)}");
    }

    private static void RunMaintenancePlanner(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Maintenance planner"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var planner = window.LiveViews.OfType<MaintenancePlannerWindow>().Single();
        planner.UpdateLayout();
        var calendar = Descendants(planner).OfType<System.Windows.Controls.Calendar>().Single();
        var picker = Descendants(planner).OfType<System.Windows.Controls.DatePicker>().Single(item => Equals(item.Tag, "PlannerDatePicker"));
        var frenchPicker = Descendants(planner).OfType<System.Windows.Controls.DatePicker>().Single(item => Equals(item.Tag, "FrenchDatePicker"));
        var languageToggle = Descendants(planner).OfType<System.Windows.Controls.Button>().Single(item => Equals(item.Tag, "PlannerCalendarLanguage"));
        var days = Descendants(planner).OfType<System.Windows.Controls.ListBox>().Single(list => list.Items.Count == 30);
        var reserve = Descendants(planner).OfType<System.Windows.Controls.Button>().Single(button => button.Content is System.Windows.Controls.TextBlock text && text.Text == "Reserve selected day");
        var status = Descendants(planner).OfType<System.Windows.Controls.TextBlock>().Single(text => text.Text.StartsWith("Selected ", StringComparison.Ordinal));
        var first = new DateTime(2026, 11, 1);
        var outage = new DateTime(2026, 11, 15);
        var initial = calendar.SelectedDate == first && picker.SelectedDate == first && days.SelectedIndex == 0;
        var visual = calendar.Template is not null && picker.Template is not null && calendar.DesiredSize.Height > 0 && picker.DesiredSize.Height > 0;
        var blackout = calendar.BlackoutDates.Contains(outage) && picker.BlackoutDates.Contains(outage);
        calendar.SelectedDate = first.AddDays(7);
        var calendarSync = picker.SelectedDate == first.AddDays(7) && days.SelectedIndex == 7;
        picker.SelectedDate = first.AddDays(9);
        var pickerSync = calendar.SelectedDate == first.AddDays(9) && days.SelectedIndex == 9;
        bool Cleared() => calendar.SelectedDate is null && picker.SelectedDate is null && days.SelectedIndex == -1 && !reserve.IsEnabled && status.Text.StartsWith("Choose a day to reserve.", StringComparison.Ordinal);
        bool Selected(int offset) => calendar.SelectedDate == first.AddDays(offset) && picker.SelectedDate == first.AddDays(offset) && days.SelectedIndex == offset && reserve.IsEnabled && status.Text.StartsWith("Selected ", StringComparison.Ordinal);
        picker.SelectedDate = null;
        var pickerCleared = Cleared();
        picker.SelectedDate = first.AddDays(9);
        var pickerRestored = Selected(9);
        calendar.SelectedDate = null;
        var calendarCleared = Cleared();
        calendar.SelectedDate = first.AddDays(7);
        var calendarRestored = Selected(7);
        days.SelectedIndex = -1;
        var listCleared = Cleared();
        days.SelectedIndex = 0;
        var listRestored = Selected(0);
        var originalSelection = calendar.SelectedDate;
        languageToggle.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, languageToggle));
        var calendarItem = (System.Windows.Controls.Primitives.CalendarItem)calendar.Template!.FindName("PART_CalendarItem", calendar);
        var month = (System.Windows.Controls.Grid)calendarItem.Template!.FindName("PART_MonthView", calendarItem);
        var header = (System.Windows.Controls.Button)calendarItem.Template.FindName("PART_HeaderButton", calendarItem);
        var frenchFormat = System.Globalization.CultureInfo.GetCultureInfo("fr-FR").DateTimeFormat;
        var frenchCalendar = calendarItem.Language.GetSpecificCulture().Name == "fr-FR" && calendarItem.FlowDirection == System.Windows.FlowDirection.RightToLeft && calendar.FlowDirection == System.Windows.FlowDirection.RightToLeft &&
            Equals(((System.Windows.FrameworkElement)month.Children[0]).DataContext, frenchFormat.ShortestDayNames[(int)calendar.FirstDayOfWeek]) &&
            Equals(header.Content, calendar.DisplayDate.ToString("Y", frenchFormat));
        calendar.SelectedDate = first.AddDays(7);
        calendar.RaiseEvent(CreateProbeKey(calendar, System.Windows.Input.Key.Right));
        var rtlArrow = calendar.SelectedDate == first.AddDays(6);
        calendar.SelectedDate = originalSelection;
        var calendarTemplate = calendar.Template;
        calendar.Template = null;
        calendar.Template = calendarTemplate;
        calendar.ApplyTemplate();
        calendar.UpdateLayout();
        calendarItem = (System.Windows.Controls.Primitives.CalendarItem)calendar.Template!.FindName("PART_CalendarItem", calendar);
        calendarItem.ApplyTemplate();
        month = (System.Windows.Controls.Grid)calendarItem.Template!.FindName("PART_MonthView", calendarItem);
        header = (System.Windows.Controls.Button)calendarItem.Template.FindName("PART_HeaderButton", calendarItem);
        var rtlRetemplate = calendarItem.Language.GetSpecificCulture().Name == "fr-FR" && calendarItem.FlowDirection == System.Windows.FlowDirection.RightToLeft &&
            Equals(((System.Windows.FrameworkElement)month.Children[0]).DataContext, frenchFormat.ShortestDayNames[(int)calendar.FirstDayOfWeek]);
        calendar.DisplayMode = System.Windows.Controls.CalendarMode.Decade;
        var rtlDecade = Equals(header.Content, "2029-2020");
        calendar.DisplayMode = System.Windows.Controls.CalendarMode.Month;
        languageToggle.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, languageToggle));
        var languageRestored = ReferenceEquals(calendarItem.ReadLocalValue(System.Windows.FrameworkElement.LanguageProperty), System.Windows.DependencyProperty.UnsetValue) &&
            ReferenceEquals(calendarItem.ReadLocalValue(System.Windows.FrameworkElement.FlowDirectionProperty), System.Windows.DependencyProperty.UnsetValue) &&
            ReferenceEquals(calendar.ReadLocalValue(System.Windows.FrameworkElement.LanguageProperty), System.Windows.DependencyProperty.UnsetValue) &&
            ReferenceEquals(calendar.ReadLocalValue(System.Windows.FrameworkElement.FlowDirectionProperty), System.Windows.DependencyProperty.UnsetValue) &&
            calendar.SelectedDate == originalSelection && picker.SelectedDate == originalSelection && days.SelectedIndex == 0;
        values.Add($"maintenance-planner-open={ReferenceEquals(planner.Owner, window)}");
        values.Add($"maintenance-planner-contrast={HasReadableText(planner, "Maintenance planning")}");
        values.Add($"maintenance-planner-scenario={initial && visual && blackout && calendarSync && pickerSync && pickerCleared && pickerRestored && calendarCleared && calendarRestored && listCleared && listRestored}");
        values.Add($"maintenance-planner-french-date={string.Equals(frenchPicker.Language.IetfLanguageTag, "fr-FR", StringComparison.OrdinalIgnoreCase) && frenchPicker.Text == "12/11/2026" && frenchPicker.FirstDayOfWeek == DayOfWeek.Monday}");
        values.Add($"maintenance-planner-calendar-language={frenchCalendar && rtlArrow && rtlRetemplate && rtlDecade && languageRestored}");
        values.Add($"maintenance-planner-calendar-language-detail=french:{frenchCalendar} arrow:{rtlArrow} retemplate:{rtlRetemplate} decade:{rtlDecade} restored:{languageRestored}");
        values.Add($"maintenance-planner-french-detail=language:{frenchPicker.Language.IetfLanguageTag} text:{frenchPicker.Text} first:{frenchPicker.FirstDayOfWeek}");
        values.Add($"maintenance-planner-detail=initial:{initial} visual:{visual} blackout:{blackout} calendar:{calendarSync} picker:{pickerSync} picker-clear:{pickerCleared}/{pickerRestored} calendar-clear:{calendarCleared}/{calendarRestored} list-clear:{listCleared}/{listRestored}");
        planner.Close();
        values.Add($"maintenance-planner-close={!window.LiveViews.Contains(planner)}");
    }

    private static void RunCompiledBindings(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Compiled bindings"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var bindingWindow = window.LiveViews.OfType<CompiledBindingsSample.MainWindow>().Single();
        values.Add($"compiled-bindings-open={ReferenceEquals(bindingWindow.Owner, window)}");
        values.Add($"compiled-bindings-contrast={HasReadableText(bindingWindow, "Replace the nested address")}");
        var model = (CompiledBindingsSample.Workspace)bindingWindow.DataContext;
        var deferred = (System.Windows.Controls.TextBox)bindingWindow.FindName("NameLostFocusEditor");
        var immediate = (System.Windows.Controls.TextBox)bindingWindow.FindName("NameImmediateEditor");
        var delayed = (System.Windows.Controls.TextBox)bindingWindow.FindName("DelayedNoteEditor");
        var delayedResult = (System.Windows.Controls.TextBlock)bindingWindow.FindName("DelayedNoteResult");
        var explicitEditor = (System.Windows.Controls.TextBox)bindingWindow.FindName("ExplicitNoteEditor");
        var explicitResult = (System.Windows.Controls.TextBlock)bindingWindow.FindName("ExplicitNoteResult");
        var applyNote = (System.Windows.Controls.Primitives.ButtonBase)bindingWindow.FindName("ApplyNoteButton");
        var greeting = (System.Windows.Controls.TextBlock)bindingWindow.FindName("GreetingText");
        var city = (System.Windows.Controls.TextBlock)bindingWindow.FindName("CityText");
        var session = (System.Windows.Controls.TextBlock)bindingWindow.FindName("SessionText");
        var run = (System.Windows.Documents.Run)bindingWindow.FindName("BoundNameRun");
        var accent = (System.Windows.Controls.Border)bindingWindow.FindName("AccentBorder");
        var people = (System.Windows.Controls.ItemsControl)bindingWindow.FindName("PeopleList");
        var description = (System.Windows.Controls.TextBlock)bindingWindow.FindName("BackendDescription");
        var xmlMessage = (System.Windows.Controls.TextBlock)bindingWindow.FindName("XmlMessage");
        var changeXml = (System.Windows.Controls.Primitives.ButtonBase)bindingWindow.FindName("ChangeXmlButton");
        var nullSource = (System.Windows.Controls.TextBlock)bindingWindow.FindName("NullSourceResult");
        var nullSourceInitial = nullSource.Text == "No source";
        var xmlInitial = xmlMessage.Text == "Original XML message";
        changeXml.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, changeXml));
        var xmlChanged = xmlMessage.Text == "Updated XML message";
        var expression = System.Windows.Data.BindingOperations.GetBindingExpressionBase(deferred, System.Windows.Controls.TextBox.TextProperty);
        var typed = expression?.GetType().Name.StartsWith("CompiledBindingExpression", StringComparison.Ordinal) == true;
        var correctBackend = typed == description.Text.StartsWith("RPF portable:", StringComparison.Ordinal);
        var initial = model.Name == "Ada" && greeting.Text == "Hello, Ada" && city.Text == "London" && run.Text == "Ada" && people.Items.Count == 2;
        var initialSession = session.Text;
        explicitEditor.SetCurrentValue(System.Windows.Controls.TextBox.TextProperty, "Edited note");
        var explicitPending = model.DraftNote == "Original note" && explicitResult.Text == "Original note";
        applyNote.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, applyNote));
        var explicitCommitted = model.DraftNote == "Edited note" && explicitResult.Text == "Edited note";
        delayed.SetCurrentValue(System.Windows.Controls.TextBox.TextProperty, "Draft note");
        var delayPending = model.DelayedNote == "Ready" && delayedResult.Text == "Ready";
        System.Windows.Data.BindingOperations.GetBindingExpressionBase(delayed, System.Windows.Controls.TextBox.TextProperty)!.UpdateSource();
        var delayCommitted = model.DelayedNote == "Draft note" && delayedResult.Text == "Draft note";
        deferred.SetCurrentValue(System.Windows.Controls.TextBox.TextProperty, "Deferred");
        var waited = model.Name == "Ada" && greeting.Text == "Hello, Ada";
        expression!.UpdateSource();
        var committed = model.Name == "Deferred" && greeting.Text == "Hello, Deferred";
        immediate.SetCurrentValue(System.Windows.Controls.TextBox.TextProperty, "Grace");
        var updated = model.Name == "Grace" && greeting.Text == "Hello, Grace" && run.Text == "Grace" && session.Text == initialSession;
        var address = (System.Windows.Controls.Primitives.ButtonBase)bindingWindow.FindName("ReplaceAddressButton");
        address.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, address));
        var replacedAddress = city.Text == "Cambridge" && accent.Background is System.Windows.Media.SolidColorBrush brush && brush.Color == System.Windows.Media.Colors.LightSkyBlue;
        var replaceRoot = (System.Windows.Controls.Primitives.ButtonBase)bindingWindow.FindName("ReplaceWorkspaceButton");
        replaceRoot.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, replaceRoot));
        var newModel = (CompiledBindingsSample.Workspace)bindingWindow.DataContext;
        var replacedRoot = !ReferenceEquals(model, newModel) && greeting.Text == "Hello, Another workspace" && city.Text == "No city" && run.Text == "Another workspace";
        var nullSourceAfterReplacement = nullSource.Text == "No source";
        values.Add($"compiled-bindings-scenario={correctBackend && initial && xmlInitial && xmlChanged && nullSourceInitial && nullSourceAfterReplacement && explicitPending && explicitCommitted && delayPending && delayCommitted && waited && committed && updated && replacedAddress && replacedRoot}");
        values.Add($"compiled-bindings-detail=typed:{typed} initial:{initial} xml:{xmlInitial}/{xmlChanged} null-source:{nullSourceInitial}/{nullSourceAfterReplacement} explicit:{explicitPending}/{explicitCommitted} delay:{delayPending}/{delayCommitted} deferred:{waited}/{committed} immediate:{updated} address:{replacedAddress} root:{replacedRoot}");
        bindingWindow.Close();
        values.Add($"compiled-bindings-close={!window.LiveViews.Contains(bindingWindow)}");
    }

    private static async Task RunParentChangeLifecycleAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Parent-change lifecycle"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.Single(item => item.Tag is FrameworkParentChangeVisualSample.SampleScene);
        var scene = (FrameworkParentChangeVisualSample.SampleScene)view.Tag;
        values.Add($"parent-change-lifecycle-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"parent-change-lifecycle-contrast={HasReadableText(view, "Parent-change lifecycle observation")}");
        var run = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run parent-change observation"));
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        while (!scene.Completed && deadline.Elapsed < TimeSpan.FromSeconds(10)) await Task.Delay(50);
        var results = scene.Results;
        var observed = results is { Length: 2 } && results.All(static item => item.Events.Count > 0);
#if RPF_PORTABLE
        observed &= results is not null && results.All(static item => item.Passed &&
            item.Events.Any(static entry => entry.Event == "branch.DataContextChanged") &&
            item.Events.Any(static entry => entry.Event == "branch.Unloaded") && item.Events.Any(static entry => entry.Event == "leaf.Unloaded"));
#endif
        values.Add($"parent-change-lifecycle-scenario={observed}");
        values.Add($"parent-change-lifecycle-detail={string.Join(";", results?.Select(item => $"{item.Name}:{item.Passed},before:{item.BeforePump.Unloads},after:{item.AfterPump.Unloads},final:{item.Final.Unloads}/{item.Final.LeafUnloads}") ?? [])}");
        view.Close();
        values.Add($"parent-change-lifecycle-close={!window.LiveViews.Contains(view)}");
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var cancelledView = window.LiveViews.Single(item => item.Tag is FrameworkParentChangeVisualSample.SampleScene);
        var cancelledScene = (FrameworkParentChangeVisualSample.SampleScene)cancelledView.Tag;
        var cancelRun = Descendants(cancelledView).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run parent-change observation"));
        cancelRun.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, cancelRun));
        cancelledView.Close();
        deadline.Restart();
        while (!cancelledScene.Completed && deadline.Elapsed < TimeSpan.FromSeconds(5)) await Task.Delay(50);
        values.Add($"parent-change-lifecycle-cancel={cancelledScene.Completed && !window.LiveViews.Contains(cancelledView)}");
    }

    private static void RunValueSerialization(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Value serialization"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<ValueSerializationWindow>().Single();
        values.Add($"value-serialization-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"value-serialization-contrast={HasReadableText(view, "Value serialization")}");
        var run = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run serialization"));
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var lines = view.ResultText.Split('\n');
        var passed = lines.Length == 4 && lines[0].StartsWith("Date direct:", StringComparison.Ordinal) && lines[0].EndsWith(" · True", StringComparison.Ordinal) &&
            lines[1].StartsWith("Date discovered:", StringComparison.Ordinal) && lines[1].EndsWith(" · True", StringComparison.Ordinal) &&
            lines[2] == "Distance: 12.5 · True" && lines[3] == "Reference: ref:7 · True";
        values.Add($"value-serialization-scenario={passed}");
        values.Add($"value-serialization-detail={view.ResultText.Replace('\n', '|')}");
        var compare = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Compare resource serialization"));
        compare.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, compare));
        var comparison = view.ResultText.Split('\n');
        values.Add($"value-serialization-resource={comparison.Length == 2 && comparison[0].Contains("{DynamicResource sampleWidth}", StringComparison.Ordinal) && comparison[1].Contains("Width=\"42\"", StringComparison.Ordinal)}");
        values.Add($"value-serialization-resource-detail={view.ResultText.Replace('\n', '|')}");
        var binding = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Compare binding serialization"));
        binding.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, binding));
        var bindingComparison = view.ResultText.Split('\n');
        values.Add($"value-serialization-binding={bindingComparison.Length == 2 && bindingComparison[0].Contains("bound-value", StringComparison.Ordinal) && bindingComparison[1].Contains("bound-value", StringComparison.Ordinal)}");
        var multiBinding = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Compare multi-binding serialization"));
        multiBinding.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, multiBinding));
        var multiComparison = view.ResultText.Split('\n');
        values.Add($"value-serialization-multi-binding={multiComparison.Length == 2 && multiComparison[0].Contains("north / south", StringComparison.Ordinal) && multiComparison[1].Contains("north / south", StringComparison.Ordinal)}");
        var priorityBinding = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Compare priority-binding serialization"));
        priorityBinding.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, priorityBinding));
        var priorityComparison = view.ResultText.Split('\n');
        values.Add($"value-serialization-priority-binding={priorityComparison.Length == 2 && priorityComparison[0].Contains("available", StringComparison.Ordinal) && priorityComparison[1].Contains("available", StringComparison.Ordinal)}");
        var templateBinding = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Serialize template binding"));
        templateBinding.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, templateBinding));
        values.Add($"value-serialization-template-binding={view.ResultText.Contains("{TemplateBinding Panel.Background}", StringComparison.Ordinal)}");
        var propertyProvider = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Compare property provider"));
        propertyProvider.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, propertyProvider));
        var propertyComparison = view.ResultText.Split('\n');
        values.Add($"value-serialization-property-provider={propertyComparison.Length == 2 && propertyComparison[0].Contains("Width=\"42\"", StringComparison.Ordinal) && propertyComparison[1].Contains("Height=\"24\"", StringComparison.Ordinal) && !propertyComparison[1].Contains("Width=", StringComparison.Ordinal)}");
        var typeAttributes = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Compare type attributes"));
        typeAttributes.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, typeAttributes));
        values.Add($"value-serialization-type-attributes={view.ResultText == "Before: Original\nWith provider: Temporary"}");
#if RPF_PORTABLE
        var reader = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Read registered serializer attributes"));
        reader.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, reader));
        values.Add($"value-serialization-attribute-reader={view.ResultText == "Registered reader: 12.5\nDirect: 12.5\nWithout serializer attribute: none"}");
#endif
        var collection = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Serialize null-default collection"));
        collection.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, collection));
        values.Add($"value-serialization-null-default-collection={view.ResultText.StartsWith("Collection:", StringComparison.Ordinal) && view.ResultText.Contains("ArrayList", StringComparison.Ordinal) && view.ResultText.Contains("alpha", StringComparison.Ordinal) && view.ResultText.Contains("beta", StringComparison.Ordinal)}");
        var array = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Serialize array"));
        array.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, array));
        values.Add($"value-serialization-array={view.ResultText.StartsWith("Array:", StringComparison.Ordinal) && view.ResultText.Contains("alpha", StringComparison.Ordinal) && view.ResultText.Contains("beta", StringComparison.Ordinal)}");
        var dictionary = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Serialize typed dictionary"));
        dictionary.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, dictionary));
        values.Add($"value-serialization-typed-dictionary={view.ResultText.StartsWith("Dictionary:", StringComparison.Ordinal) && view.ResultText.Contains("Key=", StringComparison.Ordinal) && view.ResultText.Contains("north", StringComparison.Ordinal) && view.ResultText.Contains("south", StringComparison.Ordinal)}");
        var factory = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Create with XAML factory"));
        factory.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, factory));
        values.Add($"value-serialization-factory={view.ResultText == "Factory result: showcase value"}");
        var blocks = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Inspect block serialization"));
        blocks.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, blocks));
        values.Add($"value-serialization-blocks={view.ResultText == "List, no writer: True / True\nList, XML writer: False / False\nFigure, no writer: True\nFigure, XML writer: False"}");
#if RPF_PORTABLE
        var compiledBinding = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Compare compiled-binding serialization"));
        compiledBinding.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, compiledBinding));
        var compiledComparison = view.ResultText.Split('\n');
        values.Add($"value-serialization-compiled-binding={compiledComparison.Length == 2 && compiledComparison[0].Contains("compiled-value", StringComparison.Ordinal) && compiledComparison[1].Contains("compiled-value", StringComparison.Ordinal)}");
#endif
        view.Close();
        values.Add($"value-serialization-close={!window.LiveViews.Contains(view)}");
    }

    private static void RunReactiveFrame(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Reactive frame"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<ReactiveFrameWindow>().Single();
        values.Add($"reactive-frame-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"reactive-frame-contrast={HasReadableText(view, "Reactive property and PNG frame")}");
        using var before = SkiaSharp.SKBitmap.Decode(view.Frame);
        var initial = view.CurrentWidth == 220 && before.GetPixel(230, 50) == new SkiaSharp.SKColor(75, 180, 210);
        var change = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Change frame width"));
        change.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, change));
        using var after = SkiaSharp.SKBitmap.Decode(view.Frame);
        var changed = view.CurrentWidth == 120 && after.GetPixel(230, 50) == new SkiaSharp.SKColor(24, 28, 36) &&
            view.Preview.Source is System.Windows.Media.Imaging.BitmapSource { PixelWidth: 480, PixelHeight: 240 };
        var path = Path.Combine(Path.GetTempPath(), $"rpf-frame-{Guid.NewGuid():N}.png");
        try
        {
            view.OutputPath.Text = path;
            var save = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Save PNG"));
            save.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, save));
            var saved = File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(view.Frame);
            view.OutputPath.Text = Path.Combine(Path.GetTempPath(), $"rpf-missing-{Guid.NewGuid():N}", "frame.png");
            save.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, save));
            var error = view.StatusText.StartsWith("Could not save PNG:", StringComparison.Ordinal);
            change.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, change));
            using var restoredFrame = SkiaSharp.SKBitmap.Decode(view.Frame);
            var restored = view.CurrentWidth == 220 && restoredFrame.GetPixel(230, 50) == new SkiaSharp.SKColor(75, 180, 210);
            values.Add($"reactive-frame-scenario={initial && changed && saved && error && restored}");
            values.Add($"reactive-frame-detail=initial:{initial} changed:{changed} saved:{saved} error:{error} restored:{restored}");
        }
        finally
        {
            File.Delete(path);
            view.Close();
        }

        values.Add($"reactive-frame-close={!window.LiveViews.Contains(view)}");
    }

    private static void RunMigrationResources(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Migration resources"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<RPF.MigrationSample.MainWindow>().Single();
        values.Add($"migration-resources-open={ReferenceEquals(view.Owner, window)}");
        var headline = Descendants(view).OfType<System.Windows.Controls.TextBlock>().Single(item => item.Text == "Migrated by changing the project SDK");
        var surface = (System.Windows.Controls.Border)view.Content;
        static double Luminance(System.Windows.Media.Color color)
        {
            static double Channel(byte value)
            {
                var channel = value / 255.0;
                return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
            }

            return (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
        }

        var contrast = headline.Foreground is System.Windows.Media.SolidColorBrush ink && surface.Background is System.Windows.Media.SolidColorBrush background &&
            (Luminance(ink.Color) + 0.05) / (Luminance(background.Color) + 0.05) >= 4.5;
        values.Add($"migration-resources-contrast={contrast}");
        var text = Descendants(view).OfType<System.Windows.Controls.TextBlock>().Single(item => item.Text == "Presses: 0");
        var button = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(item => Equals(item.Content, "Press me"));
        var resources = view.Resources.MergedDictionaries.Count == 1 && text.FontSize == 18 && button.Style is not null &&
            view.FindResource("SurfaceBrush") is System.Windows.Media.SolidColorBrush && view.FindResource("Headline") is System.Windows.Style;
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        values.Add($"migration-resources-scenario={resources && text.Text == "Presses: 1" && view.PressSummary == "Presses: 1"}");
        view.Close();
        values.Add($"migration-resources-close={!window.LiveViews.Contains(view)}");
    }

    private static void RunSdkSwitch(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "SDK switch"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<WpfSdkSwitch.MainWindow>().Single();
        values.Add($"sdk-switch-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"sdk-switch-contrast={HasReadableText(view, "Clicks: 0")}");
        var label = Descendants(view).OfType<System.Windows.Controls.TextBlock>().Single(text => text.Text == "Clicks: 0");
        var button = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(item => Equals(item.Content, "Click me"));
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
        values.Add($"sdk-switch-scenario={label.Text == "Clicks: 1" && view.ClickText == "Clicks: 1" && button.Template is not null}");
        view.Close();
        values.Add($"sdk-switch-close={!window.LiveViews.Contains(view)}");
    }

    private static async Task RunReusableControlCompatibilityAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Reusable control compatibility"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var view = window.LiveViews.OfType<CompatibilityApp.MainWindow>().Single();
        values.Add($"reusable-control-compatibility-open={ReferenceEquals(view.Owner, window)}");
        values.Add($"reusable-control-compatibility-contrast={HasReadableText(view, "Reusable UserControl compatibility")}");
        var status = (System.Windows.Controls.TextBlock)view.FindName("ParityStatus");
        var results = new List<bool>();

        async Task CheckStatusAsync(string operation)
        {
            var deadline = System.Diagnostics.Stopwatch.StartNew();
            while (!status.Text.StartsWith(operation + ":", StringComparison.Ordinal) && deadline.Elapsed < TimeSpan.FromSeconds(20))
            {
                await Task.Delay(50);
            }

            results.Add(status.Text.StartsWith(operation + ": PASS", StringComparison.Ordinal));
        }

        await CheckStatusAsync("Initial composition");
        foreach (var (caption, operation) in new[]
        {
            ("Update public properties", "Public property update"),
            ("Edit through inner TextBox", "Two-way inner edit"),
            ("Raise routed action", "Bubbling routed action"),
            ("Reparent action control", "Live reparent"),
        })
        {
            var button = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(item => Equals(item.Content, caption));
            button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
            await CheckStatusAsync(operation);
        }

        values.Add($"reusable-control-compatibility-scenario={results.Count == 5 && results.All(static result => result)}");
        values.Add($"reusable-control-compatibility-detail={string.Join(",", results)}; {status.Text}");
        var card = (CompatibilityControls.CompatibilityCard)view.FindName("Card");
        var cardStatus = (System.Windows.Controls.TextBlock)card.FindName("Status");
        var action = (System.Windows.Controls.Button)card.FindName("Action");
        var choice = (System.Windows.Controls.CheckBox)card.FindName("Choice");
        var rows = (System.Windows.Controls.ItemsControl)card.FindName("RowsView");
        var initialText = cardStatus.Text;
        var initialBrush = cardStatus.Foreground;
        action.ApplyTemplate();
        action.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, action));
        choice.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, choice));
        card.Resources["DynamicBrush"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Red);
        var cardPass = initialText == "Changes: 0" && cardStatus.Text == "Changes: 1" && card.ChoiceClicks == 1 && rows.Items.Count == 2 &&
            action.Template is not null && card.FindResource("AccentBrush") is System.Windows.Media.SolidColorBrush &&
            !ReferenceEquals(initialBrush, cardStatus.Foreground);
        values.Add($"reusable-control-compatibility-card={cardPass}");
        view.Close();
        values.Add($"reusable-control-compatibility-close={!window.LiveViews.Contains(view)}");
    }

    private static async Task RunAdvancedControlsAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Advanced controls"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var advancedWindow = window.LiveViews.OfType<AdvancedUserControlLab.MainWindow>().Single();
        values.Add($"advanced-controls-open={ReferenceEquals(advancedWindow.Owner, window)}");
        values.Add($"advanced-controls-contrast={HasReadableText(advancedWindow, "Run full parity scenario")}");
        var run = Descendants(advancedWindow).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run full parity scenario"));
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var status = (System.Windows.Controls.TextBlock)advancedWindow.FindName("FullScenarioStatus");
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        while (!status.Text.StartsWith("RPF_ADVANCED_USER_CONTROL_RECEIPT", StringComparison.Ordinal) && deadline.Elapsed < TimeSpan.FromSeconds(20))
        {
            await Task.Delay(50);
        }

        values.Add($"advanced-controls-scenario={status.Text.StartsWith("RPF_ADVANCED_USER_CONTROL_RECEIPT PASS", StringComparison.Ordinal)}");
        values.Add($"advanced-controls-receipt={status.Text}");
        advancedWindow.Close();
        values.Add($"advanced-controls-close={!window.LiveViews.Contains(advancedWindow)}");
    }

    private static void RunTemplateSelectors(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Template selectors"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var templateWindow = window.LiveViews.OfType<HeaderedTemplateVisualSample.MainWindow>().Single();
        values.Add($"template-selectors-open={ReferenceEquals(templateWindow.Owner, window)}");
        values.Add($"template-selectors-contrast={HasReadableText(templateWindow, "Run full template scenario")}");
        var view = Descendants(templateWindow).OfType<HeaderedTemplateVisualSample.HeaderedView>().Single();
        var run = Descendants(view).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run full template scenario"));
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var status = (System.Windows.Controls.TextBlock)view.FindName("Status");
        values.Add($"template-selectors-scenario={status.Text.StartsWith("Full move, replace, selector swap, reset, and composed-host scenario: PASS | items=3", StringComparison.Ordinal)}");
        values.Add($"template-selectors-receipt={status.Text}");
        templateWindow.Close();
        values.Add($"template-selectors-close={!window.LiveViews.Contains(templateWindow)}");
    }

    private static async Task RunSelectorCompositionAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Selector composition"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var selectorWindow = window.LiveViews.OfType<SelectorCompositionSample.MainWindow>().Single();
        values.Add($"selector-composition-open={ReferenceEquals(selectorWindow.Owner, window)}");
        values.Add($"selector-composition-contrast={HasReadableText(selectorWindow, "Run full parity scenario")}");
        var run = Descendants(selectorWindow).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run full parity scenario"));
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var status = (System.Windows.Controls.TextBlock)selectorWindow.FindName("FullScenarioStatus");
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        while (!status.Text.StartsWith("RPF_SELECTOR_RECEIPT", StringComparison.Ordinal) && deadline.Elapsed < TimeSpan.FromSeconds(20))
        {
            await Task.Delay(50);
        }

        values.Add($"selector-composition-scenario={status.Text.StartsWith("RPF_SELECTOR_RECEIPT PASS", StringComparison.Ordinal) && status.Text.Contains("isolated=True", StringComparison.Ordinal)}");
        values.Add($"selector-composition-receipt={status.Text}");
        selectorWindow.Close();
        values.Add($"selector-composition-close={!window.LiveViews.Contains(selectorWindow)}");
    }

    private static void RunTriggerStates(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Trigger states"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var triggerWindow = window.LiveViews.OfType<TriggerStateParitySample.MainWindow>().Single();
        values.Add($"trigger-states-open={ReferenceEquals(triggerWindow.Owner, window)}");
        values.Add($"trigger-states-contrast={HasReadableText(triggerWindow, "Run full scenario")}");
        values.Add($"trigger-states-template-contrast={HasLightText(triggerWindow, "Templated action surface")}");
        var run = Descendants(triggerWindow).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run full scenario"));
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var status = (System.Windows.Controls.TextBlock)triggerWindow.FindName("ResultStatus");
        var first = status.Text.Contains(": PASS | stage=6 | state=replaced-acknowledged | style=True | bindings=True | template=True", StringComparison.Ordinal) &&
            status.Text.Contains("dynamic-resource=initial:True,replacement:True,restored:True,reactivated:True", StringComparison.Ordinal);
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var repeat = status.Text.Contains(": PASS | stage=6 | state=replaced-acknowledged | style=True | bindings=True | template=True", StringComparison.Ordinal) &&
            status.Text.Contains("dynamic-resource=initial:True,replacement:True,restored:True,reactivated:True", StringComparison.Ordinal);
        values.Add($"trigger-states-scenario={first && repeat}");
        values.Add($"trigger-states-repeat={repeat}");
        values.Add($"trigger-states-receipt={status.Text}");
        triggerWindow.Close();
        values.Add($"trigger-states-close={!window.LiveViews.Contains(triggerWindow)}");
    }

    private static void RunRoutedCommands(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Routed commands"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var commandWindow = window.LiveViews.OfType<RoutedCommandParitySample.MainWindow>().Single();
        values.Add($"routed-commands-open={ReferenceEquals(commandWindow.Owner, window)}");
        values.Add($"routed-commands-contrast={HasReadableText(commandWindow, "Run full parity scenario")}");
        var run = Descendants(commandWindow).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "Run full parity scenario"));
        run.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, run));
        var status = (System.Windows.Controls.TextBlock)commandWindow.FindName("FullScenarioStatus");
        values.Add($"routed-commands-scenario={status.Text == "Full routed-command scenario: PASS | primary=True | secondary=True | isolated=True"}");
        var slider = (System.Windows.Controls.Slider)commandWindow.FindName("CommandSlider");
        var increase = (System.Windows.Controls.Button)commandWindow.FindName("IncreaseSliderButton");
        var initialSlider = slider.Value;
        if (increase.Command is System.Windows.Input.RoutedCommand sliderCommand)
        {
            sliderCommand.Execute(null, slider);
        }
        values.Add($"routed-commands-slider={ReferenceEquals(increase.Command, System.Windows.Controls.Slider.IncreaseLarge) && ReferenceEquals(increase.CommandTarget, slider) && slider.Value > initialSlider}");
        var workspace = (RoutedCommandParitySample.CommandWorkspace)commandWindow.FindName("PrimaryWorkspace");
        var f7 = CreateProbeKey(workspace, System.Windows.Input.Key.F7);
        workspace.RaiseEvent(f7);
        var workspaceStatus = (System.Windows.Controls.TextBlock)workspace.FindName("WorkspaceStatus");
        values.Add($"routed-commands-carried-context={f7.Handled && workspaceStatus.Text == "F7 parameter=shortcut-context target=EditorPane"}");
        var saveKey = workspace.InputBindings.OfType<System.Windows.Input.KeyBinding>().Single(binding => binding.Key == System.Windows.Input.Key.S);
        values.Add($"routed-commands-literal-key={ReferenceEquals(saveKey.Command, RoutedCommandParitySample.WorkspaceCommands.Save) && saveKey.Modifiers == System.Windows.Input.ModifierKeys.Control}");
        var emptyKey = workspace.InputBindings.OfType<System.Windows.Input.KeyBinding>().Single(binding => binding.Key == System.Windows.Input.Key.F9);
        var omittedKey = workspace.InputBindings.OfType<System.Windows.Input.KeyBinding>().Single(binding => binding.Key == System.Windows.Input.Key.F8);
        values.Add($"routed-commands-unassigned-key={emptyKey.Command is null && omittedKey.Command is null && emptyKey.Gesture is System.Windows.Input.KeyGesture && omittedKey.Gesture is System.Windows.Input.KeyGesture}");
        var suppressedBindings = workspace.InputBindings.OfType<System.Windows.Input.KeyBinding>().Where(binding => binding.Key == System.Windows.Input.Key.F10).ToArray();
        var suppressedKey = CreateProbeKey(workspace, System.Windows.Input.Key.F10);
        workspace.RaiseEvent(suppressedKey);
        values.Add($"routed-commands-suppressed-key={suppressedBindings.Length == 2 && ReferenceEquals(suppressedBindings[0].Command, RoutedCommandParitySample.WorkspaceCommands.Save) && ReferenceEquals(suppressedBindings[1].Command, System.Windows.Input.ApplicationCommands.NotACommand) && !suppressedKey.Handled}");
        var firstF11 = CreateProbeKey(workspace, System.Windows.Input.Key.F11);
        var secondF11 = CreateProbeKey(workspace, System.Windows.Input.Key.F11);
        workspace.RaiseEvent(firstF11);
        workspace.RaiseEvent(secondF11);
        values.Add($"routed-commands-cleared-during-match={!firstF11.Handled && secondF11.Handled}");
        var editor = (RoutedCommandParitySample.EditorPane)workspace.FindName("Editor");
        editor.Edit("live shortcut");
        var f12 = CreateProbeKey(workspace, System.Windows.Input.Key.F12);
        workspace.RaiseEvent(f12);
        values.Add($"routed-commands-live-binding={f12.Handled && editor.Text == "LIVE SHORTCUT"}");
        values.Add($"routed-commands-receipt={status.Text}");
        commandWindow.Close();
        values.Add($"routed-commands-close={!window.LiveViews.Contains(commandWindow)}");
    }

    private static System.Windows.Input.KeyEventArgs CreateProbeKey(System.Windows.Media.Visual visual, System.Windows.Input.Key key)
    {
#if RPF_PORTABLE
        _ = visual;
        return new System.Windows.Input.KeyEventArgs(key) { RoutedEvent = System.Windows.UIElement.KeyDownEvent };
#else
        var source = System.Windows.PresentationSource.FromVisual(visual) ?? throw new InvalidOperationException("The command workspace has no presentation source.");
        return new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = System.Windows.Input.Keyboard.KeyDownEvent };
#endif
    }

    private static async Task RunMultiBindingAsync(MainWindow window, List<string> values)
    {
        var launcher = Descendants(window).OfType<System.Windows.Controls.Primitives.ButtonBase>().Single(button => Equals(button.Content, "MultiBinding"));
        launcher.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, launcher));
        var bindingWindow = window.LiveViews.OfType<MultiBindingParitySample.MainWindow>().Single();
        values.Add($"multi-binding-open={ReferenceEquals(bindingWindow.Owner, window)}");
        values.Add($"multi-binding-contrast={HasReadableText(bindingWindow, "Run full MultiBinding scenario", "Live name summaries", "Lovelace, Ada")}");
        await bindingWindow.RunFullScenarioAsync();
        var status = (System.Windows.Controls.TextBlock)bindingWindow.FindName("FullScenarioStatus");
        values.Add($"multi-binding-scenario={status.Text.StartsWith("RPF_MULTI_BINDING_RECEIPT PASS", StringComparison.Ordinal)}");
        values.Add($"multi-binding-receipt={status.Text}");
        bindingWindow.Close();
        values.Add($"multi-binding-close={!window.LiveViews.Contains(bindingWindow)}");
    }
}

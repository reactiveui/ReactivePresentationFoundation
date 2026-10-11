using System.Collections.Specialized;

namespace OperationsDashboard.App;

/// <summary>Shows an interactive site, production line and sensor hierarchy.</summary>
public sealed class AssetHierarchyWindow : Window
{
    private readonly TextBlock _detail = new() { Name = "AssetHierarchyDetail", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black, Margin = new Thickness(12) };
    private readonly TextBlock _status = new() { Name = "AssetHierarchyStatus", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black, Margin = new Thickness(12) };

    /// <summary>Initializes the asset explorer and repeatable interaction scenario.</summary>
    public AssetHierarchyWindow()
    {
        Title = "Nexus Operations · asset hierarchy";
        Width = 760;
        Height = 560;
        Background = Brushes.WhiteSmoke;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new TextBlock { Text = "Asset hierarchy", FontSize = 24, Foreground = Brushes.Black });
        panel.Children.Add(new TextBlock { Text = "Expand Site → Line → Sensors. Select an asset to inspect its details, add a pressure sensor, or remove a selected sensor.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 8) });
        AssetTree.SelectedItemChanged += SelectionChanged;
        ((INotifyCollectionChanged)LineItem.Items).CollectionChanged += SensorCollectionChanged;
        panel.Children.Add(new ScrollViewer { Content = AssetTree, Height = 230, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        panel.Children.Add(_detail);
        var actions = new WrapPanel();
        AddAction(actions, "AssetHierarchyRun", "Run expand / select / remove", RunScenarioClicked);
        AddAction(actions, "AssetHierarchyAddPressure", "Add pressure sensor", AddPressureClicked);
        AddAction(actions, "AssetHierarchyRemove", "Remove selected sensor", RemoveSelectedClicked);
        AddAction(actions, "AssetHierarchyReset", "Reset hierarchy", ResetClicked);
        panel.Children.Add(actions);
        panel.Children.Add(_status);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        ResetHierarchy();
    }

    /// <summary>Gets the actual tree control used for all interactions.</summary>
    public TreeView AssetTree { get; } = new() { Name = "AssetHierarchyTree", Background = Brushes.White, Foreground = Brushes.Black };

    /// <summary>Gets the site container.</summary>
    public TreeViewItem SiteItem { get; } = CreateItem("AssetSite", "Site · North works", "Site: North works.");

    /// <summary>Gets the production line container.</summary>
    public TreeViewItem LineItem { get; } = CreateItem("AssetLine", "Line · Packaging 01", "Line: Packaging 01. State: running. Sensor readings are demonstration values.");

    /// <summary>Gets the removable temperature sensor container.</summary>
    public TreeViewItem TemperatureSensorItem { get; } = CreateItem("AssetTemperatureSensor", "Sensor · Temperature", "Sensor: Temperature. Reading: 42 °C. State: normal.");

    /// <summary>Gets the vibration sensor container.</summary>
    public TreeViewItem VibrationSensorItem { get; } = CreateItem("AssetVibrationSensor", "Sensor · Vibration", "Sensor: Vibration. Reading: 1.8 mm/s. State: normal.");

    /// <summary>Gets the optional pressure sensor container.</summary>
    public TreeViewItem PressureSensorItem { get; } = CreateItem("AssetPressureSensor", "Sensor · Pressure", "Sensor: Pressure. Reading: 4.2 bar. State: normal.");

    /// <summary>Gets the details displayed for the current tree selection.</summary>
    public string SelectedAssetDetail => _detail.Text;

    /// <summary>Gets the latest inspectable scenario outcome.</summary>
    public AssetHierarchyScenarioResult? LastScenarioResult { get; private set; }

    /// <summary>Restores the initial collapsed hierarchy so the scenario can be repeated.</summary>
    public void ResetHierarchy()
    {
        AssetTree.Items.Clear();
        SiteItem.Items.Clear();
        LineItem.Items.Clear();
        SiteItem.IsSelected = false;
        LineItem.IsSelected = false;
        TemperatureSensorItem.IsSelected = false;
        VibrationSensorItem.IsSelected = false;
        PressureSensorItem.IsSelected = false;
        SiteItem.IsExpanded = false;
        LineItem.IsExpanded = false;
        LineItem.Items.Add(TemperatureSensorItem);
        LineItem.Items.Add(VibrationSensorItem);
        SiteItem.Items.Add(LineItem);
        AssetTree.Items.Add(SiteItem);
        LastScenarioResult = null;
        RefreshDetail();
        _status.Text = "Ready. Expand the site to explore its production line.";
    }

    /// <summary>Exercises expansion, selection and selected-container removal using public control APIs.</summary>
    public AssetHierarchyScenarioResult RunScenario()
    {
        ResetHierarchy();
        SiteItem.IsExpanded = true;
        LineItem.IsExpanded = true;
        TemperatureSensorItem.IsSelected = true;
        var selectedBeforeRemoval = ReferenceEquals(AssetTree.SelectedItem, TemperatureSensorItem);
        var detailBeforeRemoval = SelectedAssetDetail;
        LineItem.Items.Remove(TemperatureSensorItem);
        var result = new AssetHierarchyScenarioResult(
            SiteItem.IsExpanded,
            LineItem.IsExpanded,
            selectedBeforeRemoval,
            detailBeforeRemoval,
            !LineItem.Items.Contains(TemperatureSensorItem),
            LineItem.Items.Count,
            (AssetTree.SelectedItem as TreeViewItem)?.Name,
            SelectedAssetDetail);
        LastScenarioResult = result;
        _status.Text = $"Scenario complete: site expanded={result.SiteExpanded}; line expanded={result.LineExpanded}; temperature selected={result.SensorSelected}; removed={result.SensorRemoved}; remaining sensors={result.RemainingSensors}; selection after removal={result.SelectionAfterRemoval ?? "none"}.";
        return result;
    }

    private static TreeViewItem CreateItem(string name, string header, string detail) => new()
    {
        Name = name,
        Header = new TextBlock { Text = header, Foreground = Brushes.Black },
        Tag = detail,
        Foreground = Brushes.Black,
    };

    private static void AddAction(Panel panel, string name, string label, RoutedEventHandler handler)
    {
        var button = new Button { Name = name, Content = new TextBlock { Text = label, Foreground = Brushes.Black }, Margin = new Thickness(4), Padding = new Thickness(8) };
        button.Click += handler;
        panel.Children.Add(button);
    }

    private void RefreshDetail() => _detail.Text = (AssetTree.SelectedItem as TreeViewItem)?.Tag as string ?? "No asset selected.";

    private void SelectionChanged(object sender, RoutedPropertyChangedEventArgs<object> e) => RefreshDetail();

    private void SensorCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        var count = LineItem.Items.Count;
        SiteItem.Tag = $"Site: North works. One production line; {count} monitored sensor{(count == 1 ? "" : "s")}.";
        if (ReferenceEquals(AssetTree.SelectedItem, SiteItem)) RefreshDetail();
    }

    private void RunScenarioClicked(object sender, RoutedEventArgs e) => RunScenario();

    private void ResetClicked(object sender, RoutedEventArgs e) => ResetHierarchy();

    private void AddPressureClicked(object sender, RoutedEventArgs e)
    {
        if (LineItem.Items.Contains(PressureSensorItem))
        {
            _status.Text = "The pressure sensor is already in the hierarchy.";
            return;
        }

        LineItem.Items.Add(PressureSensorItem);
        SiteItem.IsExpanded = true;
        LineItem.IsExpanded = true;
        PressureSensorItem.IsSelected = true;
        _status.Text = "Added and selected the pressure sensor.";
    }

    private void RemoveSelectedClicked(object sender, RoutedEventArgs e)
    {
        if (AssetTree.SelectedItem is TreeViewItem selected && LineItem.Items.Contains(selected))
        {
            LineItem.Items.Remove(selected);
            _status.Text = $"Removed {selected.Name}. Remaining sensors: {LineItem.Items.Count}.";
        }
        else
        {
            _status.Text = "Select a sensor under the production line before removing it.";
        }
    }
}

/// <summary>Captures observable outcomes of the asset hierarchy scenario.</summary>
public sealed record AssetHierarchyScenarioResult(
    bool SiteExpanded,
    bool LineExpanded,
    bool SensorSelected,
    string DetailBeforeRemoval,
    bool SensorRemoved,
    int RemainingSensors,
    string? SelectionAfterRemoval,
    string DetailAfterRemoval);

namespace OperationsDashboard.App;

/// <summary>Hosts interactive examples of virtualized WPF item controls.</summary>
internal sealed class VirtualizationWindow : Window
{
    /// <summary>Initializes the virtualization laboratory.</summary>
    public VirtualizationWindow()
    {
        Title = "Nexus Operations · virtualization laboratory";
        Width = 1080;
        Height = 760;
        SetResourceReference(BackgroundProperty, SystemColors.WindowBrushKey);
        SetResourceReference(ForegroundProperty, SystemColors.WindowTextBrushKey);
        var tabs = new System.Windows.Controls.TabControl { Name = "VirtualizationTabs", Margin = new Thickness(12) };
        tabs.Items.Add(new System.Windows.Controls.TabItem { Header = "Flat list", Content = VirtualizationFlatDemo.Create() });
        tabs.Items.Add(new System.Windows.Controls.TabItem { Header = "Grouped list", Content = VirtualizationGroupedDemo.Create() });
        tabs.Items.Add(new System.Windows.Controls.TabItem { Header = "Tree", Content = VirtualizationTreeDemo.Create() });
        Content = tabs;
    }
}

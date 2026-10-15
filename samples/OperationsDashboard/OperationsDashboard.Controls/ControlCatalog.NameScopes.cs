namespace OperationsDashboard.Controls;

public sealed partial class ControlCatalog
{
    private const string NameScopeSourceAlias = "NameScopeLabSource";
    private System.Windows.Controls.StackPanel? _nameScopePanel;
    private System.Windows.Controls.TextBlock? _nameScopeFirst;
    private System.Windows.Controls.TextBlock? _nameScopeSecond;
    private System.Windows.Controls.TextBlock? _nameScopeConsumer;
    private System.Windows.Controls.TextBlock? _nameScopeActiveSource;
    private int _nameScopeSwapCount;

    public string NameScopeConsumerText => _nameScopeConsumer?.Text ?? string.Empty;

    public int NameScopeSwapCount => _nameScopeSwapCount;

    public bool VerifyNameScopeLab()
    {
        VerifyAccess();
        return _nameScopePanel is not null && _nameScopeConsumer is not null && _nameScopeActiveSource is not null &&
            System.Windows.NameScope.GetNameScope(_nameScopePanel) is System.Windows.NameScope &&
            ReferenceEquals(_nameScopePanel.FindName(NameScopeSourceAlias), _nameScopeActiveSource) &&
            _nameScopeConsumer.Text == _nameScopeActiveSource.Text &&
            _nameScopePanel.FindName("CatalogRoot") is null && ReferenceEquals(FindName("CatalogRoot"), this);
    }

    public bool SwapNameScopeSource()
    {
        VerifyAccess();
        if (_nameScopePanel is null || _nameScopeFirst is null || _nameScopeSecond is null)
        {
            return false;
        }

        var next = ReferenceEquals(_nameScopeActiveSource, _nameScopeFirst) ? _nameScopeSecond : _nameScopeFirst;
        _nameScopePanel.UnregisterName(NameScopeSourceAlias);
        _nameScopePanel.RegisterName(NameScopeSourceAlias, next);
        _nameScopeActiveSource = next;
        _nameScopeSwapCount++;
        return VerifyNameScopeLab();
    }

    private void InitializeNameScopeLab()
    {
        if (_nameScopePanel is not null)
        {
            return;
        }

        var panel = new System.Windows.Controls.StackPanel { Margin = new System.Windows.Thickness(0, 8, 0, 8) };
        var heading = new System.Windows.Controls.TextBlock { Text = "Explicit XAML name scope", FontSize = 16 };
        var first = new System.Windows.Controls.TextBlock { Text = "Scope source A · normal operation" };
        var second = new System.Windows.Controls.TextBlock { Text = "Scope source B · alias swapped" };
        var consumer = new System.Windows.Controls.TextBlock();
        var swap = new System.Windows.Controls.Button { Content = "Swap registered source", Margin = new System.Windows.Thickness(0, 6, 0, 0) };
        System.Windows.NameScope.SetNameScope(panel, new System.Windows.NameScope());
        panel.RegisterName(NameScopeSourceAlias, first);
        panel.Children.Add(heading);
        panel.Children.Add(first);
        panel.Children.Add(second);
        panel.Children.Add(consumer);
        panel.Children.Add(swap);
        System.Windows.Data.BindingOperations.SetBinding(consumer, System.Windows.Controls.TextBlock.TextProperty,
            new System.Windows.Data.Binding(nameof(System.Windows.Controls.TextBlock.Text)) { ElementName = NameScopeSourceAlias });
        swap.Click += (_, _) => SwapNameScopeSource();
        _nameScopePanel = panel;
        _nameScopeFirst = first;
        _nameScopeSecond = second;
        _nameScopeConsumer = consumer;
        _nameScopeActiveSource = first;
        CatalogStack.Children.Add(panel);
    }
}

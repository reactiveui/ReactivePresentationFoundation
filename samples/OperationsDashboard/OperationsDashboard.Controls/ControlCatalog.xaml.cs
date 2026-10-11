namespace OperationsDashboard.Controls;

public sealed partial class ControlCatalog : System.Windows.Controls.UserControl
{
    public ControlCatalog()
    {
        InitializeComponent();
        InitializeNameScopeLab();
        Theme = new ShiftThemeDictionary();
        Resources.MergedDictionaries.Add(Theme);
    }

    public event EventHandler? AcknowledgeRequested;

    private void Acknowledge(object sender, System.Windows.RoutedEventArgs e) => AcknowledgeRequested?.Invoke(this, EventArgs.Empty);

    private void ChangeShiftAccent(object sender, System.Windows.RoutedEventArgs e)
    {
        var original = System.Windows.Media.Color.FromRgb(0x8C, 0xA8, 0xE8);
        var alternate = System.Windows.Media.Color.FromRgb(0xF4, 0xB8, 0x60);
        Theme.SetAccent(Theme.Accent.Color == original ? alternate : original);
    }
}

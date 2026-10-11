namespace RPF.MigrationSample;

public partial class MainWindow : System.Windows.Window, System.ComponentModel.INotifyPropertyChanged
{
    private int _presses;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
    }

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public string Greeting => "Migrated by changing the project SDK";

    public string PressSummary => $"Presses: {_presses}";

    private void OnPressed(object sender, System.Windows.RoutedEventArgs e)
    {
        _presses++;
        PropertyChanged?.Invoke(this, new(nameof(PressSummary)));
    }
}

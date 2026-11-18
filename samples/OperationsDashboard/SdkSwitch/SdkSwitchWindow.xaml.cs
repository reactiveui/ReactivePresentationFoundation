namespace WpfSdkSwitch;

public partial class MainWindow : System.Windows.Window, System.ComponentModel.INotifyPropertyChanged
{
    private int _clicks;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
    }

    public string ClickText => $"Clicks: {_clicks}";

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    private void OnClick(object sender, System.Windows.RoutedEventArgs e)
    {
        _clicks++;
        PropertyChanged?.Invoke(this, new(nameof(ClickText)));
    }
}

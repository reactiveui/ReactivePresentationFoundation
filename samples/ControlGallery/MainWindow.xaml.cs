namespace ControlGallery;

public partial class MainWindow : System.Windows.Window, System.ComponentModel.INotifyPropertyChanged
{
    private string _draft = "Hello, portable WPF";
    private bool _actionEnabled = true;
    public MainWindow()
    {
        InitializeComponent();
        Resources["Accent"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x43, 0xb5, 0xcc));
        DataContext = this;
    }
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    public System.Collections.ObjectModel.ObservableCollection<string> Entries { get; } = ["Grid and StackPanel", "Border and TextBlock", "Templates and resources"];
    public string Draft { get => _draft; set { _draft = value; Changed(nameof(Draft)); } }
    public bool ActionEnabled { get => _actionEnabled; set { _actionEnabled = value; Changed(nameof(ActionEnabled)); } }
    public string Summary => $"Entries: {Entries.Count}";
    private void AddDraft(object sender, System.Windows.RoutedEventArgs e) { Entries.Add(Draft); Changed(nameof(Summary)); }
    private void Changed(string name) => PropertyChanged?.Invoke(this, new(name));
}




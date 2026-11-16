namespace ControlGallery;

public partial class MainWindow : System.Windows.Window, System.ComponentModel.INotifyPropertyChanged
{
    private string _draft = "Hello, portable WPF";
    private bool _actionEnabled = true;
    private string _bindingDiagnostics = string.Empty;
    public MainWindow()
    {
        InitializeComponent();
        Resources["Accent"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x43, 0xb5, 0xcc));
        DataContext = this;
        UpdateBindingDiagnostics();
    }
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    public System.Collections.ObjectModel.ObservableCollection<string> Entries { get; } = ["Grid and StackPanel", "Border and TextBlock", "Templates and resources"];
    public string Draft { get => _draft; set { _draft = value; Changed(nameof(Draft)); } }
    public bool ActionEnabled { get => _actionEnabled; set { _actionEnabled = value; Changed(nameof(ActionEnabled)); } }
    public string BindingDiagnostics { get => _bindingDiagnostics; private set { _bindingDiagnostics = value; Changed(nameof(BindingDiagnostics)); } }
    public string Summary => $"Entries: {Entries.Count}";
    private void AddDraft(object sender, System.Windows.RoutedEventArgs e) { Entries.Add(Draft); Changed(nameof(Summary)); }
    private void RefreshBindingDiagnostics(object sender, System.Windows.RoutedEventArgs e) => UpdateBindingDiagnostics();
    private void UpdateBindingDiagnostics()
    {
        var editorBinding = System.Windows.Data.BindingOperations.GetBinding(Editor, System.Windows.Controls.TextBox.TextProperty);
        Editor.SetCurrentValue(System.Windows.Controls.TextBox.TextProperty, Editor.Text);
        BindingDiagnostics = $"Editor.Text {editorBinding?.Mode}/{editorBinding?.UpdateSourceTrigger}; " +
            $"Preview.Text bound={System.Windows.Data.BindingOperations.IsDataBound(Preview, System.Windows.Controls.TextBlock.TextProperty)}; " +
            $"Action.IsEnabled bound={System.Windows.Data.BindingOperations.IsDataBound(Action, System.Windows.UIElement.IsEnabledProperty)}; " +
            $"binding preserved={System.Windows.Data.BindingOperations.IsDataBound(Editor, System.Windows.Controls.TextBox.TextProperty)}";
    }
    private void Changed(string name) => PropertyChanged?.Invoke(this, new(name));
}




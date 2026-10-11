namespace CompatibilityControls;

public partial class CompatibilityCard : System.Windows.Controls.UserControl, System.ComponentModel.INotifyPropertyChanged
{
    private int _clicks;

    public CompatibilityCard()
    {
        InitializeComponent();
        DataContext = this;
    }

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public string StatusText => $"Changes: {_clicks}";

    public ItemRow[] Rows { get; } = [new("First reusable item"), new("Second reusable item")];

    public int ChoiceClicks { get; private set; }

    private void OnChoice(object sender, System.Windows.RoutedEventArgs e) => ChoiceClicks++;

    private void OnAction(object sender, System.Windows.RoutedEventArgs e)
    {
        _clicks++;
        PropertyChanged?.Invoke(this, new(nameof(StatusText)));
    }
}

using System.Windows;
using System.Windows.Controls;
namespace UserWidgets;
public partial class StatusCard : UserControl
{
    public StatusCard() => InitializeComponent();
    public Thickness CardPadding { get; } = new(12);
    public DependencyObject ProgressObject => Progress;
    public Button Action => RefreshButton;
    public event RoutedEventHandler? Refreshed;
    private void Refresh(object sender, RoutedEventArgs args) => Refreshed?.Invoke(this, args);
}

using System.Windows;
namespace UserApp;
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Card.Padding = Card.CardPadding;
        Card.Action.ToolTip = "Ordinary WPF public API";
        Card.Refreshed += (_, _) => Title = Card.ProgressObject.GetType().Name;
    }
}

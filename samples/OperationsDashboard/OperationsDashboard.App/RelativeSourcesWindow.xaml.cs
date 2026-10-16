using System.Collections.ObjectModel;

namespace OperationsDashboard.App;

public sealed partial class RelativeSourcesWindow : System.Windows.Window
{
    private readonly ObservableCollection<string> _items = new() { "Alpha", "Beta", "Gamma" };

    public RelativeSourcesWindow()
    {
        InitializeComponent();
        PreviousItems.ItemsSource = _items;
    }

    private void ResizeSelf(object sender, System.Windows.RoutedEventArgs e) => SelfSample.Width = SelfSample.Width == 48 ? 72 : 48;

    private void MoveAncestor(object sender, System.Windows.RoutedEventArgs e)
    {
        if (ReferenceEquals(FirstOwner.Child, IntermediateOwner))
        {
            FirstOwner.Child = null;
            SecondOwner.Child = IntermediateOwner;
        }
        else
        {
            SecondOwner.Child = null;
            FirstOwner.Child = IntermediateOwner;
        }
    }

    private void MoveItem(object sender, System.Windows.RoutedEventArgs e) => _items.Move(_items.Count - 1, 0);
}

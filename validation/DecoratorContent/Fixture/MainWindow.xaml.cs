using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DecoratorContent;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Theme = new OperationsDashboard.Controls.ShiftThemeDictionary();
        Resources.MergedDictionaries.Add(Theme);
        DataContext = "Shift coverage ready";
        ContentPreparedBeforeMeasure = VerifyUserControlBeforeMeasure();
        NamesPreparedBeforeMeasure = VerifyGeneratedNamesBeforeMeasure();
        ThemePreparedBeforeMeasure = VerifyThemeResources();
    }

    public bool VerifyContent()
    {
        var first = FindName("ImplicitCard") as SingleCard;
        var second = FindName("ExplicitCard") as SingleCard;
        var ordered = FindName("Ordered") as OrderedPanel;
        return NamesPreparedBeforeMeasure && ThemePreparedBeforeMeasure && VerifyThemeResources() &&
            first is not null && second is not null && ordered is not null &&
            Owned(first, FindName("ImplicitFrame") as UIElement) &&
            Owned(second, FindName("ExplicitFrame") as UIElement) && ordered.VerifyOrder() && VerifyUserControlContent();
    }

    private static bool Owned(SingleCard owner, UIElement? child) =>
        child is FrameworkElement element && ReferenceEquals(owner.Child, child) &&
        ReferenceEquals(element.Parent, owner) && ReferenceEquals(VisualTreeHelper.GetParent(child), owner);
}

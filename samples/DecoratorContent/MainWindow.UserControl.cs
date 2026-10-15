using System.Windows;
using System.Windows.Media;

namespace DecoratorContent;

public partial class MainWindow
{
    public bool VerifyUserControlContent()
    {
        var implicitView = FindName("ImplicitView") as CustomView;
        var explicitView = FindName("ExplicitView") as CustomView;
        var textView = FindName("TextView") as CustomView;
        return implicitView is not null && explicitView is not null && textView is not null &&
            Displays(implicitView, FindName("ImplicitViewFrame") as UIElement) &&
            Displays(explicitView, FindName("ExplicitViewFrame") as UIElement) &&
            textView.Content is string text && text.Trim() == "Ready for the next shift" &&
            textView.RenderSize.Width > 0 && textView.RenderSize.Height > 0;
    }

    private static bool Displays(CustomView owner, UIElement? child)
    {
        if (child is null || !ReferenceEquals(owner.Content, child) || child.RenderSize.Width <= 0 || child.RenderSize.Height <= 0)
        {
            return false;
        }

        DependencyObject? visual = child;
        while (visual is not null)
        {
            if (ReferenceEquals(visual, owner))
            {
                return true;
            }

            visual = VisualTreeHelper.GetParent(visual);
        }

        return false;
    }
}

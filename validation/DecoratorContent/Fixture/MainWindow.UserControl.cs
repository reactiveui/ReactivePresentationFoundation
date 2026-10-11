using System.Windows;
using System.Windows.Media;

namespace DecoratorContent;

public partial class MainWindow
{
    public bool ContentPreparedBeforeMeasure { get; }

    public bool VerifyUserControlContent()
    {
        var implicitView = FindName("ImplicitView") as CustomView;
        var explicitView = FindName("ExplicitView") as CustomView;
        var textView = FindName("TextView") as CustomView;
        var templateView = FindName("TemplateView") as CustomView;
        return ContentPreparedBeforeMeasure && implicitView is not null && explicitView is not null && textView is not null && templateView is not null &&
            Displays(implicitView, FindName("ImplicitViewFrame") as UIElement) &&
            Displays(explicitView, FindName("ExplicitViewFrame") as UIElement) &&
            Displays(templateView, FindName("TemplateViewFrame") as UIElement) &&
            textView.Content is string text && text.Trim() == "Ready for the next shift" &&
            textView.HasOnlyLogicalContent() && textView.ContentChanges > 0 &&
            textView.RenderSize.Width > 0 && textView.RenderSize.Height > 0;
    }

    private bool VerifyUserControlBeforeMeasure()
    {
        var implicitView = FindName("ImplicitView") as CustomView;
        var explicitView = FindName("ExplicitView") as CustomView;
        var templateView = FindName("TemplateView") as CustomView;
        var textView = FindName("TextView") as CustomView;
        return implicitView is not null && explicitView is not null && templateView is not null && textView is not null &&
            Prepared(implicitView, FindName("ImplicitViewFrame") as FrameworkElement) &&
            Prepared(explicitView, FindName("ExplicitViewFrame") as FrameworkElement) &&
            Prepared(templateView, FindName("TemplateViewFrame") as FrameworkElement) &&
            textView.HasOnlyLogicalContent() && textView.ContentChanges > 0;
    }

    private static bool Displays(CustomView owner, UIElement? child)
    {
        if (child is not FrameworkElement element || !ReferenceEquals(owner.Content, child) ||
            !ReferenceEquals(element.Parent, owner) || !owner.HasOnlyLogicalContent() ||
            child.RenderSize.Width <= 0 || child.RenderSize.Height <= 0)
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

    private bool Prepared(CustomView owner, FrameworkElement? child) =>
        child is not null && ReferenceEquals(owner.Content, child) && ReferenceEquals(child.Parent, owner) &&
        owner.HasOnlyLogicalContent() && owner.ContentChanges > 0 && ReferenceEquals(child.DataContext, DataContext) &&
        ReferenceEquals(child.TryFindResource(CustomView.AccentResourceKey), owner.Resources[CustomView.AccentResourceKey]);
}

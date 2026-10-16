using System.Windows;
namespace ResourceLookupAnnotations;
public static class Calls
{
    public static object Find(FrameworkElement element, object? resourceKey) => element.FindResource(resourceKey);
    public static object Try(FrameworkElement element, object? resourceKey) => element.TryFindResource(resourceKey);
    public static object LiteralNull(FrameworkElement element) => element.FindResource(null);
}

using System.Windows;

namespace HandledEventRouting.Genuine;

public static class Calls
{
    public static int ObserveHandled(UIElement element, RoutedEvent routedEvent, RoutedEventArgs args)
    {
        var count = 0;
        RoutedEventHandler callback = (sender, received) =>
        {
            if (ReferenceEquals(sender, element) && ReferenceEquals(args, received)) count++;
        };
        element.AddHandler(routedEvent, callback, true);
        element.RaiseEvent(args);
        element.RemoveHandler(routedEvent, callback);
        element.RaiseEvent(args);
        return count;
    }
}

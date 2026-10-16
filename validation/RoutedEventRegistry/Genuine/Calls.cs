using System.Windows;

namespace RoutedEventRegistry.Genuine;

public static class Calls
{
    public static bool Exercise(Type ownerType, Type additionalOwner)
    {
        var routedEvent = EventManager.RegisterRoutedEvent("GenuineCaller", RoutingStrategy.Direct, typeof(RoutedEventHandler), ownerType);
        var element = new UIElement();
        var calls = 0;
        RoutedEventHandler handler = (_, args) => { if (ReferenceEquals(args.RoutedEvent, routedEvent)) calls++; };
        element.AddHandler(routedEvent, handler);
        element.RaiseEvent(new RoutedEventArgs(routedEvent));
        element.RemoveHandler(routedEvent, handler);
        element.RaiseEvent(new RoutedEventArgs(routedEvent));
        return ReferenceEquals(routedEvent.AddOwner(additionalOwner), routedEvent)
            && WasInvokedOnce(calls)
            && routedEvent.Name == "GenuineCaller"
            && routedEvent.ToString() == routedEvent.Name
            && routedEvent.RoutingStrategy == RoutingStrategy.Direct
            && routedEvent.HandlerType == typeof(RoutedEventHandler)
            && routedEvent.OwnerType == ownerType
            && EventManager.GetRoutedEvents().Contains(routedEvent)
            && EventManager.GetRoutedEventsForOwner(additionalOwner).Contains(routedEvent);
    }

    private static bool WasInvokedOnce(int count) => count == 1;
}

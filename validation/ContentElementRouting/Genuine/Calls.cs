using System.Windows;
namespace ContentElementRouting.Genuine;
public static class Calls
{
    public static int Run(ContentElement element, RoutedEvent routedEvent)
    {
        var count=0;
        RoutedEventHandler handler=(sender,e)=>{if(ReferenceEquals(sender,element)&&ReferenceEquals(e.Source,element)&&ReferenceEquals(e.OriginalSource,element)) count++;};
        element.AddHandler(routedEvent,handler);
        element.RaiseEvent(new RoutedEventArgs(routedEvent));
        element.RemoveHandler(routedEvent,handler);
        element.RaiseEvent(new RoutedEventArgs(routedEvent));
        element.AddHandler(routedEvent,handler,true);
        element.RaiseEvent(new RoutedEventArgs(routedEvent){Handled=true});
        element.RemoveHandler(routedEvent,handler);
        element.RaiseEvent(new RoutedEventArgs(routedEvent){Handled=true});
        return count;
    }
}

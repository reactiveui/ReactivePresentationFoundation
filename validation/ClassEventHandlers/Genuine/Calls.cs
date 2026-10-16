using System.Windows;

namespace ClassEventHandlers.Genuine;

public static class Calls
{
    public static int Run()
    {
        var ev = EventManager.RegisterRoutedEvent("GenuineClass" + Guid.NewGuid().ToString("N"), RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(Calls));
        var count = 0;
        EventManager.RegisterClassHandler(typeof(GenuineBase), ev, new RoutedEventHandler((_, _) => count += 100));
        EventManager.RegisterClassHandler(typeof(GenuineLeaf), ev, new RoutedEventHandler((sender, e) =>
        {
            if (sender is not GenuineLeaf || e.Source != sender) throw new InvalidOperationException();
            count++; e.Handled = true;
        }));
        EventManager.RegisterClassHandler(typeof(GenuineBase), ev, new RoutedEventHandler((_, e) => { count += 10; e.Handled = false; }), true);
        var node = new GenuineLeaf();
        node.AddHandler(ev, new RoutedEventHandler((_, _) => count += 1000));
        node.RaiseEvent(new RoutedEventArgs(ev));
        Check(count);
        return count;
    }

    private static void Check(int count) { if (count != 1011) throw new InvalidOperationException("Reference-compiled class dispatch failed: " + count); }
}

public class GenuineBase : UIElement;
public sealed class GenuineLeaf : GenuineBase;

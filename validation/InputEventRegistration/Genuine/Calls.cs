using System.Windows;
using System.Windows.Input;

namespace InputEventRegistration.Genuine;

// Compiled only against the unmodified 10.0.13 WindowsDesktop reference assemblies.
// The identical output is loaded and executed against the actual candidate product.
public static class Calls
{
    public static bool Exercise(UIElement element, KeyEventArgs down, KeyEventArgs up, MouseWheelEventArgs wheel, MouseWheelEventArgs preview)
    {
        var events = new[] { Keyboard.KeyDownEvent, Keyboard.KeyUpEvent, Mouse.MouseWheelEvent, Mouse.PreviewMouseWheelEvent };
        var aliases = new[] { UIElement.KeyDownEvent, UIElement.KeyUpEvent, UIElement.MouseWheelEvent, UIElement.PreviewMouseWheelEvent };
        if (events.Where((identifier, index) => !ReferenceEquals(identifier, aliases[index])).Any()) return false;
        var counts = new int[4];
        KeyEventHandler keyDown = (sender, e) => { if (ReferenceEquals(sender, element) && ReferenceEquals(e, down) && ReferenceEquals(e.RoutedEvent, Keyboard.KeyDownEvent)) counts[0]++; };
        KeyEventHandler keyUp = (sender, e) => { if (ReferenceEquals(sender, element) && ReferenceEquals(e, up) && ReferenceEquals(e.RoutedEvent, Keyboard.KeyUpEvent)) counts[1]++; };
        MouseWheelEventHandler mouseWheel = (sender, e) => { if (ReferenceEquals(sender, element) && ReferenceEquals(e, wheel) && ReferenceEquals(e.RoutedEvent, Mouse.MouseWheelEvent)) counts[2]++; };
        MouseWheelEventHandler previewWheel = (sender, e) => { if (ReferenceEquals(sender, element) && ReferenceEquals(e, preview) && ReferenceEquals(e.RoutedEvent, Mouse.PreviewMouseWheelEvent)) counts[3]++; };
        element.KeyDown += keyDown; element.KeyUp += keyUp;
        element.MouseWheel += mouseWheel; element.PreviewMouseWheel += previewWheel;
        var packets = new RoutedEventArgs[] { down, up, wheel, preview };
        for (var index = 0; index < events.Length; index++) { packets[index].RoutedEvent = events[index]; element.RaiseEvent(packets[index]); }
        element.KeyDown -= keyDown; element.KeyUp -= keyUp;
        element.MouseWheel -= mouseWheel; element.PreviewMouseWheel -= previewWheel;
        foreach (var packet in packets) element.RaiseEvent(packet);
        return counts.All(count => count == 1);
    }
}

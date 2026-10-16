using System.Windows;
using System.Windows.Input;
namespace ContentFocus.Genuine;
// Compile this file only against genuine reference declarations; preserve its output unchanged.
public static class Calls
{
    public static int Exercise(ContentElement content, RoutedEvent routedEvent, RoutedEventArgs args, KeyEventHandler key, TextCompositionEventHandler text, MouseWheelEventHandler wheel, RoutedEventHandler routed)
    {
        IInputElement input = content;
        input.KeyDown += key; input.KeyUp += key; input.TextInput += text; input.MouseWheel += wheel; input.PreviewMouseWheel += wheel;
        input.Focusable = true;
        var before = input.IsEnabled && !input.IsKeyboardFocused;
        input.AddHandler(routedEvent, routed);
        input.RaiseEvent(args);
        input.RemoveHandler(routedEvent, routed);
        var focused = input.Focus();
        IInputElement result = Keyboard.Focus(input);
        IInputElement current = Keyboard.FocusedElement;
        var valid = before && focused && input.IsKeyboardFocused && ReferenceEquals(result,input) && ReferenceEquals(current,input);
        input.KeyDown -= key; input.KeyUp -= key; input.TextInput -= text; input.MouseWheel -= wheel; input.PreviewMouseWheel -= wheel;
        IInputElement cleared = Keyboard.Focus(null!);
        return valid && cleared is null && !input.IsKeyboardFocused ? 1 : 0;
    }
    public static IInputElement Transfer(IInputElement target) => Keyboard.Focus(target);
    public static IInputElement Current() => Keyboard.FocusedElement;
}

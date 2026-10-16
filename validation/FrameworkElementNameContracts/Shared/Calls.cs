using System.Windows;
using System.Windows.Controls;
public static class ElementNameCalls
{
    public static object FindRegistered(FrameworkElement owner)
    {
        NameScope.SetNameScope(owner, new NameScope());
        owner.RegisterName("registered", new object());
        return owner.FindName("registered");
    }
    public static object ForwardFind(FrameworkElement owner, string? name) => owner.FindName(name);
    public static object ForwardButton(Button owner, string? name) => owner.FindName(name);
    public static void ForwardRegistration(FrameworkElement owner, string? name, object? value) => owner.RegisterName(name, value);
    public static void ForwardUnregister(FrameworkElement owner, string? name) => owner.UnregisterName(name);
}

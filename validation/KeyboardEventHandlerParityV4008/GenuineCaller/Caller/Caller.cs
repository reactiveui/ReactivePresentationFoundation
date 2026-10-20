using System.Windows.Input;

namespace GenuineKeyboardEventHandlerCaller;

public static class Caller
{
    public static void Invoke(KeyboardEventHandler handler, object sender, KeyboardEventArgs eventArgs) =>
        handler(sender, eventArgs);
}

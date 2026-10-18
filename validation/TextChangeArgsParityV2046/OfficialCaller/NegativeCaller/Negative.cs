using System.Windows.Controls;
public static class NegativeCalls
{
#if ZEROARG_ARGS
    public static object Create() => new TextChangedEventArgs();
#elif PUBLIC_TEXTCHANGE_CTOR
    public static object Create() => new TextChange();
#elif TEXTCHANGE_SETTER
    public static void Set(TextChange change) => change.Offset = 1;
#else
#error Select exactly one negative control.
#endif
}

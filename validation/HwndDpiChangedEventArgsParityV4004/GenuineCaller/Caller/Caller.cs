using System.Windows;

namespace GenuineHwndDpiChangedCaller;

public static class Caller
{
    public static double[] Observe(HwndDpiChangedEventArgs value) =>
    [
        value.OldDpi.DpiScaleX,
        value.OldDpi.DpiScaleY,
        value.NewDpi.DpiScaleX,
        value.NewDpi.DpiScaleY,
        value.SuggestedRect.X,
        value.SuggestedRect.Y,
        value.SuggestedRect.Width,
        value.SuggestedRect.Height,
    ];

    public static void Invoke(
        HwndDpiChangedEventHandler handler,
        object sender,
        HwndDpiChangedEventArgs value) => handler(sender, value);
}

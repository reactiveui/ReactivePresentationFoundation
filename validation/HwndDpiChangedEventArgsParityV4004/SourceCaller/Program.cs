using System.Reflection;
using System.Windows;

var constructor = typeof(HwndDpiChangedEventArgs).GetConstructor(
    BindingFlags.Instance | BindingFlags.NonPublic,
    null,
    [typeof(DpiScale), typeof(DpiScale), typeof(Rect)],
    null)!;
var value = (HwndDpiChangedEventArgs)constructor.Invoke([
    new DpiScale(1.25, 1.5),
    new DpiScale(2, 2.5),
    new Rect(10, 20, 300, 400),
]);
var calls = 0;
HwndDpiChangedEventHandler handler = (_, eventArgs) =>
{
    if (ReferenceEquals(value, eventArgs))
    {
        calls++;
    }
};
handler(new object(), value);
if (calls != 1 || value.OldDpi.DpiScaleX != 1.25 || value.NewDpi.DpiScaleY != 2.5 || value.SuggestedRect.Width != 300)
{
    return 1;
}

Console.WriteLine($"PASS source caller {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
return 0;

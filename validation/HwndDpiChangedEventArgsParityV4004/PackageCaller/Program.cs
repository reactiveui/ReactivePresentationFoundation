using System.Reflection;
using System.Windows;

var constructor = typeof(HwndDpiChangedEventArgs).GetConstructor(
    BindingFlags.Instance | BindingFlags.NonPublic,
    null,
    [typeof(DpiScale), typeof(DpiScale), typeof(Rect)],
    null)!;
var value = (HwndDpiChangedEventArgs)constructor.Invoke([
    new DpiScale(1.5, 1.75),
    new DpiScale(2.25, 2.5),
    new Rect(-10, -20, 640, 480),
]);
if (value.OldDpi.DpiScaleY != 1.75 || value.NewDpi.DpiScaleX != 2.25 || value.SuggestedRect.Height != 480)
{
    return 1;
}

Console.WriteLine($"PASS package caller {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
return 0;

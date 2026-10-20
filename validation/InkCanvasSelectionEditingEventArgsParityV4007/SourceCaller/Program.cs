using System.Reflection;
using System.Windows;
using System.Windows.Controls;

var constructor = typeof(InkCanvasSelectionEditingEventArgs).GetConstructor(
    BindingFlags.Instance | BindingFlags.NonPublic,
    null,
    [typeof(Rect), typeof(Rect)],
    null)!;
var oldRectangle = new Rect(-1, -2, 30, 40);
var replacement = new Rect(5, 6, 70, 80);
var value = (InkCanvasSelectionEditingEventArgs)constructor.Invoke([oldRectangle, Rect.Empty]);
var sender = new object();
object? observedSender = null;
InkCanvasSelectionEditingEventArgs? observedValue = null;
InkCanvasSelectionEditingEventHandler handler = (actualSender, actualValue) =>
{
    observedSender = actualSender;
    observedValue = actualValue;
};

value.NewRectangle = replacement;
value.Cancel = true;
handler(sender, value);
if (value.OldRectangle != oldRectangle || value.NewRectangle != replacement || !value.Cancel ||
    !ReferenceEquals(sender, observedSender) || !ReferenceEquals(value, observedValue))
{
    return 1;
}

Console.WriteLine($"PASS source caller {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
return 0;

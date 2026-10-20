using System.Reflection;
using System.Windows;
using System.Windows.Controls;

var constructor = typeof(InkCanvasSelectionEditingEventArgs).GetConstructor(
    BindingFlags.Instance | BindingFlags.NonPublic,
    null,
    [typeof(Rect), typeof(Rect)],
    null)!;
var oldRectangle = new Rect(1, 2, 3, 4);
var replacement = new Rect(-5, -6, 70, 80);
var value = (InkCanvasSelectionEditingEventArgs)constructor.Invoke([oldRectangle, Rect.Empty]);
value.NewRectangle = replacement;
value.Cancel = true;
if (value.OldRectangle != oldRectangle || value.NewRectangle != replacement || !value.Cancel)
{
    return 1;
}

Console.WriteLine($"PASS package caller {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
return 0;

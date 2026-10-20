using System.Windows;
using System.Windows.Controls;

namespace GenuineInkCanvasSelectionEditingCaller;

public static class Caller
{
    public static double[] Observe(InkCanvasSelectionEditingEventArgs value) =>
    [
        value.OldRectangle.X,
        value.OldRectangle.Y,
        value.OldRectangle.Width,
        value.OldRectangle.Height,
        value.NewRectangle.X,
        value.NewRectangle.Y,
        value.NewRectangle.Width,
        value.NewRectangle.Height,
        value.Cancel ? 1 : 0,
    ];

    public static void Replace(InkCanvasSelectionEditingEventArgs value, Rect rectangle, bool cancel)
    {
        value.NewRectangle = rectangle;
        value.Cancel = cancel;
    }

    public static void Invoke(
        InkCanvasSelectionEditingEventHandler handler,
        object sender,
        InkCanvasSelectionEditingEventArgs value) => handler(sender, value);
}

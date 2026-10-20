using System.Reflection;
using System.Runtime.Loader;
using System.Windows;
using System.Windows.Controls;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: Host <genuine-reference-compiled-caller.dll>");
    return 64;
}

var constructor = typeof(InkCanvasSelectionEditingEventArgs).GetConstructor(
    BindingFlags.Instance | BindingFlags.NonPublic,
    null,
    [typeof(Rect), typeof(Rect)],
    null)!;
var oldRectangle = new Rect(-10, 20, 300, 400);
var newRectangle = new Rect(1, 2, 30, 40);
var replacement = new Rect(-5, -6, 70, 80);
var value = (InkCanvasSelectionEditingEventArgs)constructor.Invoke([oldRectangle, newRectangle]);
Assembly caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
Type callerType = caller.GetType("GenuineInkCanvasSelectionEditingCaller.Caller", throwOnError: true)!;

var observed = (double[])callerType.GetMethod("Observe")!.Invoke(null, [value])!;
if (!observed.SequenceEqual([-10, 20, 300, 400, 1, 2, 30, 40, 0]))
{
    Console.Error.WriteLine("Unexpected official-reference caller observation.");
    return 1;
}

callerType.GetMethod("Replace")!.Invoke(null, [value, replacement, true]);
if (value.OldRectangle != oldRectangle || value.NewRectangle != replacement || !value.Cancel)
{
    Console.Error.WriteLine("Official-reference caller mutation did not round-trip.");
    return 1;
}

var sender = new object();
object? observedSender = null;
InkCanvasSelectionEditingEventArgs? observedValue = null;
InkCanvasSelectionEditingEventHandler handler = (actualSender, actualValue) =>
{
    observedSender = actualSender;
    observedValue = actualValue;
};
callerType.GetMethod("Invoke")!.Invoke(null, [handler, sender, value]);
if (!ReferenceEquals(sender, observedSender) || !ReferenceEquals(value, observedValue))
{
    Console.Error.WriteLine("Official-reference delegate invocation lost identity.");
    return 1;
}

Console.WriteLine("PASS official WPF 10.0.13 reference caller bound to candidate");
return 0;

using System.Reflection;
using System.Runtime.Loader;
using System.Windows;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: Host <genuine-reference-compiled-caller.dll>");
    return 64;
}

var constructor = typeof(HwndDpiChangedEventArgs).GetConstructor(
    BindingFlags.Instance | BindingFlags.NonPublic,
    null,
    [typeof(DpiScale), typeof(DpiScale), typeof(Rect)],
    null)!;
var value = (HwndDpiChangedEventArgs)constructor.Invoke([
    new DpiScale(1.25, 1.5),
    new DpiScale(2, 2.5),
    new Rect(-10, 20, 300, 400),
]);
Assembly caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
Type callerType = caller.GetType("GenuineHwndDpiChangedCaller.Caller", throwOnError: true)!;
var observed = (double[])callerType.GetMethod("Observe")!.Invoke(null, [value])!;
if (!observed.SequenceEqual([1.25, 1.5, 2, 2.5, -10, 20, 300, 400]))
{
    Console.Error.WriteLine("Unexpected official-reference caller observation.");
    return 1;
}

var sender = new object();
var calls = 0;
HwndDpiChangedEventHandler handler = (actualSender, actualValue) =>
{
    if (ReferenceEquals(sender, actualSender) && ReferenceEquals(value, actualValue))
    {
        calls++;
    }
};
callerType.GetMethod("Invoke")!.Invoke(null, [handler, sender, value]);
if (calls != 1)
{
    Console.Error.WriteLine("Unexpected official-reference delegate invocation.");
    return 1;
}

Console.WriteLine("PASS official WPF 10.0.13 reference caller bound to candidate");
return 0;

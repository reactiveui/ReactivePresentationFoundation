using System.Reflection;
using System.Runtime.Loader;
using System.Windows.Input;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: Host <genuine-reference-compiled-caller.dll>");
    return 64;
}

var sender = new object();
var value = new KeyboardEventArgs(Keyboard.PrimaryDevice, int.MaxValue);
var calls = 0;
KeyboardEventHandler handler = (actualSender, actualValue) =>
{
    if (ReferenceEquals(sender, actualSender) && ReferenceEquals(value, actualValue))
    {
        calls++;
    }
};
Assembly caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
Type callerType = caller.GetType("GenuineKeyboardEventHandlerCaller.Caller", throwOnError: true)!;
callerType.GetMethod("Invoke")!.Invoke(null, [handler, sender, value]);
if (calls != 1)
{
    Console.Error.WriteLine("Unexpected official-reference delegate invocation.");
    return 1;
}

Console.WriteLine("PASS official WPF 10.0.13 reference caller bound to candidate");
return 0;

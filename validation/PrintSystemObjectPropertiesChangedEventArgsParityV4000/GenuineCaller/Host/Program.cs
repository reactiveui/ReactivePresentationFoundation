using System.Collections.Specialized;
using System.Reflection;
using System.Runtime.Loader;
using System.Printing;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: Host <genuine-reference-compiled-caller.dll>");
    return 64;
}

var names = new StringCollection { "QueueStatus", "Location" };
var carrier = new PrintSystemObjectPropertiesChangedEventArgs(names);
Assembly caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
MethodInfo observe = caller.GetType("GenuinePrintSystemObjectPropertiesChangedCaller.Caller", throwOnError: true)!.GetMethod("Observe")!;
var observed = (StringCollection)observe.Invoke(null, [carrier])!;
if (!ReferenceEquals(names, observed) || observed.Count != 2)
{
    Console.Error.WriteLine("Unexpected official-reference caller observation.");
    return 1;
}

Console.WriteLine("PASS official WPF 10.0.13 reference caller bound to candidate");
return 0;

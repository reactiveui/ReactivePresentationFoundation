using System.Reflection;
using System.Runtime.Loader;
using System.Windows.Ink;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: Host <genuine-reference-compiled-caller.dll>");
    return 64;
}

_ = typeof(PropertyDataChangedEventArgs);
Assembly caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
MethodInfo exercise = caller.GetType("PropertyDataChangedEventParityV3993.GenuineCaller.Caller", throwOnError: true)!.GetMethod("Exercise")!;
string observation = (string)exercise.Invoke(null, null)!;
const string expected = "01234567-89ab-cdef-0123-456789abcdef|True|True|True|True";
if (!string.Equals(observation, expected, StringComparison.Ordinal))
{
    Console.Error.WriteLine($"Unexpected observation: {observation}");
    return 1;
}

Console.WriteLine(observation);
return 0;

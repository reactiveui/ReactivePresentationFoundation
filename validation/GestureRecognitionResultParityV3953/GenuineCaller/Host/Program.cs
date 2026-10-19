using System.Reflection;
using System.Runtime.Loader;
using System.Windows.Ink;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: Host <genuine-reference-compiled-caller.dll>");
    return 64;
}

ConstructorInfo constructor = typeof(GestureRecognitionResult).GetConstructor(
    BindingFlags.Instance | BindingFlags.NonPublic,
    null,
    [typeof(RecognitionConfidence), typeof(ApplicationGesture)],
    null)!;
object carrier = constructor.Invoke([(RecognitionConfidence)(-17), (ApplicationGesture)int.MaxValue]);
Assembly caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
MethodInfo observe = caller.GetType("GenuineGestureRecognitionResultCaller.Caller", throwOnError: true)!.GetMethod("Observe")!;
int[] observed = (int[])observe.Invoke(null, [carrier])!;
if (observed.Length != 2 || observed[0] != -17 || observed[1] != int.MaxValue)
{
    Console.Error.WriteLine($"Unexpected observation: {string.Join(',', observed)}");
    return 1;
}

Console.WriteLine("PASS: official WPF 10.0.13 REF-compiled caller bound to candidate and read both properties");
return 0;

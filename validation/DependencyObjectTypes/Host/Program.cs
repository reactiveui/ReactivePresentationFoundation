using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Use <runtime-directory> <genuine-reference-fixture.dll>.");
var runtime = Path.GetFullPath(args[0]);
var context = new AssemblyLoadContext("RpfDependencyObjectTypes");
context.Resolving += (_, name) =>
{
    var path = Path.Combine(runtime, name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
context.LoadFromAssemblyPath(Path.Combine(runtime, "WindowsBase.dll"));
var fixture = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
var calls = fixture.GetType("DependencyObjectTypesFixture.PublicCalls", true)!;
var failed = 0;
foreach (var method in calls.GetMethods(BindingFlags.Public | BindingFlags.Static).OrderBy(x => x.Name, StringComparer.Ordinal))
{
    try
    {
        var result = (string)method.Invoke(null, null)!;
        Console.WriteLine(result);
        if (!JsonElement.Parse(result).GetProperty("coherent").GetBoolean()) failed++;
    }
    catch (Exception error)
    {
        var actual = error is TargetInvocationException { InnerException: { } inner } ? inner : error;
        Console.WriteLine(JsonSerializer.Serialize(new { name = method.Name, supported = false, coherent = false, errorType = actual.GetType().FullName, actual.Message }));
        failed++;
    }
}
return failed == 0 ? 0 : 1;

using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using RPF.Wpf.Compatibility;

if (args.Length != 3)
{
    throw new ArgumentException("Use <actual-runtime-directory> <unchanged-fixture-assembly> <expected-dp-null-parameter>.");
}

var runtime = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    var path = Path.Combine(runtime, name.Name + ".dll");
    return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
};
var fixturePath = Path.GetFullPath(args[1]);
if (Path.GetDirectoryName(fixturePath) != runtime)
{
    throw new ArgumentException("Stage the unchanged fixture beside the guarded actual runtime.");
}

var result = WpfCompatibilityHost.Run(fixturePath, "DependencyObjectCallContracts.Caller", "Run");
var context = AssemblyLoadContext.All.Single(c => c != AssemblyLoadContext.Default && c.Assemblies.Any(a => a.Location == fixturePath));
var windowsBase = context.Assemblies.Single(a => a.GetName().Name == "RPF.WindowsBase");
var targetType = windowsBase.GetType("System.Windows.DependencyObject", throwOnError: true)!;
var propertyType = windowsBase.GetType("System.Windows.DependencyProperty", throwOnError: true)!;
var keyType = windowsBase.GetType("System.Windows.DependencyPropertyKey", throwOnError: true)!;
var target = Activator.CreateInstance(targetType)!;
var observations = new List<object>();
var coherent = result == 31 && windowsBase.Location == Path.Combine(runtime, "RPF.WindowsBase.dll");
foreach (var name in new[] { "GetValue", "ReadLocalValue", "SetValue", "SetCurrentValue", "ClearValue", "CoerceValue" })
{
    var hasValue = name is "SetValue" or "SetCurrentValue";
    Check(name, hasValue ? [propertyType, typeof(object)] : [propertyType], hasValue ? [null, 0] : [null], args[2]);
}
Check("SetValue", [keyType, typeof(object)], [null, 0], "key");
Check("ClearValue", [keyType], [null], "key");
Console.WriteLine(JsonSerializer.Serialize(new { fixture = fixturePath, result, privateContext = context.Name, actualWindowsBase = windowsBase.Location, nullParameterObservations = observations, coherent }));
return coherent ? 0 : 1;

void Check(string name, Type[] parameters, object?[] values, string expected)
{
    string? actual = null;
    try
    {
        targetType.GetMethod(name, parameters)!.Invoke(target, values);
    }
    catch (TargetInvocationException error) when (error.InnerException is ArgumentNullException argument)
    {
        actual = argument.ParamName;
    }

    var valid = actual == expected;
    coherent &= valid;
    observations.Add(new { method = name, parameterType = parameters[0].FullName, expected, actual, coherent = valid });
}

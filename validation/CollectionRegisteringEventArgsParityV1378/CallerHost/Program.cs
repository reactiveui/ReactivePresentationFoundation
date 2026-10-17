using System.Collections;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;

if (args.Length != 1) throw new ArgumentException("Pass unchanged genuine compiled caller DLL.");
var directory = AppContext.BaseDirectory;
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    var path = Path.Combine(directory, name.Name + ".dll");
    return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
};
foreach (var name in new[] { "WindowsBase", "RPF.WindowsBase", "RPF.Core", "PresentationCore", "System.Xaml", "PresentationFramework" })
{
    var path = Path.Combine(directory, name + ".dll");
    if (!File.Exists(path)) throw new FileNotFoundException("Physical candidate closure required", path);
    var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
    Console.WriteLine($"PHYSICAL {assembly.FullName} {assembly.Location} SHA256={Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))}");
}
var pf = AssemblyLoadContext.Default.Assemblies.Single(a => a.GetName().Name == "PresentationFramework");
var type = pf.GetType("System.Windows.Data.CollectionRegisteringEventArgs", true)!;
var constructor = type.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(IEnumerable), typeof(object) }, null)!;
if (!constructor.IsAssembly || type.GetConstructors().Length != 0) throw new InvalidOperationException("Constructor accessibility mismatch.");
var callerPath = Path.GetFullPath(args[0]);
Console.WriteLine($"CALLER {callerPath} SHA256={Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(callerPath)))}");
var caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(callerPath);
var verify = caller.GetType("CollectionRegisteringReferenceCaller", true)!.GetMethod("Verify")!;
foreach (var collection in new IEnumerable?[] { null, new NeverEnumerated(), Array.Empty<object>() })
foreach (var parent in new object?[] { null, new object() })
{
    var value = constructor.Invoke(new object?[] { collection, parent });
    verify.Invoke(null, new[] { value, collection, parent });
}
Console.WriteLine("PASS unchanged genuine caller public getters, nulls and lazy collection identity");
sealed class NeverEnumerated : IEnumerable
{
    public IEnumerator GetEnumerator() => throw new InvalidOperationException("Collection must never be enumerated.");
}

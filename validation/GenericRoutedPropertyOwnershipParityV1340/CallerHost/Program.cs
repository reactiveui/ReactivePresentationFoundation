using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;

if (args.Length != 1) throw new ArgumentException("Pass the unchanged old-PC or official-PF caller DLL path.");
var directory = AppContext.BaseDirectory;
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    var path = Path.Combine(directory, name.Name + ".dll");
    return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
};
var pf = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(directory, "PresentationFramework.dll"));
var pc = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(directory, "PresentationCore.dll"));
foreach (var name in new[] { "System.Windows.RoutedPropertyChangedEventArgs`1", "System.Windows.RoutedPropertyChangedEventHandler`1" })
{
    var canonical = pf.GetType(name, true)!;
    if (canonical.Assembly != pf || pc.GetType(name, true) != canonical) throw new InvalidOperationException("Wrong physical owner/forwarder: " + name);
    Console.WriteLine($"RESOLVED {name}: {canonical.Assembly.FullName} at {canonical.Assembly.Location}");
}
var callerPath = Path.GetFullPath(args[0]);
Console.WriteLine($"CALLER {callerPath} SHA256={Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(callerPath)))}");
var caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(callerPath);
caller.GetType("RoutedPropertyTypedDispatchReferenceCaller", true)!.GetMethod("Verify")!.Invoke(null, null);
Console.WriteLine("PASS unchanged caller construction, closed delegates, derived protected dispatch, multicast/errors and real route");

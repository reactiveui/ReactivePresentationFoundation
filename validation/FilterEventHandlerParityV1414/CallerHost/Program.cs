using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;

if (args.Length != 1) throw new ArgumentException("Pass the unchanged genuine-reference caller DLL path.");
var directory = AppContext.BaseDirectory;
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    var path = Path.Combine(directory, name.Name + ".dll");
    return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
};
foreach (var name in new[] { "RPF.Core", "RPF.WindowsBase", "WindowsBase", "System.Xaml", "PresentationCore", "PresentationFramework" })
{
    var path = Path.Combine(directory, name + ".dll");
    var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
    if (Path.GetFullPath(assembly.Location) != Path.GetFullPath(path)) throw new InvalidOperationException("Wrong physical module: " + name);
    Console.WriteLine($"MODULE {assembly.FullName} {assembly.Location} SHA256={Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))}");
}
var pf = AssemblyLoadContext.Default.Assemblies.Single(a => a.GetName().Name == "PresentationFramework");
var callback = pf.GetType("System.Windows.Data.FilterEventHandler", true)!;
if (callback.Assembly != pf) throw new InvalidOperationException("Wrong callback owner.");
var callerPath = Path.GetFullPath(args[0]);
Console.WriteLine($"CALLER {callerPath} SHA256={Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(callerPath)))}");
var caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(callerPath);
caller.GetType("FilterEventHandlerReferenceCaller", true)!.GetMethod("Verify")!.Invoke(null, null);
Console.WriteLine("PASS typed filter delegate invocation: sender/args identity, nulls, mutable acceptance, multicast, original exceptions and ownership. No collection filtering integration claim.");

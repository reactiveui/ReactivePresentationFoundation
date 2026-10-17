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
var physicalPath = Path.Combine(directory, "PresentationFramework.dll");
var pf = AssemblyLoadContext.Default.LoadFromAssemblyPath(physicalPath);
var callback = pf.GetType("System.Windows.Data.UpdateSourceExceptionFilterCallback", true)!;
if (callback.Assembly != pf || Path.GetFullPath(callback.Assembly.Location) != Path.GetFullPath(physicalPath)) throw new InvalidOperationException("Wrong physical callback owner.");
Console.WriteLine($"RESOLVED {callback.FullName}: {pf.FullName} at {pf.Location}");
var callerPath = Path.GetFullPath(args[0]);
Console.WriteLine($"CALLER {callerPath} SHA256={Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(callerPath)))}");
var caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(callerPath);
caller.GetType("UpdateSourceExceptionFilterReferenceCaller", true)!.GetMethod("Verify")!.Invoke(null, null);
Console.WriteLine("PASS unchanged genuine-reference typed callback, nulls, reference identity, multicast return and original exception propagation. Binding engine integration is outside scope.");

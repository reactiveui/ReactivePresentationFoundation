using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var path = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (_, name) => name.Name == "PresentationFramework" ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
Run(path, args[1]);

[MethodImpl(MethodImplOptions.NoInlining)]
static void Run(string path, string output)
{
    var rows = Caller.Observe();
    var assembly = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "PresentationFramework");
    if (assembly.Location != path) throw new InvalidOperationException("Unexpected runtime assembly path.");
    File.WriteAllText(output, JsonSerializer.Serialize(new { path = assembly.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = assembly.ManifestModule.ModuleVersionId, callerPath = typeof(Caller).Assembly.Location, callerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(typeof(Caller).Assembly.Location))), rows }, new JsonSerializerOptions { WriteIndented = true }));
}

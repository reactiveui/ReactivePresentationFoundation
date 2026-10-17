using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

string callerPath = Path.GetFullPath(args[0]);
string runtimeDirectory = Path.GetDirectoryName(callerPath)!;
AssemblyLoadContext.Default.Resolving += (_, name) => File.Exists(Path.Combine(runtimeDirectory,name.Name + ".dll")) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(runtimeDirectory,name.Name + ".dll")) : null;
try
{
    AssemblyLoadContext.Default.LoadFromAssemblyPath(callerPath).EntryPoint!.Invoke(null,null);
}
catch (Exception error)
{
    Console.Error.WriteLine(JsonSerializer.Serialize(new { fatal = error.ToString() }));
    Environment.ExitCode = 1;
}
finally
{
    string[] wanted = ["PresentationCore", "WindowsBase", "System.Xaml", "DirectWriteForwarder", "KeyTimeParity.CanonicalCaller.v134", "KeyTimeParity.OracleHost.v134"];
    Console.Error.WriteLine(JsonSerializer.Serialize(new { role = "Observed loaded identities after public caller", assemblies = AssemblyLoadContext.Default.Assemblies.Where(a => wanted.Contains(a.GetName().Name,StringComparer.Ordinal)).Select(a => new { identity = a.FullName, path = a.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(a.Location))), mvid = a.ManifestModule.ModuleVersionId }).ToArray() },new JsonSerializerOptions { WriteIndented = true }));
}

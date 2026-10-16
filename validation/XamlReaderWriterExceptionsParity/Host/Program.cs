using System.Reflection;
using System.Runtime.Loader;

var actor = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
var caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
if (args.Length > 2) File.WriteAllText(args[2], System.Text.Json.JsonSerializer.Serialize(new[] { actor, caller }.Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId, sha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(a.Location))) }), new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
try
{
    caller.EntryPoint!.Invoke(null, new object[] { Array.Empty<string>() });
}
catch (TargetInvocationException error) when (error.InnerException is not null)
{
    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw();
}

using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
if (args[0] == "compare")
{
    using var expected = JsonDocument.Parse(File.ReadAllText(args[1]));
    using var actual = JsonDocument.Parse(File.ReadAllText(args[2]));
    var left = expected.RootElement.GetProperty("rows");
    var right = actual.RootElement.GetProperty("rows");
    bool passed = left.GetRawText() == right.GetRawText();
    Console.WriteLine(JsonSerializer.Serialize(new { passed, expectedRows = left.GetArrayLength(), actualRows = right.GetArrayLength(), scope = "All genuine public observations, no row filtering" }));
    Environment.ExitCode = passed ? 0 : 1;
    return;
}
using var context = new IsolatedContext(Path.GetFullPath(args[0]));
try
{
    var caller = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
    using var reflectionScope = context.EnterContextualReflection();
    var rows = caller.GetType("Calls")!.GetMethod("Observe")!.Invoke(null, null);
    var assembly = context.Assemblies.Single(a => a.GetName().Name == "PresentationFramework");
    File.WriteAllText(args[2], JsonSerializer.Serialize(new { scope = "Public canonical typed caller; no private inspection", path = assembly.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))), mvid = assembly.ManifestModule.ModuleVersionId, callerPath = caller.Location, callerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(caller.Location))), rows }, new JsonSerializerOptions { WriteIndented = true }));
}
catch (Exception error)
{
    File.WriteAllText(args[2], JsonSerializer.Serialize(new { status = "blocked", scope = "Public canonical typed caller; no private inspection", actor = args[0], error = error.ToString() }, new JsonSerializerOptions { WriteIndented = true }));
    Environment.ExitCode = 2;
}
sealed class IsolatedContext(string directory) : AssemblyLoadContext(isCollectible: true), IDisposable
{
    protected override Assembly? Load(AssemblyName name) { var file = Path.Combine(directory, name.Name + ".dll"); return File.Exists(file) ? LoadFromAssemblyPath(file) : null; }
    public void Dispose() => Unload();
}

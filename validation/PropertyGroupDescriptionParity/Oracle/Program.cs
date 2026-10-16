using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var paths = Directory.GetFiles(Path.GetFullPath(args[0]), "*.dll", SearchOption.AllDirectories).Append(Path.GetFullPath(args[1])).ToArray();
var pins = paths.Select(path => new { path, sha256 = Hash(path), mvid = Mvid(path) }).ToArray();
var context = new ProbeContext(Path.GetFullPath(args[0]));
var caller = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
using var contextualReflection = context.EnterContextualReflection();
var rows = (string[])caller.GetType("Calls")!.GetMethod("Run")!.Invoke(null, null)!;
if (args.Length > 3) File.WriteAllText(args[3], JsonSerializer.Serialize(caller.GetType("Calls")!.GetProperty("FailureDetails")!.GetValue(null), new JsonSerializerOptions { WriteIndented = true }));
foreach (var pin in pins)
{
    var loaded = context.Assemblies.SingleOrDefault(assembly => assembly.Location == pin.path);
    if (loaded is null) continue;
    if (loaded.ManifestModule.ModuleVersionId != pin.mvid || Hash(pin.path) != pin.sha256) throw new InvalidOperationException("Genuine oracle runtime identity mismatch: " + pin.path);
}
if (args.Length > 2) File.WriteAllText(args[2], JsonSerializer.Serialize(new { scope = "Genuine public oracle; native-blocked path rows retained, all prebound DLL SHA/MVID/paths asserted against runtime loaded assemblies", pins, loaded = context.Assemblies.Select(a=>new { path=a.Location,mvid=a.ManifestModule.ModuleVersionId }), count = rows.Length }, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine(JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Guid Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid); }
sealed class ProbeContext(string root) : AssemblyLoadContext(true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(root, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}

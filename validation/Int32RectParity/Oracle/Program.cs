using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
var context = new ProbeContext(Path.GetFullPath(args[0]));
var caller = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
using var contextualReflection = context.EnterContextualReflection();
var rows = (string[])caller.GetType("Calls")!.GetMethod("Run")!.Invoke(null, null)!;
Console.WriteLine(JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
if (args.Length > 2)
{
    var type = context.Assemblies.Single(a => a.GetName().Name == "WindowsBase").GetType("System.Windows.Int32Rect")!;
    File.WriteAllText(args[2], JsonSerializer.Serialize(new { rowCount = rows.Length, int32RectTypeAttributes = type.Attributes.ToString(), int32RectIsSerializable = typeof(Type).GetProperty("IsSerializable")!.GetValue(type), assemblies = context.Assemblies.Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId, sha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(a.Location))) }).ToArray() }, new JsonSerializerOptions { WriteIndented = true }));
}
sealed class ProbeContext(string root) : AssemblyLoadContext(true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(root, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}

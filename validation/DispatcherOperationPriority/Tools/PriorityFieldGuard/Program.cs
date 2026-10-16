using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
if (args is not [var before, var after, var output]) throw new ArgumentException("Use BEFORE-RUNTIME AFTER-RUNTIME NEWREPORT");
var observations = new List<object>();
using var first = new Context(before);
using var second = new Context(after);
foreach (var name in new[] { "System.Windows.Threading.DispatcherOperation", "System.Windows.Threading.Dispatcher" })
{
    var beforeType = first.Assembly.GetType(name, true)!;
    var afterType = second.Assembly.GetType(name, true)!;
    const BindingFlags Instances = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    var left = beforeType.GetFields(Instances).Select(Snapshot).OrderBy(row => row.Name).ToArray();
    var right = afterType.GetFields(Instances).Select(Snapshot).OrderBy(row => row.Name).ToArray();
    var accepted = name.EndsWith(".DispatcherOperation", StringComparison.Ordinal)
        ? left.Select(row => row.Name == "<Priority>k__BackingField" ? row with { Name = "_priority", Type = "System.Int32", Attributes = "Private" } : row).OrderBy(row => row.Name).ToArray()
        : left;
    if (!accepted.SequenceEqual(right)) throw new InvalidOperationException("Instance fields changed beyond the existing priority slot: " + name);
    if (left.Length != right.Length) throw new InvalidOperationException("Instance field count grew.");
    observations.Add(new { name, instanceFieldsBefore = left, instanceFieldsAfter = right, count = left.Length });
}
var constants = second.Assembly.GetType("System.Windows.Threading.DispatcherOperation", true)!
    .GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(field => field.Name == "PriorityChanging").ToArray();
if (constants.Length != 1 || !constants[0].IsLiteral || (int)constants[0].GetRawConstantValue()! != -1)
    throw new InvalidOperationException("Private marker is not the expected static literal.");
using var report = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
JsonSerializer.Serialize(report, new { passed = true, runtime = Environment.Version.ToString(), first.Directory, beforeHash = Hash(first.Assembly.Location),
    afterDirectory = second.Directory, afterHash = Hash(second.Assembly.Location), observations,
    limitation = "Declared instance field names/types/attributes/count only; no object-size/IL/NRT/CPU equality claim. Private static literal is intentional." }, new JsonSerializerOptions { WriteIndented = true });
report.Flush(true);
return 0;
static FieldRow Snapshot(FieldInfo field) => new(field.Name, field.FieldType.FullName!, field.Attributes.ToString());
static string Hash(string path) { using var file = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant(); }
internal sealed record FieldRow(string Name, string Type, string Attributes);
internal sealed class Context : AssemblyLoadContext, IDisposable
{
    internal string Directory { get; }
    internal Assembly Assembly { get; }
    internal Context(string directory) : base(isCollectible: true)
    {
        Directory = Path.GetFullPath(directory);
        Assembly = LoadFromAssemblyPath(Path.Combine(Directory, "RPF.WindowsBase.dll"));
    }
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(Directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
    public void Dispose() => Unload();
}

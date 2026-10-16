using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args[0] == "record")
{
    var actor = Path.GetFullPath(args[1]);
    var runner = Path.GetFullPath(args[2]);
    var snapshot = Path.GetFullPath(args[3]);
    Directory.CreateDirectory(snapshot);
    var rows = new List<object>();
    foreach (var file in Directory.GetFiles(actor).Where(p => Path.GetExtension(p) is ".dll" or ".pdb"))
    {
        var copy = Path.Combine(runner, Path.GetFileName(file));
        if (!File.Exists(copy)) continue;
        var originalHash = Hash(file);
        if (Hash(copy) != originalHash) throw new InvalidOperationException("Prelaunch actor/runner byte mismatch: " + copy);
        var saved = Path.Combine(snapshot, Path.GetFileName(file));
        File.Copy(file, saved, true);
        rows.Add(new { source = file, runtime = copy, snapshot = saved, sha256 = originalHash, mvid = Path.GetExtension(file) == ".dll" ? Mvid(file) : null });
    }
    foreach (var file in Directory.GetFiles(Path.GetFullPath(args[5]), "BooleanToVisibilityConverter.Genuine.*").Where(p => Path.GetExtension(p) is ".dll" or ".pdb"))
    {
        var copy = Path.Combine(runner, Path.GetFileName(file));
        if (!File.Exists(copy) || Hash(copy) != Hash(file)) throw new InvalidOperationException("Unchanged canonical-reference caller copy mismatch: " + copy);
        var saved = Path.Combine(snapshot, Path.GetFileName(file));
        File.Copy(file, saved, true);
        rows.Add(new { source = file, runtime = copy, snapshot = saved, sha256 = Hash(file), mvid = Path.GetExtension(file) == ".dll" ? Mvid(file) : null });
    }
    File.WriteAllText(args[4], JsonSerializer.Serialize(new { rows }, new JsonSerializerOptions { WriteIndented = true }));
    return;
}
using var manifest = JsonDocument.Parse(File.ReadAllText(args[1]));
foreach (var row in manifest.RootElement.GetProperty("rows").EnumerateArray())
{
    var expected = row.GetProperty("sha256").GetString();
    foreach (var key in new[] { "source", "runtime", "snapshot" })
    {
        var file = row.GetProperty(key).GetString()!;
        if (Hash(file) != expected) throw new InvalidOperationException("Postrestore byte mismatch: " + file);
    }
}
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, scope = "Independent actor, prelaunch snapshots and runner exact DLL/PDB hashes restored after collection" }));

static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
static string Mvid(string path)
{
    using var pe = new PEReader(File.OpenRead(path));
    var metadata = pe.GetMetadataReader();
    return metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString();
}

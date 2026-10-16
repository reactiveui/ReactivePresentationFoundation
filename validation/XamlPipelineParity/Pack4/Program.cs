using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Usage: Pack4 REPOSITORY NEW_OUTPUT_DIRECTORY");
var root = Path.GetFullPath(args[0]);
var output = Path.GetFullPath(args[1]);
if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Packaging never overwrites an existing output: " + output);
var pins = new[]
{
    new Pin("OracleV2", "validation/XamlNodePipelineParity/SupplementalV2/records", "346cde34-4bd9-4f58-be67-a44deb6478fd", "aa60d3e9900ce8f56207c34a8086444ce773976736138728fe4a37738f69a61f", "6dd97a60604f363643bfac756269f5b2df986e4bcbf1ac3eacc13f53ebc29b59", 119),
    new Pin("Oracle", "validation/XamlBackgroundReaderParity/records", "a5cbecac-caa3-474a-aa99-3eaec273db85", "341e8b3611ab585083476ee0e38eae57017f747fe914052109f5662bd6024725", "33bbd0a52d895856955eaf37ec115e0c453993869067bbf7f27e3065cbfbe8d6", 25),
    new Pin("SupplementV2", "validation/XamlBackgroundReaderParity/records/supplement-v2", "5315d802-0655-4848-8fc9-7e5b4060892b", "da83e410375bc41ef7539101626b973a15d3a6e4a959e48ac454c16530340de0", "4a5ef1705e8bc895b3165f2f350181189e4bfbf35d721b2105d3a397800eadfe", 10),
    new Pin("SupplementV3", "validation/XamlBackgroundReaderParity/records/supplement-v3", "a7a603af-19c1-45a1-a7fd-28a77206e428", "205e0cd470dfa5c39538222961ed378d7ab6e3a058036ef6ee1a93e6d39b313a", "d911f322f7a6c6d6a8f993f45db34a4fabd0fa74e74a81dec667078a41b000b3", 12),
};
var inputs = pins.SelectMany(pin => new[] { pin.name + ".dll.gz", pin.name + ".pdb.gz", pin.name + ".deps.json", pin.name + ".runtimeconfig.json" }.Select(name => Path.Combine(root, pin.records, "frozen-caller", name)).Append(Path.Combine(root, pin.records, "oracle-10.0.12.json"))).Distinct().Order(StringComparer.Ordinal).ToArray();
var before = inputs.ToDictionary(path => path, Hash);
Directory.CreateDirectory(output);
var callers = Path.Combine(output, "callers");
var oracles = Path.Combine(output, "oracles");
Directory.CreateDirectory(callers);
Directory.CreateDirectory(oracles);
foreach (var pin in pins)
{
    var source = Path.Combine(root, pin.records, "frozen-caller");
    foreach (var extension in new[] { ".dll", ".pdb" })
    {
        using var compressed = new GZipStream(File.OpenRead(Path.Combine(source, pin.name + extension + ".gz")), CompressionMode.Decompress);
        using var target = new FileStream(Path.Combine(callers, pin.name + extension), FileMode.CreateNew);
        compressed.CopyTo(target);
    }
    foreach (var extension in new[] { ".deps.json", ".runtimeconfig.json" }) File.Copy(Path.Combine(source, pin.name + extension), Path.Combine(callers, pin.name + extension), false);
    var dll = Path.Combine(callers, pin.name + ".dll");
    var pdb = Path.Combine(callers, pin.name + ".pdb");
    using var pe = new PEReader(File.OpenRead(dll));
    var metadata = pe.GetMetadataReader();
    if (Hash(dll) != pin.dllSha256 || metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString() != pin.mvid || Hash(pdb) != pin.pdbSha256) throw new InvalidDataException("Frozen caller DLL/PDB/MVID anchor mismatch: " + pin.name);
    using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
    var id = symbols.GetMetadataReader().DebugMetadataHeader!.Id;
    var codeViews = pe.ReadDebugDirectory().Where(entry => entry.Type == DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).ToArray();
    if (codeViews.Length != 1 || codeViews[0].Guid != new Guid(id.AsSpan(0, 16))) throw new InvalidDataException("Portable PDB does not match caller debug identity: " + pin.name);
    var oracleSource = Path.Combine(root, pin.records, "oracle-10.0.12.json");
    using var oracle = JsonDocument.Parse(File.ReadAllText(oracleSource));
    var rows = pin.name == "OracleV2" ? oracle.RootElement : oracle.RootElement.GetProperty("rows");
    if (rows.EnumerateObject().Count() != pin.rows) throw new InvalidDataException("Frozen JSON row count: " + pin.name);
    File.Copy(oracleSource, Path.Combine(oracles, pin.name + ".json"), false);
}
if (before.Any(pair => Hash(pair.Key) != pair.Value)) throw new InvalidDataException("Source capsule changed during packaging.");
var payload = Directory.GetFiles(output, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToDictionary(path => Path.GetRelativePath(output, path), Hash);
File.WriteAllText(Path.Combine(output, "receipt.json"), JsonSerializer.Serialize(new { pins, inputBefore = before, inputAfter = inputs.ToDictionary(path => path, Hash), payload, sourceUnchanged = true }, new JsonSerializerOptions { WriteIndented = true }));
ZipFile.CreateFromDirectory(callers, Path.Combine(output, "callers.zip"), CompressionLevel.SmallestSize, false);
foreach (var path in Directory.GetFiles(output, "*", SearchOption.AllDirectories))
{
    File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);
    if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
}
if (!OperatingSystem.IsWindows()) foreach (var path in Directory.GetDirectories(output).Append(output)) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
Console.WriteLine(JsonSerializer.Serialize(new { output, callers, rows = pins.Sum(pin => pin.rows), sourceUnchanged = true }));
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
sealed record Pin(string name, string records, string mvid, string dllSha256, string pdbSha256, int rows);

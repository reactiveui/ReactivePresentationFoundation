using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

const string Root = "/workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity/SupplementV145";
const string Caller = "XamlXmlWriterParity.GenericSupplementV145";
string Hash(string p) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Require(bool b, string m) { if (!b) throw new InvalidOperationException(m); }
JsonObject Read(string p) => JsonNode.Parse(File.ReadAllText(p))!.AsObject();
void Save(string p, JsonNode value) { using var f = new FileStream(p, FileMode.CreateNew); JsonSerializer.Serialize(f, value, new JsonSerializerOptions { WriteIndented = true }); }
if (args.Length == 1 && args[0] == "seal")
{
    var history = Read(Root + "/frozen/manifest.json");
    var files = new JsonObject();
    foreach (string p in Directory.GetFiles(Root + "/frozen", "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        files[Path.GetRelativePath(Root + "/frozen", p)] = Hash(p);
    var originals = new JsonObject();
    foreach (var p in history["originals"]!.AsObject())
        if (!p.Key.EndsWith(".mjs", StringComparison.Ordinal)) originals[p.Key] = Hash(p.Key);
    foreach (string p in Directory.GetFiles(Root + "/Verify", "*", SearchOption.AllDirectories).Where(p => !p.Contains("/obj/") && !p.Contains("/bin/") && (p.EndsWith(".cs") || p.EndsWith(".csproj")))) originals[p] = Hash(p);
    Save(Root + "/frozen/manifest-csharp.json", new JsonObject { ["Format"] = "XamlXmlWriterParity.GenericSupplementV145.csharp.v1", ["CallerName"] = Caller, ["EntryPoint"] = "XamlXmlWriterParityV145.Program.Collect", ["RowCount"] = 16, ["files"] = files, ["originals"] = originals, ["runtimeSources"] = history["runtimeSources"]!.DeepClone() });
    Console.WriteLine(Hash(Root + "/frozen/manifest-csharp.json"));
    return;
}
Require(args.Length == 1 && Path.IsPathFullyQualified(args[0]), "Provide an absolute fresh receipt prefix.");
string prefix = args[0];
var manifest = Read(Root + "/frozen/manifest-csharp.json");
void Check()
{
    foreach (var p in manifest["files"]!.AsObject()) Require(Hash(Root + "/frozen/" + p.Key) == p.Value!.GetValue<string>(), "Frozen file changed: " + p.Key);
    foreach (var p in manifest["originals"]!.AsObject()) Require(Hash(p.Key) == p.Value!.GetValue<string>(), "Source/input changed: " + p.Key);
}
Check();
var frozen = Read(Root + "/frozen/identity.json");
string dll = Root + "/frozen/callers/" + Caller + ".dll";
string pdb = Path.ChangeExtension(dll, ".pdb");
using (var pe = new PEReader(File.OpenRead(dll)))
using (var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb)))
{
    var md = pe.GetMetadataReader();
    Require(md.GetGuid(md.GetModuleDefinition().Mvid).ToString() == frozen["Caller"]!["Mvid"]!.GetValue<string>(), "Frozen MVID mismatch.");
    var cv = pe.ReadDebugDirectory().Where(d => d.Type == DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single();
    var sym = symbols.GetMetadataReader();
    var id = sym.DebugMetadataHeader!.Id;
    Require(cv.Age == 1 && cv.Guid == new Guid(id.AsSpan(0, 16)) && Convert.ToHexStringLower(id.AsSpan()) == frozen["PdbId"]!.GetValue<string>(), "DLL/PDB CodeView identity mismatch.");
    int i = 0;
    foreach (var handle in sym.Documents)
    {
        var d = sym.GetDocument(handle); string name = sym.GetString(d.Name), checksum = Convert.ToHexStringLower(sym.GetBlobBytes(d.Hash));
        Require(sym.GetGuid(d.HashAlgorithm).ToString() == "8829d00f-11b8-4213-878b-770e8597ac16" && Hash(name) == checksum && Hash(Root + "/frozen/documents/" + i + ".cs.txt") == checksum, "Frozen source/PDB checksum mismatch."); i++;
    }
    Require(i == frozen["Documents"]!.AsArray().Count, "Frozen document count changed.");
}
string runtime = prefix + "-runtime";
Require(!Directory.Exists(runtime), "Fresh runtime directory required.");
Directory.CreateDirectory(runtime);
foreach (string p in Directory.GetFiles(Root + "/frozen/callers")) File.Copy(p, Path.Combine(runtime, Path.GetFileName(p)));
foreach (var p in manifest["runtimeSources"]!.AsObject()) File.Copy(p.Value!.GetValue<string>(), Path.Combine(runtime, p.Key));
void Run(string mode, string output)
{
    Require(!File.Exists(output), "Fresh output required.");
    var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
    start.ArgumentList.Add(Path.Combine(runtime, Caller + ".dll")); start.ArgumentList.Add(mode); start.ArgumentList.Add(output);
    start.Environment["COMPlus_ReadyToRun"] = "0";
    using var child = Process.Start(start)!; var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
    bool done = child.WaitForExit(60000); if (!done) { child.Kill(true); child.WaitForExit(); }
    using (var file = new FileStream(output + ".stdout", FileMode.CreateNew)) using (var writer = new StreamWriter(file)) writer.Write(stdout.GetAwaiter().GetResult());
    using (var file = new FileStream(output + ".stderr", FileMode.CreateNew)) using (var writer = new StreamWriter(file)) writer.Write(stderr.GetAwaiter().GetResult());
    Require(done && child.ExitCode == 0, "Genuine public collector failed: " + stderr.Result);
}
Run("freeze", prefix + "-identity.json"); var fresh = Read(prefix + "-identity.json");
foreach (string k in new[] { "FullName", "Sha256", "Mvid", "FileVersion", "IsReference" }) Require(JsonNode.DeepEquals(fresh["Caller"]![k], frozen["Caller"]![k]), "Frozen caller identity changed: " + k);
foreach (string k in new[] { "DebugDirectory", "PdbId", "Documents" }) Require(JsonNode.DeepEquals(fresh[k], frozen[k]), "Frozen symbols/source identity changed: " + k);
Run("collect", prefix + "-observations.json");
var observation = Read(prefix + "-observations.json"); var expected = Read(Root + "/frozen/expected.json");
var rows = observation["Rows"]!.AsArray();
Require(observation["RowCount"]!.GetValue<int>() == 16 && rows.Count == 16 && rows.Select(r => r!["Id"]!.GetValue<string>()).Distinct().Count() == 16, "Sixteen unique rows required.");
Require(JsonNode.DeepEquals(StableErrors.Project(observation["Rows"]), StableErrors.Project(expected["Rows"])), "Stable complete public rows differ.");
Check();
Save(prefix + "-verification.json", new JsonObject { ["Pass"] = true, ["Rows"] = 16, ["Caller"] = fresh["Caller"]!.DeepClone(), ["FullRuntimeGuards"] = true, ["ExactTenKeyErrorProjection"] = true, ["ManifestSha256"] = Hash(Root + "/frozen/manifest-csharp.json") });
Console.WriteLine("PASS: 16 genuine public rows; immutable source/caller/PDB and full runtime guards.");

public static class StableErrors
{
    private static readonly string[] Keys = ["Type", "Message", "HResult", "ParamName", "ObjectName", "LineNumber", "LinePosition", "StackTrace", "Raw", "Inner"];
    public static JsonNode? Project(JsonNode? value)
    {
        if (value is JsonArray array) return new JsonArray(array.Select(Project).ToArray());
        if (value is not JsonObject obj) return value?.DeepClone();
        bool error = obj.Count == 10 && Keys.All(obj.ContainsKey);
        if (error)
        {
            bool Text(string k, bool nullable = false) => obj[k] is null ? nullable : obj[k] is JsonValue v && v.TryGetValue<string>(out _);
            bool Integer(string k, bool nullable = false) => obj[k] is null ? nullable : obj[k] is JsonValue v && v.TryGetValue<int>(out _);
            if (!Text("Type") || !Text("Message") || !Integer("HResult") || !Text("ParamName", true) || !Text("ObjectName", true) || !Integer("LineNumber", true) || !Integer("LinePosition", true) || !Text("StackTrace", true) || !Text("Raw") || !(obj["Inner"] is null || obj["Inner"] is JsonObject inner && inner.Count == 10 && Keys.All(inner.ContainsKey))) throw new InvalidDataException("Malformed exact ten-key typed error.");
        }
        var result = new JsonObject();
        foreach (var p in obj) if (!error || p.Key is not ("Raw" or "StackTrace")) result[p.Key] = Project(p.Value);
        return result;
    }
}

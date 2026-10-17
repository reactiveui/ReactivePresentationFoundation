using System.Security.Cryptography;
using System.Text.Json;
using System.IO.Compression;
using System.Reflection.PortableExecutable;
using System.Reflection.Metadata;

internal static class Reports
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    internal static void Write(string folder)
    {
        string repository = Path.GetFullPath(Path.Combine(folder, "../../.."));
        string[] dependencyNames = ["XamlReader.cs", "XamlSubreader.cs", "XamlReaderSettings.cs", "XamlXmlReaderSettings.cs", "XamlSchemaContext.cs", "XamlSchemaContext.Namespaces.cs", "XamlType.cs", "XamlType.Reflection.cs", "XamlMember.cs", "XamlMember.Reflection.cs", "XamlLanguage.cs", "XamlBufferNode.cs", "XamlParseException.cs", "Schema/XamlTypeName.cs"];
        File.WriteAllText(Path.Combine(folder, "dependency-source-pins.json"), JsonSerializer.Serialize(new
        {
            scope = "Read-only dependency design snapshot; these files were not modified or built by this work.",
            sources = dependencyNames.ToDictionary(p => "src/RPF.System.Xaml/" + p, p => Hash(Path.Combine(repository, "src/RPF.System.Xaml", p))),
            acceptedActor = new[] { "System.Xaml.dll", "System.Xaml.pdb", "WindowsBase.dll", "RPF.WindowsBase.dll" }.ToDictionary(p => "artifacts/xaml-schema-composed-v66/actor/" + p, p => Hash(Path.Combine(repository, "artifacts/xaml-schema-composed-v66/actor", p))),
        }, Options));
        using var metadata = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "canonical-10.0.13-metadata.json")));
        var t = metadata.RootElement.GetProperty("types")[0];
        var rows = new List<object>();
        foreach (var c in t.GetProperty("constructors").EnumerateArray()) rows.Add(new { kind = "constructor", signature = Signature(c), metadata = c.Clone() });
        foreach (var m in t.GetProperty("methods").EnumerateArray()) rows.Add(new { kind = "method", signature = Signature(m), metadata = m.Clone() });
        foreach (var p in t.GetProperty("properties").EnumerateArray()) rows.Add(new { kind = "property", signature = p.GetProperty("type").GetString() + " " + p.GetProperty("Name").GetString(), metadata = p.Clone() });
        File.WriteAllText(Path.Combine(folder, "canonical-declared-rows.json"), JsonSerializer.Serialize(new { type = t.GetProperty("name").GetString(), rowCount = rows.Count, rows }, Options));
        var reportPath = Path.Combine(folder, "canonical/genuine-public-oracle.json");
        using var report = JsonDocument.Parse(File.ReadAllText(reportPath));
        var expected = new Dictionary<string, object>();
        var streams = new Dictionary<string, object>();
        var managed = new Dictionary<string, object>();
        var blocked = new Dictionary<string, object>();
        var errors = new Dictionary<string, object>();
        foreach (var row in report.RootElement.GetProperty("rows").EnumerateObject())
        {
            var observation = row.Value.GetProperty("observation");
            if (row.Value.GetProperty("exitCode").GetInt32() != 0 || row.Value.GetProperty("timeout").GetBoolean() || observation.ValueKind != JsonValueKind.Object)
            {
                blocked.Add(row.Name, row.Value.Clone()); continue;
            }
            expected.Add(row.Name, observation.Clone());
            if (observation.GetProperty("status").GetString() == "managed-exception")
            {
                managed.Add(row.Name, observation.GetProperty("error").Clone()); continue;
            }
            var value = observation.GetProperty("value");
            if (value.TryGetProperty("nodes", out var nodes)) streams.Add(row.Name, nodes.Clone());
            if (value.TryGetProperty("readError", out var error) && error.ValueKind != JsonValueKind.Null) errors.Add(row.Name, error.Clone());
        }
        File.WriteAllText(Path.Combine(folder, "expected-public-observations.json"), JsonSerializer.Serialize(new { scope = "Verbatim public observations from the exact genuine caller; no inferred behavior for blocked cases.", originalReportSha256 = Hash(reportPath), expected }, Options));
        File.WriteAllText(Path.Combine(folder, "expected-public-node-streams.json"), JsonSerializer.Serialize(new { scope = "Verbatim emitted public node streams; constructor-path Base values retain the original absolute input URI. Preserve raw outputs separately when normalizing runtime paths in comparisons.", streams }, Options));
        File.WriteAllText(Path.Combine(folder, "coverage-summary.json"), JsonSerializer.Serialize(new { canonicalDeclaredRows = rows.Count, caseCount = expected.Count + blocked.Count, publicObservationCases = expected.Count, emittedStreamCases = streams.Count, constructorExceptions = managed, readErrors = errors, blockedCases = blocked }, Options));
        Console.WriteLine($"Canonical declared rows {rows.Count}; observed cases {expected.Count}; node-stream cases {streams.Count}; blocked cases {blocked.Count}.");
    }
    static string Signature(JsonElement m)
    {
        string result = m.GetProperty("result").ValueKind == JsonValueKind.Null ? "" : m.GetProperty("result").GetProperty("type").GetString() + " ";
        return result + m.GetProperty("Name").GetString() + "(" + string.Join(", ", m.GetProperty("parameters").EnumerateArray().Select(p => p.GetProperty("type").GetString() + " " + p.GetProperty("Name").GetString())) + ")";
    }
    internal static void Verify(string folder)
    {
        using var pins = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "pins.json")));
        using var oracle = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "canonical/genuine-public-oracle.json")));
        string callerPath = pins.RootElement.GetProperty("caller").GetProperty("path").GetString()!;
        var verified = new Dictionary<string, object>();
        foreach (var extension in new[] { ".dll", ".pdb" })
        {
            string path = Path.ChangeExtension(callerPath, extension);
            string compressed = Path.Combine(folder, "frozen-caller", Path.GetFileName(path) + ".gz");
            using var gzip = new GZipStream(File.OpenRead(compressed), CompressionMode.Decompress);
            using var bytes = new MemoryStream(); gzip.CopyTo(bytes);
            var data = bytes.ToArray();
            string hash = Convert.ToHexStringLower(SHA256.HashData(data));
            string expected = extension == ".dll" ? pins.RootElement.GetProperty("caller").GetProperty("sha256").GetString()! : pins.RootElement.GetProperty("pdbSha256").GetString()!;
            if (hash != expected || !data.AsSpan().SequenceEqual(File.ReadAllBytes(path))) throw new InvalidOperationException("Frozen caller/PDB gzip bytes differ: " + extension);
            string? mvid = null;
            if (extension == ".dll")
            {
                using var pe = new PEReader(new MemoryStream(data)); var metadata = pe.GetMetadataReader(); mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString();
                if (mvid != pins.RootElement.GetProperty("caller").GetProperty("mvid").GetString() || mvid != oracle.RootElement.GetProperty("caller").GetProperty("mvid").GetString() || hash != oracle.RootElement.GetProperty("caller").GetProperty("sha256").GetString()) throw new InvalidOperationException("Genuine report caller differs from frozen original.");
            }
            verified[extension] = new { sha256 = hash, mvid, gzipByteComparison = true };
        }
        string root = Directory.GetParent(folder)!.FullName;
        foreach (var entry in pins.RootElement.GetProperty("files").EnumerateObject())
            if (Hash(Path.Combine(root, entry.Name)) != entry.Value.GetString()) throw new InvalidOperationException("Pinned input/source/record changed: " + entry.Name);
        foreach (var entry in pins.RootElement.GetProperty("runtimeFiles").EnumerateObject())
            if (Hash(entry.Name) != entry.Value.GetString()) throw new InvalidOperationException("Pinned runtime file changed: " + entry.Name);
        File.WriteAllText(Path.Combine(folder, "capsule-verification.json"), JsonSerializer.Serialize(new { scope = "Original canonical caller gzip/PDB bytes, SHA, MVID and original genuine report identity; pinned source/input/record/runtime bytes", success = true, verified }, Options));
        Console.WriteLine("Frozen original canonical caller/PDB and all pinned files verified.");
    }
    static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
}

using System.Security.Cryptography;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

var root = Path.GetFullPath(args[0]);
var directory = Path.Combine(root, "validation/XamlExceptionFamily/records");
var callerPath = Path.Combine(root, "validation/XamlExceptionFamily/Oracle/bin/Release/net10.0/Oracle.dll");
if (args.Length == 1)
{
    var inputPaths = new[]
    {
        "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll",
        "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.xml",
        Path.Combine(root, "artifacts/reference-extension-oracle/System.Xaml.dll"),
        Path.Combine(root, "artifacts/reference-extension-oracle/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg"),
        callerPath,
    };
    File.WriteAllText(Path.Combine(directory, "oracle-inputs.json"), JsonSerializer.Serialize(new
    {
        referenceCallerSha256 = Hash(callerPath),
        inputs = inputPaths.Select(path => new { path, sha256 = Hash(path) }).ToArray(),
    }, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
    return;
}

var product = Path.GetFullPath(args[1]);
if (args.Length == 3 && args[2] == "--pin-actor")
{
    using var input = File.OpenRead(product);
    using var pe = new PEReader(input);
    var metadata = pe.GetMetadataReader();
    var actor = new
    {
        path = product,
        sha256 = Hash(product),
        pdbSha256 = Hash(Path.ChangeExtension(product, ".pdb")),
        mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid),
    };
    File.WriteAllText(Path.Combine(directory, "actor-identity.json"), JsonSerializer.Serialize(actor, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
    return;
}

using var provenance = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "oracle-inputs.json")));
if (Hash(callerPath) != provenance.RootElement.GetProperty("referenceCallerSha256").GetString())
    throw new InvalidOperationException("The reference-compiled caller has changed since the genuine runtime probe.");
using var canonical = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "reference-metadata-10.0.13.json")));
using var candidate = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "candidate-metadata.json")));
using var actual = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "product-metadata.json")));
var metadataHash = canonical.RootElement.GetProperty("contractSha256").GetString();
if (metadataHash != candidate.RootElement.GetProperty("contractSha256").GetString() || metadataHash != actual.RootElement.GetProperty("contractSha256").GetString())
    throw new InvalidOperationException("Selected public/protected metadata differs.");
var observations = File.ReadAllBytes(Path.Combine(directory, "oracle-runtime-10.0.12.json"));
foreach (var name in new[] { "candidate-observations.json", "product-observations.json" })
    if (!observations.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(directory, name))))
        throw new InvalidOperationException("Observed managed behavior differs: " + name);
using var coverage = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "coverage-receipt.json")));
if (!coverage.RootElement.GetProperty("passed").GetBoolean()) throw new InvalidOperationException("Coverage gate failed.");
var selected = coverage.RootElement.GetProperty("files").EnumerateArray().Select(file => Path.GetRelativePath(root, file.GetProperty("path").GetString()!)).Order().ToArray();
var files = new[] { "XamlInternalException", "XamlObjectWriterException", "XamlSchemaException" }.Select(name => "src/RPF.System.Xaml/" + name + ".cs").ToArray();
if (!selected.SequenceEqual(files)) throw new InvalidOperationException("Coverage must select exactly the three whole new files.");
foreach (var file in coverage.RootElement.GetProperty("files").EnumerateArray())
    if (file.GetProperty("ranges").ValueKind != JsonValueKind.Null) throw new InvalidOperationException("Coverage source ranges are not permitted.");
using var behavior = JsonDocument.Parse(observations);
var evidence = new
{
    scope = "Three exception contracts only; no parser, object writer or schema implementation claim.",
    referenceMetadataVersion = "10.0.13",
    genuineManagedRuntimeVersion = "10.0.12",
    readyToRun = "COMPlus_ReadyToRun=0",
    canonicalMetadataContractSha256 = metadataHash,
    metadataExact = true,
    behaviorByteIdentical = true,
    constructionAndInheritedStateCases = behavior.RootElement.GetProperty("cases").GetArrayLength(),
    serializationMatrices = behavior.RootElement.GetProperty("serialization").GetArrayLength(),
    product = new { path = product, sha256 = Hash(product) },
    unchangedGenuineReferenceCaller = new { path = "validation/XamlExceptionFamily/Oracle/bin/Release/net10.0/Oracle.dll", sha256 = Hash(callerPath) },
    sources = files.Select(path => new { path, sha256 = Hash(Path.Combine(root, path)) }).ToArray(),
    coverageReceipt = coverage.RootElement.Clone(),
};
File.WriteAllText(Path.Combine(directory, "comparison.json"), JsonSerializer.Serialize(evidence, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
Console.WriteLine("Exact selected metadata, unchanged caller observations, and whole-new-file coverage verified.");
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

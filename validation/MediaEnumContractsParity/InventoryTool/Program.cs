using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
var root = "/workspace/ReactivePresentationFoundation";
var folder = Path.Combine(root, "validation/MediaEnumContractsParity");
var source = Path.Combine(root, "validation/InputEnumContractsParity");
var options = new JsonSerializerOptions { WriteIndented = true };
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
void Write(string path, object value) => File.WriteAllText(path, JsonSerializer.Serialize(value, options) + "\n");
if (args[0] == "inventory")
{
    using var pe = new PEReader(File.OpenRead(args[1]), PEStreamOptions.PrefetchMetadata);
    var reader = pe.GetMetadataReader();
    var types = reader.TypeDefinitions.Select(h => reader.GetTypeDefinition(h)).Where(t => (t.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public && reader.GetString(t.Namespace).StartsWith("System.Windows.Media", StringComparison.Ordinal) && t.BaseType.Kind == HandleKind.TypeReference && reader.GetString(reader.GetTypeReference((TypeReferenceHandle)t.BaseType).Name) == "Enum").Select(t => new { type = reader.GetString(t.Namespace) + "." + reader.GetString(t.Name), rows = t.GetFields().Count, methods = t.GetMethods().Count }).ToArray();
    Write(Path.Combine(folder, "inventory.json"), types);
}
else if (args[0] == "prepare")
{
    string[] names = ["AlignmentX", "AlignmentY", "BitmapScalingMode", "BrushMappingMode", "CachingHint", "ClearTypeHint", "ColorInterpolationMode", "EdgeMode", "Effects.KernelType", "Effects.RenderingBias", "FillRule", "GeometryCombineMode", "GradientSpreadMethod", "Imaging.BitmapCreateOptions", "PenDashCap", "PenLineCap", "PenLineJoin", "SweepDirection", "TileMode", "ToleranceType"];
    var all = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "inventory.json")))!.AsArray();
    var selected = names.Select(n => all.Single(t => t!["type"]!.GetValue<string>() == "System.Windows.Media." + n)!.DeepClone()).OrderBy(n => n["type"]!.GetValue<string>(), StringComparer.Ordinal).ToArray();
    var types = selected.Select(n => new { type = n["type"]!.GetValue<string>(), rows = n["rows"]!.GetValue<int>() }).ToArray();
    Directory.CreateDirectory(Path.Combine(folder, "profiles")); Directory.CreateDirectory(Path.Combine(folder, "records/profiles"));
    var scope = Path.Combine(folder, "profiles/media-enums.scope.json");
    Write(scope, new { profile = "media-enums", types, typeCount = types.Length, rowCount = types.Sum(t => t.rows), referenceVersion = "10.0.13", status = "Canonical declaration-only metadata preparation. Draft is not actual product acceptance; root actual PE/PDB declaration proof required." });
    File.Copy(scope, Path.Combine(folder, "records/profiles/media-enums.scope.json"));
    var program = File.ReadAllText(Path.Combine(source, "Program.cs"));
    var original = program;
    program = program.Replace("InputEnumContractsParity", "MediaEnumContractsParity").Replace("input-enums", "media-enums").Replace("input-enum", "media-enum").Replace("InputScopeHash", "MediaScopeHash").Replace("InputEnumSourceProbe", "MediaEnumSourceProbe").Replace("scoped input enum", "scoped media enum");
    program = program.Replace("2331aa50df46919bc35fe02ea92e7b541662b51c3819e4c3eb933fd9cc2ce109", Hash(scope));
    var inventoryStart = program.IndexOf("            Inventory = [", StringComparison.Ordinal);
    var inventoryEnd = program.IndexOf(";", inventoryStart, StringComparison.Ordinal);
    program = program[..inventoryStart] + "            Inventory = [" + string.Join(", ", types.Select(t => "(\"" + t.type + "\", " + t.rows + ")")) + "]" + program[inventoryEnd..];
    program = program.Replace("d[\"rows\"]![2]![\"attributes\"]", "d[\"rows\"]![13]![\"attributes\"]").Replace("d[\"rows\"]![2]![\"metadataSignatures\"]", "d[\"rows\"]![13]![\"metadataSignatures\"]").Replace("System.Windows.Input.CaptureMode", types[0].type);
    File.WriteAllText(Path.Combine(folder, "Program.cs"), program);
    var project = File.ReadAllText(Path.Combine(source, "Metadata.csproj")).Replace("<Compile Remove=\"ProductDraft/**/*.cs\" />", "<Compile Remove=\"ProductDraft/**/*.cs\" /><Compile Remove=\"InventoryTool/**/*.cs\" />");
    File.WriteAllText(Path.Combine(folder, "Metadata.csproj"), project);
    Write(Path.Combine(folder, "records/engine-preservation.json"), new { engine = "InputEnumContractsParity/Program.cs", inheritedSha256 = Hash(Path.Combine(source, "Program.cs")), inheritedComparator = "Validate, Compare, RewriteOwner, Normalize, Diff and raw metadata extraction retained; profile/format/path/inventory pins rebound; attribute mutation targets rebound to scoped Flags enum index 13; missing-field guard rebound to first scoped type.", noOldFilesModified = true });
}
else if (args[0] == "pin-and-draft")
{
    var canonical = Path.Combine(folder, "records/canonical-media-enums.json");
    var programPath = Path.Combine(folder, "Program.cs");
    File.WriteAllText(programPath, File.ReadAllText(programPath).Replace("aad6085db2fb30159039faadd02c760fc70fcdd260e4398ae84bdc103f67339a", Hash(canonical)));
    Directory.CreateDirectory(Path.Combine(folder, "ProductDraft"));
    var doc = JsonNode.Parse(File.ReadAllText(canonical))!;
    foreach (var row in doc["rows"]!.AsArray())
    {
        var full = row!["type"]!.GetValue<string>(); var split = full.LastIndexOf('.'); var ns = full[..split]; var name = full[(split + 1)..];
        var flags = row["attributes"]!.AsArray().Any(a => a!["type"]!["name"]!.GetValue<string>() == "System.FlagsAttribute");
        if (row["enumUnderlyingType"]!["name"]!.GetValue<string>() != "System.Int32") throw new InvalidDataException("Review non-int underlying type");
        if (row["attributes"]!.AsArray().Count != (flags ? 1 : 0)) throw new InvalidDataException("Review additional attributes");
        var text = "// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.\n// Chris Pulman and contributors licenses this file to you under the MIT license.\n// See the LICENSE file in the project root for full license information.\nnamespace " + ns + ";\n\n/// <summary>Defines the " + name + " media values.</summary>\n" + (flags ? "[Flags]\n" : "") + "public enum " + name + " : int\n{\n";
        text += string.Join("\n", row["fields"]!.AsArray().Where(f => f!["constant"] is not null).Select(f => "    /// <summary>Identifies " + f!["Name"]!.GetValue<string>() + ".</summary>\n    " + f["Name"]!.GetValue<string>() + " = " + f["constant"]!.ToJsonString() + ",\n"));
        File.WriteAllText(Path.Combine(folder, "ProductDraft/" + name + ".cs"), text + "}\n");
    }
    Write(Path.Combine(folder, "records/preparation-receipt.json"), new { status = "HOLD: declaration-only preparation; root strict product build, strong actual comparison and PE/PDB declaration proof pending", typeCount = doc["rows"]!.AsArray().Count, publicFieldRows = doc["rows"]!.AsArray().Sum(r => r!["fields"]!.AsArray().Count), namedLiterals = doc["rows"]!.AsArray().Sum(r => r!["fields"]!.AsArray().Count - 1), canonicalJsonSha256 = Hash(canonical), scopeSha256 = Hash(Path.Combine(folder, "profiles/media-enums.scope.json")), canonicalPeSha256 = doc["sha256"]!.GetValue<string>(), draftFiles = Directory.GetFiles(Path.Combine(folder, "ProductDraft")).Order(StringComparer.Ordinal).Select(p => new { file = Path.GetFileName(p), sha256 = Hash(p) }).ToArray(), executableMethods = 0, productBuildRun = false });
}
else throw new ArgumentException("inventory canonical.dll | prepare | pin-and-draft");

using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
var root = "/workspace/ReactivePresentationFoundation";
var folder = Path.Combine(root, "validation/TextEnumContractsParity");
var source = Path.Combine(root, "validation/MediaEnumContractsParity");
var options = new JsonSerializerOptions { WriteIndented = true };
string Hash(string p) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Write(string p, object v) => File.WriteAllText(p, JsonSerializer.Serialize(v, options) + "\n");
if (args[0] == "inventory")
{
    using var pe = new PEReader(File.OpenRead(args[1]), PEStreamOptions.PrefetchMetadata);
    var reader = pe.GetMetadataReader();
    var types = reader.TypeDefinitions.Select(h => reader.GetTypeDefinition(h)).Where(t => (t.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public && t.BaseType.Kind == HandleKind.TypeReference && reader.GetString(reader.GetTypeReference((TypeReferenceHandle)t.BaseType).Name) == "Enum").Select(t => new { type = reader.GetString(t.Namespace) + "." + reader.GetString(t.Name), rows = t.GetFields().Count, methods = t.GetMethods().Count, constructors = t.GetMethods().Count(h => reader.GetString(reader.GetMethodDefinition(h).Name) is ".ctor" or ".cctor") }).ToArray();
    Write(Path.Combine(folder, "inventory.json"), types);
}
else if (args[0] == "prepare")
{
    string[] names = ["BaselineAlignment", "LineBreakCondition", "TextDecorationUnit", "TextMarkerStyle", "FontCapitals", "FontEastAsianLanguage", "FontEastAsianWidths", "FontFraction", "FontNumeralAlignment", "FontNumeralStyle", "FontVariants", "Media.FontEmbeddingRight", "Media.NumberCultureSource", "Media.NumberSubstitutionMethod", "Media.StyleSimulations", "Media.TextHintingMode", "Media.TextRenderingMode", "Media.TextFormatting.InvertAxes", "Media.TextFormatting.TextCollapsingStyle", "Media.TextFormatting.TextTabAlignment"];
    var all = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "inventory.json")))!.AsArray();
    var selected = names.Select(n => all.Single(t => t!["type"]!.GetValue<string>() == "System.Windows." + n)!.DeepClone()).OrderBy(n => n["type"]!.GetValue<string>(), StringComparer.Ordinal).ToArray();
    var types = selected.Select(n => new { type = n["type"]!.GetValue<string>(), rows = n["rows"]!.GetValue<int>() }).ToArray();
    Directory.CreateDirectory(Path.Combine(folder, "profiles")); Directory.CreateDirectory(Path.Combine(folder, "records/profiles"));
    var scope = Path.Combine(folder, "profiles/text-enums.scope.json");
    Write(scope, new { profile = "text-enums", types, typeCount = types.Length, rowCount = types.Sum(t => t.rows), referenceVersion = "10.0.13", status = "Canonical declaration-only metadata preparation. Draft is not actual product acceptance; root actual PE/PDB declaration proof required." });
    File.Copy(scope, Path.Combine(folder, "records/profiles/text-enums.scope.json"), true);
    Write(Path.Combine(folder, "records/scoped-reference-inventory.json"), selected);
    var program = File.ReadAllText(Path.Combine(source, "Program.cs"));
    program = program.Replace("MediaEnumContractsParity", "TextEnumContractsParity").Replace("media-enums", "text-enums").Replace("media-enum", "text-enum").Replace("MediaScopeHash", "TextScopeHash").Replace("MediaEnumSourceProbe", "TextEnumSourceProbe").Replace("scoped media enum", "scoped text enum");
    program = program.Replace("42180c4da34590508459763d314485930a900a785c02fc4867d846d2a0058fca", Hash(scope));
    var start = program.IndexOf("            Inventory = [", StringComparison.Ordinal); var end = program.IndexOf(';', start);
    program = program[..start] + "            Inventory = [" + string.Join(", ", types.Select(t => "(\"" + t.type + "\", " + t.rows + ")")) + "]" + program[end..];
    // Rebind attribute controls to the canonical Flags type InvertAxes.
    var flagIndex = Array.FindIndex(types, t => t.type == "System.Windows.Media.TextFormatting.InvertAxes");
    program = program.Replace("d[\"rows\"]![13]![\"attributes\"]", "d[\"rows\"]![" + flagIndex + "]![\"attributes\"]").Replace("d[\"rows\"]![13]![\"metadataSignatures\"]", "d[\"rows\"]![" + flagIndex + "]![\"metadataSignatures\"]").Replace("System.Windows.Media.AlignmentX", types[0].type);
    File.WriteAllText(Path.Combine(folder, "Program.cs"), program);
    File.Copy(Path.Combine(source, "Metadata.csproj"), Path.Combine(folder, "Metadata.csproj"), true);
}
else if (args[0] == "pin-and-draft")
{
    var canonical = Path.Combine(folder, "records/canonical-text-enums.json"); var programPath = Path.Combine(folder, "Program.cs");
    File.WriteAllText(programPath, File.ReadAllText(programPath).Replace("6c9797352bcb4d0b54e16c60ee5afd2e8e0cd036d7cb1206cee76e5477c7b29d", Hash(canonical)));
    Directory.CreateDirectory(Path.Combine(folder, "ProductDraft"));
    var doc = JsonNode.Parse(File.ReadAllText(canonical))!;
    foreach (var row in doc["rows"]!.AsArray())
    {
        var full = row!["type"]!.GetValue<string>(); var split = full.LastIndexOf('.'); var ns = full[..split]; var name = full[(split + 1)..];
        var flags = row["attributes"]!.AsArray().Any(a => a!["type"]!["name"]!.GetValue<string>() == "System.FlagsAttribute");
        var underlying = row["enumUnderlyingType"]!["name"]!.GetValue<string>();
        var suffix = underlying switch { "System.Int32" => "", "System.Byte" => " : byte", _ => throw new InvalidDataException("Review underlying type " + underlying) };
        if (row["attributes"]!.AsArray().Count != (flags ? 1 : 0)) throw new InvalidDataException("Review additional attributes");
        var text = "// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.\n// Chris Pulman and contributors licenses this file to you under the MIT license.\n// See the LICENSE file in the project root for full license information.\nnamespace " + ns + ";\n\n/// <summary>Defines the " + name + " text and font values.</summary>\n" + (flags ? "[Flags]\n" : "") + "public enum " + name + suffix + "\n{\n";
        text += string.Join("\n", row["fields"]!.AsArray().Where(f => f!["constant"] is not null).Select(f => "    /// <summary>Identifies " + f!["Name"]!.GetValue<string>() + ".</summary>\n    " + f["Name"]!.GetValue<string>() + " = " + f["constant"]!.ToJsonString() + ",\n"));
        File.WriteAllText(Path.Combine(folder, "ProductDraft/" + name + ".cs"), text + "}\n");
    }
    Write(Path.Combine(folder, "records/preparation-receipt.json"), new { status = "HOLD: root actual build/comparison and PE/PDB declaration proof pending", typeCount = doc["rows"]!.AsArray().Count, publicFieldRows = doc["rows"]!.AsArray().Sum(r => r!["fields"]!.AsArray().Count), namedLiterals = doc["rows"]!.AsArray().Sum(r => r!["fields"]!.AsArray().Count - 1), canonicalJsonSha256 = Hash(canonical), scopeSha256 = Hash(Path.Combine(folder, "profiles/text-enums.scope.json")), canonicalPeSha256 = doc["sha256"]!.GetValue<string>(), draftFiles = Directory.GetFiles(Path.Combine(folder, "ProductDraft")).Order(StringComparer.Ordinal).Select(p => new { file = Path.GetFileName(p), sha256 = Hash(p) }).ToArray(), productBuildRun = false });
}
else if (args[0] == "engine-proof")
{
    var old = File.ReadAllText(Path.Combine(source, "Program.cs")); var fresh = File.ReadAllText(Path.Combine(folder, "Program.cs"));
    string Section(string text, string a, string b) => text[text.IndexOf(a, StringComparison.Ordinal)..text.IndexOf(b, text.IndexOf(a, StringComparison.Ordinal), StringComparison.Ordinal)];
    var ranges = new[] { ("    static object Row(", "    static void Validate("), ("    static void RewriteOwner(", "    static int NegativeFixtures("), ("internal sealed class MappingReader", "END") };
    var proof = ranges.Select(pair => { var a = pair.Item2 == "END" ? old[old.IndexOf(pair.Item1, StringComparison.Ordinal)..] : Section(old, pair.Item1, pair.Item2); var b = pair.Item2 == "END" ? fresh[fresh.IndexOf(pair.Item1, StringComparison.Ordinal)..] : Section(fresh, pair.Item1, pair.Item2); if (a != b) throw new InvalidDataException("Engine changed " + pair.Item1); return new { sectionStart = pair.Item1, sectionEndExclusive = pair.Item2, bytewiseEqual = true, sha256 = Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(a))), utf8Bytes = System.Text.Encoding.UTF8.GetByteCount(a) }; }).ToArray();
    var profileSections = new[] { ("    static void Validate(", "    static int Compare("), ("    static int Compare(", "    static void RewriteOwner(") }.Select(pair => { var a = Section(old, pair.Item1, pair.Item2).Replace("media-enum", "text-enum"); var b = Section(fresh, pair.Item1, pair.Item2); if (a != b) throw new InvalidDataException("Profile-bound engine changed " + pair.Item1); return new { sectionStart = pair.Item1, sectionEndExclusive = pair.Item2, exactOnlyPermittedRebinding = "media-enum => text-enum", bytewiseEqualAfterStatedRebinding = true, sha256 = Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(b))) }; }).ToArray();
    Write(Path.Combine(folder, "records/engine-preservation.json"), new { inheritedFrom = source + "/Program.cs", inheritedSha256 = Hash(Path.Combine(source, "Program.cs")), proof, profileSections, differences = "Only profile/format/path/immutable scope/inventory/canonical pins and Flags/missing-field mutation targets rebound. Validate/Compare change only these profile strings; raw metadata reader tail is separately bytewise equal.", oldToolsModified = false });
}
else throw new ArgumentException("inventory | prepare | pin-and-draft | engine-proof");

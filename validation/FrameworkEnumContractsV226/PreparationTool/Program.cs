#pragma warning disable SYSLIB1045
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

var root = "/workspace/ReactivePresentationFoundation";
var folder = root + "/validation/FrameworkEnumContractsV226";
var original = root + "/validation/FrameworkEnumContractsV224";
var desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var canonical = desktop + "/PresentationFramework.dll";
var actual = root + "/src/RPF.PresentationFramework/bin/Release/net10.0/PresentationFramework.dll";
var profile = "framework-enums-v226";
var options = new JsonSerializerOptions { WriteIndented = true };
string Hash(string p) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Write(string p, object o) => File.WriteAllText(p, JsonSerializer.Serialize(o, options) + "\n");
JsonArray ReadArray(string p) => JsonNode.Parse(File.ReadAllText(p))!.AsArray();
object[] Physical(string p)
{
    using var pe = new PEReader(File.OpenRead(p), PEStreamOptions.PrefetchMetadata);
    var r = pe.GetMetadataReader();
    string Full(TypeDefinitionHandle h) { var t = r.GetTypeDefinition(h); return t.GetDeclaringType().IsNil ? r.GetString(t.Namespace) + "." + r.GetString(t.Name) : Full(t.GetDeclaringType()) + "+" + r.GetString(t.Name); }
    bool Public(TypeDefinitionHandle h) { var t = r.GetTypeDefinition(h); var v = t.Attributes & TypeAttributes.VisibilityMask; return v == TypeAttributes.Public || v == TypeAttributes.NestedPublic && Public(t.GetDeclaringType()); }
    return r.TypeDefinitions.Where(Public).Where(h => { var t = r.GetTypeDefinition(h); return t.BaseType.Kind == HandleKind.TypeReference && r.GetString(r.GetTypeReference((TypeReferenceHandle)t.BaseType).Name) == "Enum" && r.GetString(r.GetTypeReference((TypeReferenceHandle)t.BaseType).Namespace) == "System"; })
        .Select(h => { var t = r.GetTypeDefinition(h); return (object)new { type = Full(h), rows = t.GetFields().Count, methods = t.GetMethods().Count }; }).OrderBy(o => JsonSerializer.SerializeToNode(o)!["type"]!.GetValue<string>(), StringComparer.Ordinal).ToArray();
}
var frozenPath = original + "/records/remaining-after-proposed-batch.json";
var frozen = JsonNode.Parse(File.ReadAllText(frozenPath))!["types"]!.AsArray();
if (frozen.Count != 49) throw new InvalidDataException("Expected frozen V224 49 missing-type inventory.");
var selection = frozen.Skip(20).Take(20).Select(t => t!.DeepClone()).ToArray();
var names = selection.Select(t => t["type"]!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
var scopePath = folder + "/profiles/" + profile + ".scope.json";
var canonicalPath = folder + "/records/canonical-" + profile + ".json";
if (args[0] == "prepare")
{
    Write(folder + "/inventory.json", Physical(canonical));
    Write(folder + "/records/actual-physical-inventory.json", Physical(actual));
    var inventory = ReadArray(folder + "/inventory.json");
    var actualRows = ReadArray(folder + "/records/actual-physical-inventory.json");
    var files = Directory.GetFiles(root + "/src", "*.cs", SearchOption.AllDirectories).Where(p => !p.Contains("/obj/") && !p.Contains("/bin/")).Order(StringComparer.Ordinal).ToArray();
    var declarations = files.SelectMany(p => { var text = File.ReadAllText(p); var ns = Regex.Match(text, @"namespace\s+([\w.]+)").Groups[1].Value; return Regex.Matches(text, @"public\s+(?:(?:partial|readonly|sealed|abstract)\s+)*(?:enum|class|struct|interface)\s+(\w+)").Select(m => new { type = ns + "." + m.Groups[1].Value, file = p, sha256 = Hash(p) }); }).ToArray();
    foreach (var selected in selection)
    {
        var name = selected["type"]!.GetValue<string>();
        var row = inventory.Single(t => t!["type"]!.GetValue<string>() == name)!;
        if (row["rows"]!.GetValue<int>() != selected["rows"]!.GetValue<int>() || row["methods"]!.GetValue<int>() != 0 || actualRows.Any(t => t!["type"]!.GetValue<string>() == name) || declarations.Any(d => d.type == name)) throw new InvalidDataException("Selected type is present or differs from frozen inventory: " + name);
    }
    Write(folder + "/records/discovery.json", new { frozenSelection = frozenPath, frozenSelectionSha256 = Hash(frozenPath), inclusiveStartIndex = 20, inclusiveEndIndex = 39, canonicalPe = canonical, canonicalPeSha256 = Hash(canonical), actualPe = actual, actualPeSha256 = Hash(actual), actualPdbSha256 = Hash(Path.ChangeExtension(actual, ".pdb")), canonicalPublicEnums = inventory.Count, actualPhysicalPublicEnums = actualRows.Count, selected = selection, selectedSourceDeclarations = declarations.Where(d => names.Contains(d.type)).ToArray(), sourceFiles = files.Select(p => new { file = p, sha256 = Hash(p) }), sourceScanner = "Supplemental all-src public declaration discovery; independent physical ECMA-335 TypeDefs decide actual enum presence, including publicly visible nested definitions. No forwarders followed." });
    Write(scopePath, new { profile, types = selection.Select(t => new { type = t["type"]!.GetValue<string>(), rows = t["rows"]!.GetValue<int>() }), typeCount = selection.Length, rowCount = selection.Sum(t => t["rows"]!.GetValue<int>()), referenceVersion = "10.0.13", status = "HOLD: bounded PresentationFramework physical enum declarations; actual root build/strict compare/paired proof pending." });
    File.Copy(scopePath, folder + "/records/profiles/" + profile + ".scope.json", true);
    var program = File.ReadAllText(original + "/Program.cs").Replace("FrameworkEnumContractsV224", "FrameworkEnumContractsV226").Replace("framework-enums-v224", profile).Replace("framework-enum-v224", "framework-enum-v226").Replace("FrameworkEnumV224SourceProbe", "FrameworkEnumV226SourceProbe");
    program = Regex.Replace(program, "internal const string NextScopeHash = \"[a-f0-9]+\";", "internal const string NextScopeHash = \"" + Hash(scopePath) + "\";");
    program = Regex.Replace(program, "            Inventory = \\[.*?\\];", "            Inventory = [" + string.Join(", ", selection.Select(t => "(\"" + t["type"]!.GetValue<string>() + "\", " + t["rows"]!.GetValue<int>() + ")")) + "];");
    program = program.Replace("System.Windows.Controls.CalendarMode", selection[0]["type"]!.GetValue<string>());
    File.WriteAllText(folder + "/Program.cs", program);
    File.WriteAllText(folder + "/DeclarationProof/Program.cs", File.ReadAllText(original + "/DeclarationProof/Program.cs").Replace("d49e3b643032c27187f4c8e28a358629020ada900ed551884c7d9127b0e21ac2", Hash(scopePath)));
    Console.WriteLine($"Prepared exact frozen indices 20..39: {selection.Length} types, {selection.Sum(t => t["rows"]!.GetValue<int>())} rows; no actual product mutation.");
}
else if (args[0] == "finalize")
{
    var rows = JsonNode.Parse(File.ReadAllText(canonicalPath))!["rows"]!.AsArray();
    int attrIndex = Enumerable.Range(0, rows.Count).First(i => rows[i]!["attributes"]!.AsArray().Any(a => a!["type"]!["name"]!.GetValue<string>() == "System.FlagsAttribute"));
    var program = File.ReadAllText(folder + "/Program.cs");
    program = Regex.Replace(program, "internal const string CanonicalJsonHash = \"[a-f0-9]+\";", "internal const string CanonicalJsonHash = \"" + Hash(canonicalPath) + "\";");
    program = program.Replace("d[\"rows\"]![6]![\"attributes\"]", "d[\"rows\"]![" + attrIndex + "]![\"attributes\"]").Replace("d[\"rows\"]![6]![\"metadataSignatures\"]", "d[\"rows\"]![" + attrIndex + "]![\"metadataSignatures\"]");
    File.WriteAllText(folder + "/Program.cs", program);
    var docs = XDocument.Load(desktop + "/PresentationFramework.xml");
    var retained = new XElement("members");
    string Doc(string key)
    {
        var e = docs.Descendants("member").Single(x => (string?)x.Attribute("name") == key);
        retained.Add(new XElement(e));
        e = new XElement(e);
        foreach (var see in e.Descendants("see").ToArray())
        {
            var cref = (string?)see.Attribute("cref");
            if (cref is not null) see.ReplaceWith(new XElement("c", cref[(cref.IndexOf(':') + 1)..]));
        }
        // Whitespace-only wrapping keeps the canonical XML summary content and cref values.
        var lines = new List<string>();
        foreach (var element in e.Elements())
        {
            var xml = element.ToString(SaveOptions.DisableFormatting);
            var line = "/// ";
            foreach (var word in Regex.Split(xml, @"\s+").Where(w => w.Length > 0))
            {
                if (line.Length + word.Length + 1 > 190 && line.Length > 4) { lines.Add(line.TrimEnd()); line = "/// "; }
                line += word + " ";
            }
            lines.Add(line.TrimEnd());
        }
        return string.Join("\n", lines);
    }
    foreach (var row in rows)
    {
        var full = row!["type"]!.GetValue<string>(); var split = full.LastIndexOf('.'); var name = full[(split + 1)..];
        var underlying = row["enumUnderlyingType"]!["name"]!.GetValue<string>();
        var underlyingSuffix = underlying switch { "System.Int32" => "", "System.Byte" => " : byte", _ => throw new InvalidDataException("Review underlying type " + full) };
        bool flags = row["attributes"]!.AsArray().Any(a => a!["type"]!["name"]!.GetValue<string>() == "System.FlagsAttribute");
        var attributeText = flags ? "[Flags]\n" : "";
        if (underlying == "System.Byte") attributeText += "[global::System.Diagnostics.CodeAnalysis.SuppressMessage(\"Design\", \"SST2313\", Justification = \"Canonical WPF metadata specifies Byte enum storage.\")]\n";
        if (name == "MessageBoxImage")
        {
            foreach (var diagnostic in new[] { "CA1069", "RCS1234", "SST2455" }) attributeText += "[global::System.Diagnostics.CodeAnalysis.SuppressMessage(\"Design\", \"" + diagnostic + "\", Justification = \"Preserves the canonical WPF message box icon aliases.\")]\n";
        }
        foreach (var a in row["attributes"]!.AsArray().Where(a => a!["type"]!["name"]!.GetValue<string>() != "System.FlagsAttribute"))
        {
            if (a!["type"]!["name"]!.GetValue<string>() != "System.Windows.LocalizabilityAttribute" || a["constructor"]!.AsArray().Count != 1 || a["constructor"]![0]!["value"]!.GetValue<int>() != 0 || a["named"]!.AsArray().Count != 1 || a["named"]![0]!["MemberName"]!.GetValue<string>() != "Readability" || a["named"]![0]!["IsField"]!.GetValue<bool>() || a["named"]![0]!["value"]!["value"]!.GetValue<int>() != 0) throw new InvalidDataException("Review attributes " + full);
            attributeText += "[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]\n";
        }
        var text = "// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.\n// Chris Pulman and contributors licenses this file to you under the MIT license.\n// See the LICENSE file in the project root for full license information.\nnamespace " + full[..split] + ";\n\n" + Doc("T:" + full) + "\n" + attributeText + "public enum " + name + underlyingSuffix + "\n{\n";
        foreach (var f in row["fields"]!.AsArray().Where(f => f!["constant"] is not null))
        {
            if (f!["attributes"]!.AsArray().Count != 0) throw new InvalidDataException("Review field attributes " + full);
            text += string.Join("\n", Doc("F:" + full + "." + f["Name"]).Split('\n').Select(l => "    " + l)) + "\n    " + f["Name"] + " = " + f["constant"]!.ToJsonString() + ",\n\n";
        }
        File.WriteAllText(folder + "/ProductDraft/" + name + ".cs", text.TrimEnd() + "\n}\n");
    }
    new XDocument(new XElement("doc", new XElement("assembly", new XElement("name", "PresentationFramework")), retained)).Save(folder + "/records/canonical-selected-members.xml");
    Write(folder + "/records/preparation-receipt.json", new { status = "HOLD: root actual product build, exact owner comparison and paired actual PE/PDB proof pending", typeCount = rows.Count, fieldRows = rows.Sum(r => r!["fields"]!.AsArray().Count), namedLiterals = rows.Sum(r => r!["fields"]!.AsArray().Count - 1), frozenSelection = frozenPath, frozenSelectionSha256 = Hash(frozenPath), inclusiveStartIndex = 20, inclusiveEndIndex = 39, canonicalPe = canonical, canonicalPeSha256 = Hash(canonical), canonicalXml = desktop + "/PresentationFramework.xml", canonicalXmlSha256 = Hash(desktop + "/PresentationFramework.xml"), retainedXmlSha256 = Hash(folder + "/records/canonical-selected-members.xml"), canonicalJsonSha256 = Hash(canonicalPath), scopeSha256 = Hash(scopePath), aliases = rows.Select(r => new { type = r!["type"]!.GetValue<string>(), groups = r["fields"]!.AsArray().Where(f => f!["constant"] is not null).GroupBy(f => f!["constant"]!.ToJsonString()).Where(g => g.Count() > 1).Select(g => new { value = g.Key, names = g.Select(f => f!["Name"]!.GetValue<string>()) }).ToArray() }).Where(a => a.groups.Length > 0), draftFiles = Directory.GetFiles(folder + "/ProductDraft", "*.cs").Order(StringComparer.Ordinal).Select(p => { var row = rows.Single(r => r!["type"]!.GetValue<string>().EndsWith("." + Path.GetFileNameWithoutExtension(p), StringComparison.Ordinal))!; var ns = row["type"]!.GetValue<string>()["System.Windows".Length..]; ns = ns[..ns.LastIndexOf('.')].Trim('.').Replace('.', '/'); return new { source = p, destination = root + "/src/RPF.PresentationFramework/" + (ns.Length == 0 ? "" : ns + "/") + Path.GetFileName(p), sha256 = Hash(p) }; }), productBuildRun = false, actualCallerExecuted = false, privateIlInspected = false });
    File.WriteAllLines(folder + "/records/product-drafts.sha256", Directory.GetFiles(folder + "/ProductDraft", "*.cs").Order(StringComparer.Ordinal).Select(p => Hash(p) + "  " + Path.GetRelativePath(root, p)));
    using var canonicalPe = new PEReader(File.OpenRead(canonical), PEStreamOptions.PrefetchMetadata); var r = canonicalPe.GetMetadataReader();
    object[] Attributes(CustomAttributeHandleCollection hs) => hs.Select(h => { var a = r.GetCustomAttribute(h); return (object)new { constructorKind = a.Constructor.Kind.ToString(), constructorToken = MetadataTokens.GetToken(a.Constructor), valueBlob = Convert.ToHexStringLower(r.GetBlobBytes(a.Value)) }; }).ToArray();
    var raw = r.TypeDefinitions.Select(r.GetTypeDefinition).Where(t => names.Contains(r.GetString(t.Namespace) + "." + r.GetString(t.Name))).Select(t => new { type = r.GetString(t.Namespace) + "." + r.GetString(t.Name), typeFlags = (int)t.Attributes, methods = t.GetMethods().Count, attributes = Attributes(t.GetCustomAttributes()), interfaces = t.GetInterfaceImplementations().Select(h => MetadataTokens.GetToken(r.GetInterfaceImplementation(h).Interface)).ToArray(), fields = t.GetFields().Select(h => { var f = r.GetFieldDefinition(h); var c = f.GetDefaultValue(); return new { name = r.GetString(f.Name), flags = (int)f.Attributes, signatureBlob = Convert.ToHexStringLower(r.GetBlobBytes(f.Signature)), constant = c.IsNil ? null : (object)new { type = r.GetConstant(c).TypeCode.ToString(), valueBlob = Convert.ToHexStringLower(r.GetBlobBytes(r.GetConstant(c).Value)) }, attributes = Attributes(f.GetCustomAttributes()) }; }).ToArray() }).ToArray();
    Write(folder + "/records/canonical-raw-tables.json", new { canonicalPe = canonical, canonicalPeSha256 = Hash(canonical), purpose = "Independent raw ECMA-335 provenance. Signature coded tokens refer to this canonical PE; strong profile compares decoded exact identities, not token numbers across modules.", rows = raw });
    File.WriteAllLines(folder + "/records/selected-shape-summary.txt", rows.Select(r => r!["type"] + " | " + r["enumUnderlyingType"]!["name"] + " | " + string.Join(",", r["attributes"]!.AsArray().Select(a => a!["type"]!["name"])) + " | " + string.Join(", ", r["fields"]!.AsArray().Where(f => f!["constant"] is not null).Select(f => f!["Name"] + "=" + f["constant"]))));
}
else if (args[0] == "engine-proof")
{
    var old = File.ReadAllText(original + "/Program.cs"); var fresh = File.ReadAllText(folder + "/Program.cs");
    string Section(string s, string a, string b) => b == "END" ? s[s.IndexOf(a, StringComparison.Ordinal)..] : s[s.IndexOf(a, StringComparison.Ordinal)..s.IndexOf(b, s.IndexOf(a, StringComparison.Ordinal), StringComparison.Ordinal)];
    var ranges = new[] { ("    static object Row(", "    static void Validate("), ("    static void RewriteOwner(", "    static int NegativeFixtures("), ("internal sealed class MappingReader", "END") };
    var proof = ranges.Select(p => { var a = Section(old, p.Item1, p.Item2); var b = Section(fresh, p.Item1, p.Item2); if (a != b) throw new InvalidDataException("Engine changed " + p.Item1); return new { sectionStart = p.Item1, sectionEndExclusive = p.Item2, bytewiseEqual = true, sha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(a))), utf8Bytes = Encoding.UTF8.GetByteCount(a) }; }).ToArray();
    foreach (var p in new[] { ("    static void Validate(", "    static int Compare("), ("    static int Compare(", "    static void RewriteOwner(") }) if (Section(old, p.Item1, p.Item2).Replace("framework-enum-v224", "framework-enum-v226") != Section(fresh, p.Item1, p.Item2)) throw new InvalidDataException("Acceptance engine changed");
    Write(folder + "/records/engine-preservation.json", new { inheritedFrom = original + "/Program.cs", inheritedSha256 = Hash(original + "/Program.cs"), proof, validateCompareExactExceptProfileLabel = true, actualOwnerExempt = false, oldToolsModified = false });
    var repeatPath = folder + "/records/canonical-repeat.json";
    if (!File.ReadAllBytes(canonicalPath).SequenceEqual(File.ReadAllBytes(repeatPath))) throw new InvalidDataException("Canonical repeat changed");
    Write(folder + "/records/reproducibility.json", new { canonicalJsonSha256 = Hash(canonicalPath), repeatSha256 = Hash(repeatPath), byteIdentical = true });
}
else if (args[0] == "source-audit")
{
    var files = Directory.GetFiles(root + "/src", "*.cs", SearchOption.AllDirectories).Where(p => !p.Contains("/obj/") && !p.Contains("/bin/")).Order(StringComparer.Ordinal).ToArray();
    var declarations = files.SelectMany(p => { var text = File.ReadAllText(p); var ns = Regex.Match(text, @"namespace\s+([\w.]+)").Groups[1].Value; return Regex.Matches(text, @"\b(?:enum|class|struct|interface|record)\s+(\w+)").Select(m => new { type = ns + "." + m.Groups[1].Value, file = p, sha256 = Hash(p) }); }).Where(d => names.Contains(d.type)).ToArray();
    if (declarations.Length != 0) throw new InvalidDataException("Selected declaration already exists in src.");
    var draftFiles = Directory.GetFiles(folder + "/ProductDraft", "*.cs").Order(StringComparer.Ordinal).ToArray();
    if (draftFiles.Length != 20 || draftFiles.Any(p => File.ReadLines(p).Any(l => l.Length > 200))) throw new InvalidDataException("Expected 20 source drafts with every line <= 200 characters.");
    Write(folder + "/records/source-declaration-audit.json", new { result = "PASS", allVisibilitySelectedDeclarations = declarations, scannedFiles = files.Length, sourceFiles = files.Select(p => new { file = p, sha256 = Hash(p) }), declarationPattern = "All visibility enum/class/struct/interface/record declarations with namespace identity; bin/obj excluded; source provenance supplements physical TypeDef inventory.", maximumDraftLineLength = draftFiles.SelectMany(File.ReadLines).Max(l => l.Length), docsReferences = "Canonical cref identifiers are represented as c element names in drafts; original canonical selected member XML is retained unchanged.", sourceProductEdited = false });
}
else throw new ArgumentException("prepare | finalize | engine-proof");

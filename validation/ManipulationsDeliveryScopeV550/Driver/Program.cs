using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Diagnostics.CodeAnalysis;
using System.Xml.Linq;

// SOURCE PREPARATION ONLY. This proves archive shape/counts/byte binding, never full API parity.
if (args.Length != 3) throw new ArgumentException("actual-feed root-measured-producer.json NEW-receipt.json");
var feed = Path.GetFullPath(args[0]);
var producer = JsonSerializer.Deserialize<Producer>(File.ReadAllText(args[1])) ?? throw new InvalidDataException("producer required");
Require(producer.Version != "PENDING" && !new[] { "0.1.0-preview.0.515", "0.1.0-preview.0.525" }.Contains(producer.Version), "Fresh version required; historical feeds cannot be relabeled");
string[] tfms = ["net8.0", "net9.0", "net10.0", "net11.0"];
Require(producer.Artifacts.Length == 4 && producer.Artifacts.Select(a => a.TargetFramework).ToHashSet().SetEquals(tfms), "Four distinct root-built artifacts required");
string[] ids = ["RPF.Core", "RPF.Reactive", "RPF.WindowsBase", "RPF.PresentationCore", "RPF.PresentationFramework", "RPF.Ribbon", "RPF.Input.Manipulations", "RPF.WindowsBase.Facade", "RPF.System.Xaml", "RPF.Baml", "RPF.Wpf.Compatibility", "RPF.Rendering", "RPF.Rendering.Skia", "RPF.Native", "RPF.Wpf.Skia", "RPF.Platform.Rust", "RPF.Linux.DBus", "RPF.Media.Rust", "RPF.Viewport.Rust", "RPF.Browser.Servo", "RPF.Sdk"];
var expected = new Dictionary<string, int[]>(StringComparer.Ordinal)
{
 ["InertiaExpansionBehavior2D"] = [1,12,6,0,0], ["InertiaParameters2D"] = [0,0,0,0,0],
 ["InertiaProcessor2D"] = [1,18,6,2,0], ["InertiaRotationBehavior2D"] = [1,6,3,0,0],
 ["InertiaTranslationBehavior2D"] = [1,8,4,0,0], ["Manipulation2DCompletedEventArgs"] = [0,4,4,0,0],
 ["Manipulation2DDeltaEventArgs"] = [0,5,5,0,0], ["Manipulation2DStartedEventArgs"] = [0,2,2,0,0],
 ["ManipulationDelta2D"] = [0,7,7,0,0], ["ManipulationParameters2D"] = [0,0,0,0,0],
 ["ManipulationPivot2D"] = [1,6,3,0,0], ["ManipulationProcessor2D"] = [2,15,3,3,0],
 ["ManipulationVelocities2D"] = [0,5,5,0,1], ["Manipulations2D"] = [0,0,0,0,8], ["Manipulator2D"] = [1,10,3,0,0]
};
const string owner = "System.Windows.Input.Manipulations";
var files = Directory.GetFiles(feed, "*.nupkg").Order(StringComparer.Ordinal).ToArray();
Require(files.Length == 21, "Exactly 21 archives required; FoundationStageB22 is separate");
var seen = new HashSet<string>(StringComparer.Ordinal);
var owners = tfms.ToDictionary(t => t, _ => new List<string>());
var receipts = new List<object>();
foreach (var file in files)
{
 using var zip = ZipFile.OpenRead(file);
 using var spec = zip.Entries.Single(e => e.FullName.EndsWith(".nuspec", StringComparison.Ordinal)).Open();
 var metadata = XDocument.Load(spec).Root!.Elements().Single(e => e.Name.LocalName == "metadata");
 var id = metadata.Elements().Single(e => e.Name.LocalName == "id").Value;
 Require(seen.Add(id) && ids.Contains(id), "Distinct expected archive IDs required");
 Require(metadata.Elements().Single(e => e.Name.LocalName == "version").Value == producer.Version, "Aligned actual archive versions required");
 if (id == "RPF.Input.Manipulations")
 {
  var dlls = zip.Entries.Where(e => e.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).ToArray();
  Require(dlls.Length == 4 && dlls.Select(e => e.FullName).ToHashSet(StringComparer.Ordinal).SetEquals(tfms.Select(t => $"lib/{t}/{owner}.dll")), "Only four canonical DLL entries permitted, including case and multiplicity");
 }
 foreach (var entry in zip.Entries.Where(e => e.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
 {
  using var input = entry.Open(); using var bytes = new MemoryStream(); input.CopyTo(bytes); bytes.Position = 0;
  using var pe = new PEReader(bytes);
  if (!pe.HasMetadata) continue;
  var reader = pe.GetMetadataReader();
  var types = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Where(t => (t.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public).ToArray();
  var owns = types.Any(t => reader.GetString(t.Namespace) == owner && expected.ContainsKey(reader.GetString(t.Name)));
  var forwards = reader.ExportedTypes.Select(reader.GetExportedType).Any(t => reader.GetString(t.Namespace) == owner && expected.ContainsKey(reader.GetString(t.Name)));
  Require(!forwards, "Competing exported type/forwarder forbidden: " + id + "/" + entry.FullName);
  if (owns)
  {
   Require(id == "RPF.Input.Manipulations", "Wrong package owns Manipulations types");
   var tfm = tfms.Single(t => entry.FullName == $"lib/{t}/{owner}.dll"); owners[tfm].Add(id + "/" + entry.FullName);
  }
  if (id != "RPF.Input.Manipulations") continue;
  var artifact = producer.Artifacts.Single(a => entry.FullName == $"lib/{a.TargetFramework}/{owner}.dll");
  Require(Hash(File.ReadAllBytes(artifact.AssemblyPath)) == artifact.AssemblySha256.ToUpperInvariant() && bytes.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(artifact.AssemblyPath)), "Packed bytes must equal independently root-built artifact and declared SHA256");
  var assembly = reader.GetAssemblyDefinition();
  Require(reader.GetString(assembly.Name) == owner && assembly.Version == new Version(10,0,0,0) && reader.GetString(assembly.Culture) == "" && assembly.Flags == AssemblyFlags.PublicKey && Convert.ToHexString(reader.GetBlobBytes(assembly.PublicKey)) == "00000000000000000400000000000000", "Full canonical owner identity/key required");
  Require(types.Length == 15 && types.All(t => reader.GetString(t.Namespace) == owner) && types.Select(t => reader.GetString(t.Name)).ToHashSet().SetEquals(expected.Keys), "Complete 15-type public set required");
  var counts = new Dictionary<string, int[]>();
  foreach (var type in types)
  {
   var methods = type.GetMethods().Select(reader.GetMethodDefinition).Where(m => Accessible(m.Attributes)).ToArray();
   var constructors = methods.Count(m => reader.GetString(m.Name) == ".ctor");
   bool Method(MethodDefinitionHandle h) => !h.IsNil && Accessible(reader.GetMethodDefinition(h).Attributes);
   var properties = type.GetProperties().Select(reader.GetPropertyDefinition).Count(p => Method(p.GetAccessors().Getter) || Method(p.GetAccessors().Setter));
   var events = type.GetEvents().Select(reader.GetEventDefinition).Count(e => Method(e.GetAccessors().Adder) || Method(e.GetAccessors().Remover));
   var fields = type.GetFields().Select(reader.GetFieldDefinition).Count(f => (f.Attributes & FieldAttributes.FieldAccessMask) is FieldAttributes.Public or FieldAttributes.Family or FieldAttributes.FamORAssem);
   int[] actual = [constructors, methods.Length - constructors, properties, events, fields];
   var name = reader.GetString(type.Name); Require(actual.SequenceEqual(expected[name]), "Declaration categories differ: " + name); counts.Add(name, actual);
  }
  Require(counts.Values.Sum(v => v.Sum()) == 171, "171 declaration rows required");
  receipts.Add(new { artifact.TargetFramework, archive = file, archiveSha256 = Hash(File.ReadAllBytes(file)), entry = entry.FullName, assemblySha256 = Hash(bytes.ToArray()), counts });
 }
}
Require(seen.SetEquals(ids) && owners.Values.All(v => v.Count == 1) && receipts.Count == 4, "Exact IDs and sole owner per TFM required");
using var output = new FileStream(args[2], FileMode.CreateNew);
JsonSerializer.Serialize(output, new { status = "STRUCTURAL-ONLY", fullMetadata = "PENDING", sdkMatrix = "PENDING", behaviorCoverage = "PENDING", producer.Version, receipts, owners }, new JsonSerializerOptions { WriteIndented = true });
static bool Accessible(MethodAttributes a) => (a & MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem;
static string Hash(byte[] b) => Convert.ToHexString(SHA256.HashData(b));
static void Require(bool value, string message) { if (!value) throw new InvalidDataException(message); }
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "System.Text.Json instantiates this record when deserializing the producer receipt.")]
internal sealed record Producer(string Version, Artifact[] Artifacts);
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "System.Text.Json instantiates this record as part of deserializing the producer receipt.")]
internal sealed record Artifact(string TargetFramework, string AssemblyPath, string AssemblySha256);

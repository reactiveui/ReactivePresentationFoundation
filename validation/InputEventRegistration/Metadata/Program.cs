using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

var root = Path.GetFullPath(args[0]);
var records = Path.GetFullPath(args[1], root);
Directory.CreateDirectory(records);
var reference = Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0");
var core = Directory.GetDirectories(Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.netcore.app.ref"))
    .Select(p => Path.Combine(p, "ref/net10.0")).First(Directory.Exists);
var candidate = args.Length > 2 ? Path.GetFullPath(args[2]) : Path.Combine(root, "src/RPF.PresentationCore/bin/Release/net10.0");
var selection = new Dictionary<string, string[]>
{
    ["System.Windows.Input.Keyboard"] = ["KeyDownEvent", "KeyUpEvent"],
    ["System.Windows.Input.Mouse"] = ["MouseWheelEvent", "PreviewMouseWheelEvent"],
    ["System.Windows.UIElement"] = ["MouseWheelEvent", "PreviewMouseWheelEvent", "KeyDownEvent", "KeyUpEvent"],
};
var xml = XDocument.Load(Path.Combine(reference, "PresentationCore.xml"));
var xmlNames = selection.SelectMany(pair => pair.Value.SelectMany(field => new[] { "F:" + pair.Key + "." + field, "E:" + pair.Key + "." + field[..^5] }).Append("T:" + pair.Key)).ToHashSet(StringComparer.Ordinal);
File.WriteAllText(Path.Combine(records, "reference-xml.xml"), new XElement("members", xml.Descendants("member").Where(member => xmlNames.Contains((string)member.Attribute("name")!))).ToString());
var declarations = new Dictionary<string, string>();
foreach (var (label, directory) in new[] { ("reference", reference), ("candidate", candidate) })
{
    if (!File.Exists(Path.Combine(directory, "PresentationCore.dll"))) continue;
    var paths = Directory.GetFiles(directory, "*.dll")
        .Concat(new[] { "RPF.WindowsBase", "RPF.System.Xaml", "RPF.Core" }.SelectMany(p => Directory.GetFiles(Path.Combine(root, "src", p, "bin/Release/net10.0"), "*.dll")))
        .Concat(Directory.GetFiles(reference, "*.dll")).Concat(Directory.GetFiles(core, "*.dll"))
        .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var assembly = context.LoadFromAssemblyPath(Path.Combine(directory, "PresentationCore.dll"));
    var nullability = new NullabilityInfoContext();
    var types = selection.Select(pair =>
    {
        var type = assembly.GetType(pair.Key, true)!;
        return new
        {
            type.FullName, flags = type.Attributes.ToString(), baseType = type.BaseType?.FullName,
            fields = pair.Value.Select(name =>
            {
                var field = type.GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
                return new { name, declared = field is not null, flags = field?.Attributes.ToString(), type = field?.FieldType.FullName, nullability = field is null ? null : Describe(nullability.Create(field)) };
            }).ToArray(),
        };
    }).ToArray();
    declarations[label] = JsonSerializer.Serialize(types);
    Write(label + "-metadata.json", new { scope = "Selected type/field public metadata and effective nullability only; no implementation bodies read or official runtime executed.", assembly = assembly.FullName, sha256 = Hash(Path.Combine(directory, "PresentationCore.dll")), types });
}
if (declarations.TryGetValue("candidate", out var candidateDeclarations))
{
    var matches = declarations["reference"] == candidateDeclarations;
    Write("declaration-comparison.json", new { passed = matches, reference = JsonElement.Parse(declarations["reference"]), candidate = JsonElement.Parse(candidateDeclarations) });
    Console.WriteLine("Selected public type/field metadata and effective nullability: " + (matches ? "PASS" : "FAIL"));
    Environment.ExitCode = matches ? 0 : 1;
}
Write("provenance.json", new
{
    reference = "Microsoft.WindowsDesktop.App.Ref 10.0.13 PresentationCore public metadata/XML only",
    officialRuntime = "Blocked on Linux: native official PresentationCore execution unavailable. No runtime parity claim.",
    contract = "Public XML identifies attached owner events and UIElement identifier fields; public declarations establish selected field/type metadata and effective NRT.",
    candidatePolicies = new[] { "Register on Keyboard/Mouse; UIElement AddOwner aliases preserve exact shared identity and original owner type", "Catalog publishes one identity per event with both explicit owners", "No owner static constructor forcing under registry lock; no explicit static constructors; owners do not read UIElement event fields" },
    excluded = new[] { "TextInput: nonstatic TextCompositionManager absent", "Keyboard focus: typed arguments/device hierarchy missing", "Schema GotFocus alias bug: separate work", "Generator/schema: current generator already emits CLR wrappers only" },
});
var productFiles = new[] { "src/RPF.PresentationCore/Keyboard.cs", "src/RPF.PresentationCore/Mouse.cs", "src/RPF.PresentationCore/UIElement.cs" };
Write("changed-lines.json", new { files = productFiles.Select(path => new { path, ranges = path.EndsWith("/Mouse.cs", StringComparison.Ordinal) ? null : Git("diff --unified=0 -- " + path).Split('\n').Where(line => line.StartsWith("@@", StringComparison.Ordinal)).Select(line => { var token = line.Split(' ')[2][1..].Split(','); var start = int.Parse(token[0]); var length = token.Length == 1 ? 1 : int.Parse(token[1]); return new { start, end = start + length - 1 }; }).Where(r => r.end >= r.start).ToArray() }).ToArray() });
File.WriteAllText(Path.Combine(records, "baseline.txt"), Git("rev-parse HEAD"));
var newPath = productFiles[1]; var newLines = File.ReadAllLines(Path.Combine(root, newPath));
File.WriteAllText(Path.Combine(records, "product.diff"), Git("diff -- " + productFiles[0] + " " + productFiles[2]) + $"diff --git a/{newPath} b/{newPath}\nnew file mode 100644\n--- /dev/null\n+++ b/{newPath}\n@@ -0,0 +1,{newLines.Length} @@\n" + string.Join('\n', newLines.Select(line => "+" + line)) + "\n");
var inputs = productFiles.Concat(new[] { "schema/wpf-events.json", "tools/GenerateWpfEventApi.cs", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "build/WpfAssemblyIdentity.props", "build/keys/microsoft-wpf-public.snk" })
    .Select(path => Path.Combine(root, path))
    .Concat(Directory.GetFiles(Path.Combine(root, "validation/InputEventRegistration"), "*.cs", SearchOption.AllDirectories).Where(path => !path.Contains("/obj/", StringComparison.Ordinal)))
    .Concat(Directory.GetFiles(Path.Combine(root, "validation/InputEventRegistration"), "*.csproj", SearchOption.AllDirectories))
    .Concat(Directory.GetFiles(Path.Combine(root, "validation/InputEventRegistration"), "*.props", SearchOption.AllDirectories))
    .Concat(Directory.GetFiles(Path.Combine(root, "validation/InputEventRegistration"), "*.targets", SearchOption.AllDirectories))
    .Concat(new[] { "RPF.WindowsBase", "RPF.System.Xaml", "RPF.Core" }.SelectMany(p => Directory.GetFiles(Path.Combine(root, "src", p, "bin/Release/net10.0"), "*.dll").Concat(Directory.GetFiles(Path.Combine(root, "src", p, "bin/Release/net10.0"), "*.pdb"))))
    .Concat(File.Exists(Path.Combine(candidate, "PresentationCore.dll")) ? new[] { Path.Combine(candidate, "PresentationCore.dll"), Path.Combine(candidate, "PresentationCore.pdb"), Path.Combine(candidate, "PresentationCore.xml") } : [])
    .Concat(new[] { Path.Combine(reference, "PresentationCore.dll"), Path.Combine(reference, "PresentationCore.xml"), Path.Combine(reference, "WindowsBase.dll"), Path.Combine(root, "validation/InputEventRegistration/Genuine/bin/Release/net10.0/InputEventRegistration.Genuine.dll") })
    .Distinct().Order(StringComparer.Ordinal);
File.WriteAllLines(Path.Combine(records, "inputs.sha256"), inputs.Select(path => Hash(path) + "  " + path));

void Write(string name, object value) => File.WriteAllText(Path.Combine(records, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }) + "\n");
string Git(string command)
{
    using var process = Process.Start(new ProcessStartInfo("git", command) { WorkingDirectory = root, RedirectStandardOutput = true })!;
    var output = process.StandardOutput.ReadToEnd(); process.WaitForExit();
    if (process.ExitCode != 0) throw new InvalidOperationException(command);
    return output;
}
static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
static object Describe(NullabilityInfo info) => new { readState = info.ReadState.ToString(), writeState = info.WriteState.ToString() };

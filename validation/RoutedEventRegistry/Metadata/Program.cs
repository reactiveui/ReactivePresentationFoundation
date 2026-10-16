using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

var root = Path.GetFullPath(args[0]);
var records = args.Length > 1 ? Path.GetFullPath(args[1], root) : Path.Combine(root, "validation/RoutedEventRegistry/records");
Directory.CreateDirectory(records);
var reference = Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0");
var core = Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.netcore.app.ref/10.0.9/ref/net10.0");
if (!Directory.Exists(core)) core = Directory.GetDirectories(Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.netcore.app.ref")).First(p => Directory.Exists(Path.Combine(p, "ref/net10.0"))) + "/ref/net10.0";
var candidate = Path.Combine(root, "src/RPF.PresentationCore/bin/Release/net10.0");
var dependencies = new[] { "RPF.WindowsBase", "RPF.System.Xaml", "RPF.Core" }.Select(p => Path.Combine(root, "src", p, "bin/Release/net10.0")).ToArray();
var xml = XDocument.Load(Path.Combine(reference, "PresentationCore.xml"));
var selected = xml.Descendants("member").Where(m =>
{
    var name = (string)m.Attribute("name")!;
    return name is "T:System.Windows.EventManager" or "T:System.Windows.RoutedEvent"
        || name.StartsWith("M:System.Windows.EventManager.RegisterRoutedEvent", StringComparison.Ordinal)
        || name.StartsWith("M:System.Windows.EventManager.GetRoutedEvents", StringComparison.Ordinal)
        || name.StartsWith("M:System.Windows.RoutedEvent.", StringComparison.Ordinal)
        || name.StartsWith("P:System.Windows.RoutedEvent.", StringComparison.Ordinal);
});
File.WriteAllText(Path.Combine(records, "reference-xml.xml"), new XElement("members", selected).ToString());
var declarations = new Dictionary<string, string>();
foreach (var (label, directory) in new[] { ("reference", reference), ("candidate", candidate) })
{
    var paths = new[] { Path.Combine(directory, "PresentationCore.dll") }
        .Concat(label == "candidate" ? dependencies.SelectMany(p => Directory.GetFiles(p, "*.dll")) : [])
        .Concat(Directory.GetFiles(directory, "*.dll"))
        .Concat(Directory.GetFiles(reference, "*.dll"))
        .Concat(Directory.GetFiles(core, "*.dll"))
        .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var path = Path.Combine(directory, "PresentationCore.dll");
    var assembly = context.LoadFromAssemblyPath(path);
    var nullability = new NullabilityInfoContext();
    var matchingDeclarations = new List<object>();
    var types = new[] { "System.Windows.EventManager", "System.Windows.RoutedEvent" }.Select(name =>
    {
        var type = assembly.GetType(name, true)!;
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => type.Name != "EventManager" || m.Name is "RegisterRoutedEvent" or "GetRoutedEvents" or "GetRoutedEventsForOwner")
            .OrderBy(m => m.Name, StringComparer.Ordinal)
            .Select(m => new { m.Name, flags = m.Attributes.ToString(), returnType = m.ReturnType.FullName, returnNullability = Describe(nullability.Create(m.ReturnParameter)), parameters = m.GetParameters().Select(p => new { p.Name, type = p.ParameterType.FullName, flags = p.Attributes.ToString(), p.HasDefaultValue, nullability = Describe(nullability.Create(p)) }).ToArray() }).ToArray();
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .OrderBy(p => p.Name, StringComparer.Ordinal)
            .Select(p => new { p.Name, type = p.PropertyType.FullName, flags = p.Attributes.ToString(), nullability = Describe(nullability.Create(p)) }).ToArray();
        matchingDeclarations.Add(new { type.FullName, flags = type.Attributes.ToString(), methods, properties });
        return new
        {
            type.FullName,
            flags = type.Attributes.ToString(),
            methods,
            properties,
            constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Select(c => c.GetParameters().Select(p => new { p.Name, type = p.ParameterType.FullName, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, nullability = Describe(nullability.Create(p)) }).ToArray()).ToArray(),
        };
    }).ToArray();
    declarations.Add(label, JsonSerializer.Serialize(matchingDeclarations));
    Write(label + "-metadata.json", new { scope = "Public declaration metadata and effective NullabilityInfoContext states only. No implementation method bodies inspected or executed.", path, sha256 = Hash(path), assembly = assembly.FullName, types });
}
var matches = declarations["reference"] == declarations["candidate"];
Write("declaration-comparison.json", new { passed = matches, scope = "All matching public EventManager registry methods and RoutedEvent methods/properties; recursive effective read/write nullability, array element states, public names/types/flags/parameter metadata. The additive public constructor is recorded separately and excluded from canonical-member equality.", reference = JsonElement.Parse(declarations["reference"]), candidate = JsonElement.Parse(declarations["candidate"]) });
var beforeMetadata = Path.Combine(root, "validation/RoutedEventRegistry/records/pre-nullability/nullable-audit/candidate-metadata.json");
var constructorPreserved = true;
if (File.Exists(beforeMetadata))
{
    using var before = JsonDocument.Parse(File.ReadAllText(beforeMetadata));
    using var after = JsonDocument.Parse(File.ReadAllText(Path.Combine(records, "candidate-metadata.json")));
    var beforeConstructor = before.RootElement.GetProperty("types").EnumerateArray().Single(t => t.GetProperty("FullName").GetString() == "System.Windows.RoutedEvent").GetProperty("constructors");
    var afterConstructor = after.RootElement.GetProperty("types").EnumerateArray().Single(t => t.GetProperty("FullName").GetString() == "System.Windows.RoutedEvent").GetProperty("constructors");
    constructorPreserved = JsonElement.DeepEquals(beforeConstructor, afterConstructor);
    Write("additive-constructor-comparison.json", new { passed = constructorPreserved, scope = "The existing additive public constructor retains parameter types, names, defaults, and effective nullability.", before = beforeConstructor, after = afterConstructor });
}
var oldPath = "src/RPF.PresentationCore/RoutedEvent.cs";
var newPath = "src/RPF.PresentationCore/EventManager.Registry.cs";
var ranges = new List<object>();
foreach (var line in Git("diff --unified=0 -- " + oldPath).Split('\n').Where(l => l.StartsWith("@@", StringComparison.Ordinal)))
{
    var token = line.Split(' ')[2][1..].Split(','); var start = int.Parse(token[0]); var length = token.Length == 1 ? 1 : int.Parse(token[1]);
    if (length != 0) ranges.Add(new { start, end = start + length - 1 });
}
Write("changed-lines.json", new { files = new object[] { new { path = oldPath, ranges }, new { path = newPath, ranges = (object?)null } } });
File.WriteAllText(Path.Combine(records, "baseline.txt"), Git("rev-parse HEAD").Trim() + "\n");
var newLines = File.ReadAllLines(Path.Combine(root, newPath));
var newDiff = $"diff --git a/{newPath} b/{newPath}\nnew file mode 100644\n--- /dev/null\n+++ b/{newPath}\n@@ -0,0 +1,{newLines.Length} @@\n" + string.Join('\n', newLines.Select(line => "+" + line)) + "\n";
File.WriteAllText(Path.Combine(records, "product.diff"), Git("diff -- " + oldPath) + newDiff);
var inputs = new[] { oldPath, newPath, "src/RPF.PresentationCore/RPF.PresentationCore.csproj", "src/RPF.PresentationCore/bin/Release/net10.0/PresentationCore.dll", "src/RPF.PresentationCore/bin/Release/net10.0/PresentationCore.pdb", "validation/RoutedEventRegistry/Genuine/bin/Release/net10.0/RoutedEventRegistry.Genuine.dll", "validation/RoutedEventRegistry/Genuine/Calls.cs", "validation/RoutedEventRegistry/Genuine/Genuine.csproj", "validation/RoutedEventRegistry/FocusedTests/Contracts.cs", "validation/RoutedEventRegistry/FocusedTests/FocusedTests.csproj", "validation/RoutedEventRegistry/SourceModule/SourceModule.csproj", "validation/RoutedEventRegistry/Directory.Build.props", "validation/RoutedEventRegistry/Directory.Build.targets", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "build/WpfAssemblyIdentity.props", "build/keys/microsoft-wpf-public.snk" }
    .Concat(Directory.GetFiles(Path.Combine(root, "validation/RoutedEventRegistry/FocusedTests/bin/Release/net10.0"), "*.dll"))
    .Concat(new[] { Path.Combine(reference, "WindowsBase.dll"), Path.Combine(root, "artifacts/routed-event-registry/source-bin/Release/net10.0/SourceModule.dll"), Path.Combine(root, "artifacts/routed-event-registry/source-bin/Release/net10.0/SourceModule.pdb"), Path.Combine(root, "validation/RoutedEventRegistry/Metadata/Program.cs"), Path.Combine(root, "validation/RoutedEventRegistry/Metadata/Metadata.csproj") })
    .Concat(dependencies.SelectMany(p => Directory.GetFiles(p, "*.dll").Concat(Directory.GetFiles(p, "*.pdb")))).ToArray();
File.WriteAllLines(Path.Combine(records, "input-sha256.txt"), inputs.Select(p => Hash(Path.Combine(root, p)) + "  " + p).Append(Hash(Path.Combine(reference, "PresentationCore.dll")) + "  " + Path.Combine(reference, "PresentationCore.dll")).Append(Hash(Path.Combine(reference, "PresentationCore.xml")) + "  " + Path.Combine(reference, "PresentationCore.xml")));
Write("provenance.json", new
{
    reference = "Microsoft.WindowsDesktop.App.Ref 10.0.13, PresentationCore public declaration metadata and XML only",
    declarationGate = "All matching public EventManager registry methods and RoutedEvent methods/properties compare names, types, flags, parameter metadata, and recursive NullabilityInfoContext effective read/write states, including array elements. Canonical reference slots are Unknown; RoutingStrategy value slots are NotNull.",
    annotationRepair = "Scoped annotation directives preserve canonical Unknown states. The additive public constructor retains its original annotations/defaults. A method-scoped SST2306 suppression preserves the XML-required null result without changing behavior.",
    priorEvidence = "records/pre-nullability retains the original frozen sources, metadata, tests, coverage, and the pre-repair nullable-audit failure.",
    composedInputs = "composed-source-before/after.sha256 and composed-dependencies-before/after.sha256 pin the stable PC/PF source trees and explicit dependency/configuration/generator inputs across the coordinated PC build. The composed binary also contains the separate RoutedEventArgs/UIElement work; registry coverage owns only its two stated product files.",
    officialRuntime = "Blocked: native official PresentationCore execution unavailable on this Linux host; no runtime parity claim.",
    contract = new[] { "Non-null nonempty unique owner-local names", "Defined RoutingStrategy", "Non-null delegate handler type", "Non-null owner type", "GetRoutedEventsForOwner searches base classes and returns null when unmatched", "AddOwner returns the existing event identifier", "ToString equals Name" },
    candidatePolicies = new[] { "Ordinal case-sensitive exact-owner name uniqueness; derived same-name registration is allowed", "Repeated AddOwner for the same identity/type is idempotent; different identity with the same name conflicts", "Queries return independent arrays of unique identities in global registration order", "One lock serializes catalog publication, ownership changes, and query snapshots", "No owner static-constructor forcing", "Arbitrary non-null owner Types are accepted, including value and interface types", "Any Type assignable to Delegate is accepted without imposing handler signatures", "Legacy public constructor creates unregistered synthetic identities with null HandlerType/OwnerType; duplicate names remain accepted; AddOwner rejects synthetic events" },
    excluded = new[] { "Class handler APIs and dispatch", "Generated event registration", "UIElement and event schema edits", "Unrelated full suites and examples" },
});
Console.WriteLine("Recorded public metadata/XML, candidate policies, changed-source scope, and binary/source hashes.");
Console.WriteLine("Canonical public declarations and effective nullability: " + (matches ? "PASS" : "FAIL"));
Environment.ExitCode = matches && constructorPreserved ? 0 : 1;

void Write(string name, object value) => File.WriteAllText(Path.Combine(records, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
string Git(string command)
{
    using var process = Process.Start(new ProcessStartInfo("git", command) { WorkingDirectory = root, RedirectStandardOutput = true })!;
    var output = process.StandardOutput.ReadToEnd(); process.WaitForExit();
    if (process.ExitCode != 0) throw new InvalidOperationException(command);
    return output;
}
static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
static object Describe(NullabilityInfo info) => new { readState = info.ReadState.ToString(), writeState = info.WriteState.ToString(), genericTypeArguments = info.GenericTypeArguments.Select(Describe).ToArray(), elementType = info.ElementType is null ? null : Describe(info.ElementType) };

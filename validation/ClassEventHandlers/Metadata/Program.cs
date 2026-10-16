using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

var root = Path.GetFullPath(args[0]);
var recordsIndex = Array.IndexOf(args, "--records");
var records = recordsIndex < 0 ? Path.Combine(root, "validation/ClassEventHandlers/records") : Path.GetFullPath(args[recordsIndex + 1], root);
Directory.CreateDirectory(records);
var reference = Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0");
var core = Directory.GetDirectories(Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.netcore.app.ref")).First(p => Directory.Exists(Path.Combine(p, "ref/net10.0"))) + "/ref/net10.0";
var candidate = Path.Combine(root, "src/RPF.PresentationCore/bin/Release/net10.0");
var dependencies = new[] { "RPF.WindowsBase", "RPF.System.Xaml", "RPF.Core" }.Select(p => Path.Combine(root, "src", p, "bin/Release/net10.0")).ToArray();
var xmlPath = Path.Combine(reference, "PresentationCore.xml");
var members = XDocument.Load(xmlPath).Descendants("member").Where(m => ((string)m.Attribute("name")!).StartsWith("M:System.Windows.EventManager.RegisterClassHandler", StringComparison.Ordinal));
File.WriteAllText(Path.Combine(records, "reference-xml.xml"), new XElement("members", members).ToString());
var declarations = new Dictionary<string, string>();
foreach (var (label, directory) in new[] { ("reference", reference), ("candidate", candidate) })
{
    if (label == "candidate" && args.Contains("--reference-only")) continue;
    var paths = new[] { Path.Combine(directory, "PresentationCore.dll") }
        .Concat(label == "candidate" ? dependencies.SelectMany(p => Directory.GetFiles(p, "*.dll")) : [])
        .Concat(Directory.GetFiles(directory, "*.dll")).Concat(Directory.GetFiles(reference, "*.dll")).Concat(Directory.GetFiles(core, "*.dll"))
        .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var path = Path.Combine(directory, "PresentationCore.dll"); var assembly = context.LoadFromAssemblyPath(path);
    var type = assembly.GetType("System.Windows.EventManager", true)!; var nullable = new NullabilityInfoContext();
    var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(m => m.Name == "RegisterClassHandler")
        .OrderBy(m => m.GetParameters().Length).Select(m => new { m.Name, flags = m.Attributes.ToString(), returnType = m.ReturnType.FullName, nullability = Describe(nullable.Create(m.ReturnParameter)), parameters = m.GetParameters().Select(p => new { p.Name, type = p.ParameterType.FullName, flags = p.Attributes.ToString(), p.HasDefaultValue, nullability = Describe(nullable.Create(p)) }).ToArray() }).ToArray();
    declarations[label] = JsonSerializer.Serialize(methods);
    Write(label + "-metadata.json", new { scope = "Public metadata and effective nullability only; no implementation/private inspection or official native execution.", path, sha256 = Hash(path), assembly = assembly.FullName, methods });
}
if (args.Contains("--reference-only")) { Console.WriteLine("Captured canonical public declaration/XML evidence."); return; }
var matches = declarations["reference"] == declarations["candidate"];
Write("declaration-comparison.json", new { passed = matches, reference = JsonElement.Parse(declarations["reference"]), candidate = JsonElement.Parse(declarations["candidate"]) });
var executedDirectory = Path.Combine(root, "validation/ClassEventHandlers/FocusedTests/bin/Release/net10.0");
var producers = new[] { ("PresentationCore", "RPF.PresentationCore"), ("RPF.WindowsBase", "RPF.WindowsBase"), ("System.Xaml", "RPF.System.Xaml"), ("RPF.Core", "RPF.Core") };
var executionInputs = producers.SelectMany(pair => new[] { ".dll", ".pdb" }.Select(extension =>
{
    var producer = Path.Combine(root, "src", pair.Item2, "bin/Release/net10.0", pair.Item1 + extension);
    var executed = Path.Combine(executedDirectory, pair.Item1 + extension);
    return new { producer, executed, producerSha256 = Hash(producer), executedSha256 = Hash(executed), matches = Hash(producer) == Hash(executed) };
})).ToArray();
Write("execution-inputs.json", executionInputs);
if (executionInputs.Any(p => !p.matches)) throw new InvalidOperationException("Executed product copies differ from pinned producers.");
var baselinePath = Path.Combine(root, "validation/ClassEventHandlers/records/baseline.txt");
var baseline = File.ReadAllText(baselinePath).Trim();
var productPaths = new[] { "src/RPF.PresentationCore/EventManager.Registry.cs", "src/RPF.PresentationCore/UIElement.cs" };
var newPath = "src/RPF.PresentationCore/EventManager.ClassHandlers.cs";
var files = new List<object> { new { path = newPath, ranges = (object?)null } };
foreach (var path in productPaths)
{
    var ranges = new List<object>();
    foreach (var line in Git($"diff {baseline} --unified=0 -- {path}").Split('\n').Where(l => l.StartsWith("@@", StringComparison.Ordinal)))
    {
        var token = line.Split(' ')[2][1..].Split(','); var start = int.Parse(token[0]); var length = token.Length == 1 ? 1 : int.Parse(token[1]);
        if (length != 0) ranges.Add(new { start, end = start + length - 1 });
    }
    files.Add(new { path, ranges });
}
Write("changed-lines.json", new { files });
var newLines = File.ReadAllLines(Path.Combine(root, newPath));
var newDiff = $"diff --git a/{newPath} b/{newPath}\nnew file mode 100644\n--- /dev/null\n+++ b/{newPath}\n@@ -0,0 +1,{newLines.Length} @@\n" + string.Join('\n', newLines.Select(line => "+" + line)) + "\n";
File.WriteAllText(Path.Combine(records, "product.diff"), Git($"diff {baseline} -- {string.Join(' ', productPaths)}") + newDiff);
var inputs = productPaths.Append(newPath).Concat(new[] { "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "src/Directory.Build.props", "src/RPF.PresentationCore/RPF.PresentationCore.csproj", "schema/wpf-events.json", "tools/GenerateWpfEventApi.cs", "build/WpfAssemblyIdentity.props", "build/keys/microsoft-wpf-public.snk" })
    .Concat(Directory.GetFiles(Path.Combine(root, "validation/ClassEventHandlers"), "*.cs", SearchOption.AllDirectories).Where(p => !p.Contains("/obj/", StringComparison.Ordinal)))
    .Concat(Directory.GetFiles(Path.Combine(root, "validation/ClassEventHandlers"), "*.csproj", SearchOption.AllDirectories))
    .Concat(Directory.GetFiles(Path.Combine(root, "validation/ClassEventHandlers"), "*.props"))
    .Concat(Directory.GetFiles(Path.Combine(root, "validation/ClassEventHandlers"), "*.targets"))
    .Concat(new[] { candidate }.Concat(dependencies).SelectMany(p => Directory.GetFiles(p, "*.dll").Concat(Directory.GetFiles(p, "*.pdb"))))
    .Concat(Directory.GetFiles(Path.Combine(root, "validation/ClassEventHandlers/FocusedTests/bin/Release/net10.0"), "*.dll").Concat(Directory.GetFiles(Path.Combine(root, "validation/ClassEventHandlers/FocusedTests/bin/Release/net10.0"), "*.pdb")))
    .Concat(new[] { Path.Combine(reference, "PresentationCore.dll"), xmlPath, Path.Combine(reference, "WindowsBase.dll") }).Distinct().Order(StringComparer.Ordinal);
File.WriteAllLines(Path.Combine(records, "input-sha256.txt"), inputs.Select(p => Hash(Path.Combine(root, p)) + "  " + p));
Write("provenance.json", new
{
    baseline,
    productBuild = "source /workspace/setup/activate.sh; export DOTNET_PROCESSOR_COUNT=2; dotnet build src/RPF.PresentationCore/RPF.PresentationCore.csproj -c Release -f net10.0 -p:BuildProjectReferences=false -p:UseSharedCompilation=false -m:1 --no-restore --disable-build-servers -v:minimal",
    focusedBuild = "dotnet build validation/ClassEventHandlers/FocusedTests/FocusedTests.csproj -c Release -m:1 --no-restore --disable-build-servers -v:minimal",
    collector = "dotnet run --project validation/ClassEventHandlers/FocusedTests/FocusedTests.csproj -c Release --no-build --no-restore -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/artifacts/class-event-handlers",
    gate = "dotnet run --project validation/ChangedCodeCoverage --no-build --no-restore -- --source-root /workspace/ReactivePresentationFoundation --report /workspace/ReactivePresentationFoundation/artifacts/class-event-handlers/coverage.cobertura.xml --receipt validation/ClassEventHandlers/records/changed-coverage.json --manifest validation/ClassEventHandlers/records/changed-lines.json",
    canonical = "Microsoft.WindowsDesktop.App.Ref 10.0.13 public metadata/XML; both overload signatures, names, flags, defaults, and effective read/write nullability compare exactly.",
    native = "Official PresentationCore native execution unavailable on this Linux host. No official runtime differential or WPF exception/ordering/static-constructor behavior claim.",
    candidatePolicies = new[] { "UIElement and ContentElement subclasses may register; only actual UIElement routes dispatch today. No UIElement3D type/route implemented.", "Input hook remains first as prior RPF policy; class callbacks then derived-before-base, then existing instance callbacks. This is not verified native WPF hook ordering.", "Each multicast entry independently tests Handled; duplicates retained; registration order within exact type/event.", "Route captures class and instance arrays before first handler; publication during routing is visible to subsequent routes, including nested routes.", "Registered event handlers must exactly match HandlerType or be universal RoutedEventHandler. Synthetic events lack HandlerType and preserve existing adapter signature policy.", "All adapters reuse existing UIElement custom delegate signature compiler; exact object sender, void result, RoutedEventArgs-derived second argument. Original invocation entries reach protected virtual InvokeEventHandler; no DynamicInvoke exception wrapping.", "One registry lock serializes publication and each type-hierarchy snapshot; no user delegate invoked while holding it. No forced class static constructors; no unregister API.", "ContentElement registration is retained in the actual catalog; ContentElement has no public RaiseEvent/delivery implementation, so registration does not imply content routing support." },
    coverage = "Single unfiltered product-DLL collector run, exact full new-file plus all added/modified old-file ranges from baseline. No source modules used.",
    genuine = "Genuine caller is compiled once against pinned official reference assemblies only; hash-pinned source and binary reused unchanged when executing against candidate. This verifies caller compatibility, not official runtime behavior."
});
Console.WriteLine("Public declarations/nullability: " + (matches ? "PASS" : "FAIL")); Environment.ExitCode = matches ? 0 : 1;

void Write(string name, object value) => File.WriteAllText(Path.Combine(records, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
string Git(string command) { using var process = Process.Start(new ProcessStartInfo("git", command) { WorkingDirectory = root, RedirectStandardOutput = true })!; var output = process.StandardOutput.ReadToEnd(); process.WaitForExit(); if (process.ExitCode != 0) throw new InvalidOperationException(command); return output; }
static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
static object Describe(NullabilityInfo info) => new { readState = info.ReadState.ToString(), writeState = info.WriteState.ToString() };

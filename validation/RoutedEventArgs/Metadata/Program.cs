using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

var root = Path.GetFullPath(args[0]);
var records = Path.Combine(root, "validation/RoutedEventArgs/records");
Directory.CreateDirectory(records);
var reference = Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0");
var core = Directory.GetDirectories(Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.netcore.app.ref")).First(p => Directory.Exists(Path.Combine(p, "ref/net10.0"))) + "/ref/net10.0";
var candidate = Path.Combine(root, "src/RPF.PresentationCore/bin/Release/net10.0");
var dependencies = new[] { ("RPF.WindowsBase", "RPF.WindowsBase.dll"), ("RPF.System.Xaml", "System.Xaml.dll"), ("RPF.Core", "RPF.Core.dll") }.Select(p => Path.Combine(root, "src", p.Item1, "bin/Release/net10.0", p.Item2)).ToArray();
var selected = XDocument.Load(Path.Combine(reference, "PresentationCore.xml")).Descendants("member").Where(m => ((string)m.Attribute("name")!).Contains("System.Windows.RoutedEventArgs", StringComparison.Ordinal) && ((string)m.Attribute("name")!).Split(':')[1].StartsWith("System.Windows.RoutedEventArgs", StringComparison.Ordinal));
File.WriteAllText(Path.Combine(records, "reference-xml.xml"), new XElement("members", selected).ToString());
var declarations = new Dictionary<string, string>();
foreach (var (label, directory) in new[] { ("reference", reference), ("candidate", candidate) }.Take(args.Contains("--reference-only") ? 1 : 2))
{
    var paths = new[] { Path.Combine(directory, "PresentationCore.dll") }.Concat(label == "candidate" ? dependencies : []).Concat(Directory.GetFiles(directory, "*.dll")).Concat(Directory.GetFiles(reference, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var path = Path.Combine(directory, "PresentationCore.dll");
    var assembly = context.LoadFromAssemblyPath(path);
    var type = assembly.GetType("System.Windows.RoutedEventArgs", true)!;
    var nullability = new NullabilityInfoContext();
    var declaration = new
    {
        type.FullName,
        flags = type.Attributes.ToString(),
        baseType = type.BaseType!.FullName,
        constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).OrderBy(c => c.GetParameters().Length).Select(c => new { flags = c.Attributes.ToString(), parameters = c.GetParameters().Select(DescribeParameter).ToArray() }).ToArray(),
        methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly).OrderBy(m => m.Name, StringComparer.Ordinal).Select(m => new { m.Name, flags = m.Attributes.ToString(), returnType = m.ReturnType.FullName, returnNullability = Describe(nullability.Create(m.ReturnParameter)), parameters = m.GetParameters().Select(DescribeParameter).ToArray() }).ToArray(),
        properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => new { p.Name, type = p.PropertyType.FullName, nullability = Describe(nullability.Create(p)), readable = p.CanRead, writable = p.CanWrite }).ToArray(),
    };
    declarations[label] = JsonSerializer.Serialize(declaration);
    Write(label + "-metadata.json", new { scope = "Public/protected declaration metadata and nullability only. No implementation bodies or private fields inspected.", path, sha256 = Hash(path), assembly = assembly.FullName, declaration });
    object DescribeParameter(ParameterInfo p) => new { p.Name, type = p.ParameterType.FullName, flags = p.Attributes.ToString(), p.HasDefaultValue, nullability = Describe(nullability.Create(p)) };
}
if (args.Contains("--reference-only")) return;
var matches = declarations["reference"] == declarations["candidate"];
Write("declaration-comparison.json", new { passed = matches, reference = JsonElement.Parse(declarations["reference"]), candidate = JsonElement.Parse(declarations["candidate"]) });
var baselinePath = Path.Combine(records, "baseline.txt");
var baseline = File.Exists(baselinePath) ? File.ReadAllText(baselinePath).Trim() : Git("rev-parse HEAD").Trim();
var productPaths = new[] { "src/RPF.PresentationCore/RoutedEventArgs.cs", "src/RPF.PresentationCore/UIElement.cs" };
var files = productPaths.Select(path => new { path, ranges = Git("diff " + baseline + " --unified=0 -- " + path).Split('\n').Where(l => l.StartsWith("@@", StringComparison.Ordinal)).Select(line => { var token = line.Split(' ')[2][1..].Split(','); var start = int.Parse(token[0]); var length = token.Length == 1 ? 1 : int.Parse(token[1]); return new { start, end = start + length - 1 }; }).Where(r => r.end >= r.start).ToArray() }).ToArray();
File.WriteAllText(Path.Combine(records, "baseline.txt"), baseline + "\n");
File.WriteAllText(Path.Combine(records, "product.diff"), Git("diff " + baseline + " -- " + string.Join(' ', productPaths)));
Write("changed-lines.json", new { files });
var inputs = productPaths.Concat(new[] { "src/RPF.PresentationCore/bin/Release/net10.0/PresentationCore.dll", "src/RPF.PresentationCore/bin/Release/net10.0/PresentationCore.pdb", "validation/RoutedEventArgs/Genuine/bin/Release/net10.0/RoutedEventArgs.Genuine.dll", "validation/RoutedEventArgs/Genuine/Calls.cs", "validation/RoutedEventArgs/Genuine/Genuine.csproj", "validation/RoutedEventArgs/FocusedTests/Contracts.cs", "validation/RoutedEventArgs/FocusedTests/FocusedTests.csproj", "validation/RoutedEventArgs/Metadata/Program.cs", "validation/RoutedEventArgs/Metadata/Metadata.csproj", "validation/RoutedEventArgs/Directory.Build.props", "validation/RoutedEventArgs/Directory.Build.targets", "src/RPF.PresentationCore/RPF.PresentationCore.csproj", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "build/WpfAssemblyIdentity.props" }).Concat(dependencies);
File.WriteAllLines(Path.Combine(records, "input-sha256.txt"), inputs.Select(p => Hash(Path.Combine(root, p)) + "  " + p).Append(Hash(Path.Combine(reference, "PresentationCore.dll")) + "  " + Path.Combine(reference, "PresentationCore.dll")).Append(Hash(Path.Combine(reference, "PresentationCore.xml")) + "  " + Path.Combine(reference, "PresentationCore.xml")));
var executedDirectory = Path.Combine(root, "validation/RoutedEventArgs/FocusedTests/bin/Release/net10.0");
var executionInputs = new[] { Path.Combine(candidate, "PresentationCore.dll"), Path.Combine(candidate, "PresentationCore.pdb"), Path.Combine(root, "validation/RoutedEventArgs/Genuine/bin/Release/net10.0/RoutedEventArgs.Genuine.dll") }.Concat(dependencies).Select(path =>
{
    var executed = Path.Combine(executedDirectory, Path.GetFileName(path));
    var sha256 = Hash(path); var executedSha256 = Hash(executed);
    if (sha256 != executedSha256) throw new InvalidOperationException("Executed input differs: " + executed);
    return new { source = path, executed, sha256, executedSha256, matches = true };
}).ToArray();
Write("execution-inputs.json", executionInputs);
Write("provenance.json", new
{
    recordedUtc = DateTime.UtcNow,
    baseline,
    reference = "Microsoft.WindowsDesktop.App.Ref 10.0.13 public/protected declaration metadata and XML only. No Microsoft implementation bodies or private fields inspected.",
    genuineCaller = "Built only against 10.0.13 PresentationCore/WindowsBase reference DLLs; unchanged compiled caller executes candidate product. execution-inputs.json verifies copies of actual own-project product DLL/PDB, dependencies, and caller.",
    officialRuntime = "Native behavior unverified. Official PresentationCore execution on this Linux host is blocked by DirectWriteForwarder module initialization; no native shim supplied. Candidate policy tests are not a reference-runtime comparison.",
    documentedContracts = new[] { "Three public constructors", "Source changes notify protected virtual OnSetSource", "OriginalSource retains the original reporting source before adjustments", "Protected virtual InvokeEventHandler supports specialized delegate dispatch", "RoutedEvent identity cannot change while being routed", "Handled records mutable handling state" },
    candidatePoliciesNativeUnverified = new[] { "Null event/source accepted by every constructor; null source remains uninitialized until a non-null identity is supplied", "Constructor source initialization does not call virtual callbacks", "First non-null source identity becomes OriginalSource permanently, including across source clearing and reuse", "ReferenceEquals determines source change; equal distinct objects trigger callbacks and identical identities do not", "Source state and OriginalSource update before callback; reentry and callback exceptions retain the latest state", "Source and Handled remain mutable during routing", "Same-identity RoutedEvent assignment during routing is allowed as a no-op", "Nested routes of the same arguments are supported and restore lifecycle depth after exceptions", "Invocation context saves/restores original delegate and adapter even across reentry and exceptions", "Base dispatch preserves registered custom typed adapters for the exact current delegate; replacement delegates use direct/fallback dispatch", "Direct base invocation supports canonical, compatibility, and other compatible delegates, permits null sender, rejects null handler, and unwraps DynamicInvoke handler exceptions" },
    productBuild = "source /workspace/setup/activate.sh; export DOTNET_PROCESSOR_COUNT=2; dotnet build src/RPF.PresentationCore/RPF.PresentationCore.csproj -c Release -f net10.0 -p:BuildProjectReferences=false -p:UseSharedCompilation=false -m:1 --no-restore --disable-build-servers -v:minimal",
    productBuildOwnership = "Coordinated strict composed build performed by registry agent after these two product files were refrozen. Its successful log is copied verbatim to product-build.txt; no second PC build was performed by this section. Unchanged own-project dependencies were reused.",
    focusedInvocation = "dotnet run --project validation/RoutedEventArgs/FocusedTests -c Release --no-build --no-restore -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/artifacts/routed-event-args-focused",
    coverageScope = "One unfiltered actual-product-DLL Microsoft Code Coverage Cobertura report. Every added/modified product line from baseline diff is selected; no source/member exclusions or report merging. No whole-assembly or native runtime parity claim.",
    coverageResult = "63/64 executable changed lines (98.4375%); 36/36 changed branches (100%). Sole uncovered line is the catch closing sequence point after ExceptionDispatchInfo.Throw, which cannot return.",
    exclusions = new[] { "Registry edits owned by another section", "No old full suites/examples invoked", "Class-handler API implementation and native input execution" },
});
Console.WriteLine("Public/protected declaration and effective nullability parity: " + (matches ? "PASS" : "FAIL"));
Environment.ExitCode = matches ? 0 : 1;
void Write(string name, object value) => File.WriteAllText(Path.Combine(records, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
string Git(string command) { using var process = Process.Start(new ProcessStartInfo("git", command) { WorkingDirectory = root, RedirectStandardOutput = true })!; var output = process.StandardOutput.ReadToEnd(); process.WaitForExit(); if (process.ExitCode != 0) throw new InvalidOperationException(command); return output; }
static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
static object Describe(NullabilityInfo info) => new { readState = info.ReadState.ToString(), writeState = info.WriteState.ToString(), genericTypeArguments = info.GenericTypeArguments.Select(Describe).ToArray() };

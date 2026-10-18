using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args.Length != 3 || args[2].Length != 40 || args[2].Any(c => !Uri.IsHexDigit(c)))
    throw new ArgumentException("Use <repository-root> <NEW-absolute-records-directory> <40-hex-reviewed-baseline>. This limited extractor does not replace the exact two-type metadata gate.");
var root = Path.GetFullPath(args[0]);
var records = Path.GetFullPath(args[1]);
var baseline = args[2];
if (!Path.IsPathFullyQualified(args[1]) || Directory.Exists(records) || File.Exists(records))
    throw new ArgumentException("A new absolute records directory is required; historical receipts must not be overwritten.");
Directory.CreateDirectory(records);
var reference = Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0");
var core = Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.netcore.app.ref/10.0.13/ref/net10.0");
var candidate = Path.Combine(root, "src/RPF.PresentationCore/bin/Release/net10.0");
var dependencies = new[] { ("RPF.WindowsBase", "WindowsBase.dll"), ("RPF.System.Xaml", "System.Xaml.dll"), ("RPF.Core", "RPF.Core.dll") }.Select(p => Path.Combine(root, "src", p.Item1, "bin/Release/net10.0", p.Item2)).ToArray();
var selected = XDocument.Load(Path.Combine(reference, "PresentationCore.xml")).Descendants("member").Where(m => ((string)m.Attribute("name")!).Contains("System.Windows.RoutedEventArgs", StringComparison.Ordinal) && ((string)m.Attribute("name")!).Split(':')[1].StartsWith("System.Windows.RoutedEventArgs", StringComparison.Ordinal));
File.WriteAllText(Path.Combine(records, "reference-xml.xml"), new XElement("members", selected).ToString());
var declarations = new Dictionary<string, string>();
foreach (var (label, directory) in new[] { ("reference", reference), ("candidate", candidate) })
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
var matches = declarations["reference"] == declarations["candidate"];
Write("declaration-comparison.json", new { passed = matches, scope = "Legacy RoutedEventArgs declaration/effective-nullability subset only; attributes and the new struct require the separate exact two-type metadata gate.", reference = JsonElement.Parse(declarations["reference"]), candidate = JsonElement.Parse(declarations["candidate"]) });
var productPaths = new[] { "src/RPF.PresentationCore/RoutedEventArgs.cs", "src/RPF.PresentationCore/RoutedEventHandlerInfo.cs" };
var files = productPaths.Select(path => new { path, ranges = path.EndsWith("RoutedEventHandlerInfo.cs", StringComparison.Ordinal) ? new[] { new { start = 1, end = File.ReadLines(Path.Combine(root, path)).Count() } } : Git("diff " + baseline + " --unified=0 -- " + path).Split('\n').Where(l => l.StartsWith("@@", StringComparison.Ordinal)).Select(line => { var token = line.Split(' ')[2][1..].Split(','); var start = int.Parse(token[0]); var length = token.Length == 1 ? 1 : int.Parse(token[1]); return new { start, end = start + length - 1 }; }).Where(r => r.end >= r.start).ToArray() }).ToArray();
File.WriteAllText(Path.Combine(records, "baseline.txt"), baseline + "\n");
File.WriteAllText(Path.Combine(records, "product.diff"), Git("diff " + baseline + " -- " + string.Join(' ', productPaths)));
Write("changed-lines.json", new { files });
File.WriteAllText(Path.Combine(records, "new-struct-source.cs.txt"), File.ReadAllText(Path.Combine(root, productPaths[1])));
File.WriteAllLines(Path.Combine(records, "product-source-sha256.txt"), productPaths.Select(p => Hash(Path.Combine(root, p)) + "  " + p));
var inputs = productPaths.Concat(new[] { "src/RPF.PresentationCore/bin/Release/net10.0/PresentationCore.dll", "src/RPF.PresentationCore/bin/Release/net10.0/PresentationCore.pdb", "validation/RoutedEventArgs/Genuine/bin/Release/net10.0/RoutedEventArgs.Genuine.dll", "validation/RoutedEventArgs/Genuine/Calls.cs", "validation/RoutedEventArgs/Genuine/Genuine.csproj", "validation/RoutedEventArgs/FocusedTests/Contracts.cs", "validation/RoutedEventArgs/FocusedTests/FocusedTests.csproj", "validation/RoutedEventArgs/Metadata/Program.cs", "validation/RoutedEventArgs/Metadata/Metadata.csproj", "validation/RoutedEventArgs/Directory.Build.props", "validation/RoutedEventArgs/Directory.Build.targets", "validation/RoutedEventDispatchV3152/FocusedTests/Contracts.cs", "validation/RoutedEventDispatchV3152/FocusedTests/FocusedTests.csproj", "validation/RoutedEventDispatchV3152/Directory.Build.props", "validation/RoutedEventDispatchV3152/Directory.Build.targets", "validation/ClassEventHandlers/FocusedTests/Contracts.cs", "validation/ContentElementRouting/FocusedTests/Contracts.cs", "src/RPF.PresentationCore/RPF.PresentationCore.csproj", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "build/WpfAssemblyIdentity.props" }).Concat(dependencies);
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
    genuineCaller = "execution-inputs.json verifies matching bytes at the fixture/own-project paths only. This metadata utility does not build the genuine caller or execute tests; fresh root build/test receipts are required.",
    officialRuntime = "No genuine Windows/native behavior is established by this metadata utility. Earlier Linux DirectWriteForwarder failures and historical candidate test results are not fresh execution evidence.",
    documentedContracts = new[] { "Three public constructors", "Source changes notify protected virtual OnSetSource", "OriginalSource retains the original reporting source before adjustments", "Protected virtual InvokeEventHandler supports specialized delegate dispatch", "RoutedEvent identity cannot change while being routed", "Handled records mutable handling state" },
    candidatePoliciesNativeUnverified = new[] { "Null event/source constructor and Source/OriginalSource identity policies remain existing RPF behavior", "Source and Handled remain mutable during routing; same-identity RoutedEvent assignment remains accepted", "Nested routing preserves the existing separate route-depth guard", "Canonical internal InvokeHandler(Delegate handler, object target) clears/restores adapter context and calls protected virtual InvokeEventHandler with the original values", "The preserved RPF internal three-argument InvokeHandler adapter overload retains registered adapters and reentrant context; it is not a genuine WPF overload", "For the exact active registered delegate, base InvokeEventHandler invokes its adapter before target/event validation; existing compatibility and mismatched-delegate registration bypasses are retained", "Unadapted base InvokeEventHandler validates genericHandler, genericTarget and associated RoutedEvent in that order; RoutedEventHandler executes directly and other delegates use DynamicInvoke with its reflection exception envelope", "RoutedEventHandlerInfo internal dispatch applies handled preference, directly invokes RoutedEventHandler without the virtual hook, and routes other delegates through the canonical two-argument seam", "InvokingHandler follows boolean try/finally reset semantics, not saved nesting depth; no UserInitiated, MarkAsUserInitiated, ClearUserInitiated or setter-security lifecycle is implemented" },
    productBuild = "Not performed by this utility; retain fresh root strict-build log and reviewed source/binary mapping separately.",
    focusedInvocation = "Not performed by this utility; retain fresh root ten-test fixture, seven revised tests and applicable regression receipts separately.",
    coverageScope = "Proposed changed-lines.json selects modified Args ranges against the explicit baseline and the whole new struct, including an untracked struct. Root must review the manifest and collect one unfiltered actual-product-DLL report from the new focused fixture; no exclusions or report merging.",
    coverageResult = "Not measured by this utility. Require fresh root line >=98% and branch >=98%; zero denominator is N/A only after actual measurement. Historical 63/64 and 36/36 results do not apply.",
    exactMetadataGate = "Required separately for both RoutedEventArgs and RoutedEventHandlerInfo using the unchanged hash-pinned FullMetadata engine: complete public/protected raw metadata, owner identity, flags, attributes, parameter names and nullability; no normalization. This legacy subset result cannot accept that gate.",
    exclusions = new[] { "User-input/native security lifecycle", "Genuine Windows runtime execution", "Historical fixture build/coverage receipts as evidence of this revision" },
});
Console.WriteLine("Legacy RoutedEventArgs declaration/effective-nullability subset: " + (matches ? "PASS" : "FAIL") + "; exact two-type metadata and root execution/coverage gates remain separate.");
Environment.ExitCode = matches ? 0 : 1;
void Write(string name, object value) => File.WriteAllText(Path.Combine(records, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
string Git(string command) { using var process = Process.Start(new ProcessStartInfo("git", command) { WorkingDirectory = root, RedirectStandardOutput = true })!; var output = process.StandardOutput.ReadToEnd(); process.WaitForExit(); if (process.ExitCode != 0) throw new InvalidOperationException(command); return output; }
static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
static object Describe(NullabilityInfo info) => new { readState = info.ReadState.ToString(), writeState = info.WriteState.ToString(), genericTypeArguments = info.GenericTypeArguments.Select(Describe).ToArray() };

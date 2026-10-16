using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

var root = Path.GetFullPath(args[0]);
var configuration = args.Length > 1 ? args[1] : "Release";
var records = args.Length > 2 ? Path.GetFullPath(args[2], root) : Path.Combine(root, "validation/HandledEventRouting/records", configuration);
Directory.CreateDirectory(records);
var reference = Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0");
var core = Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.netcore.app.ref/10.0.9/ref/net10.0");
if (!Directory.Exists(core)) core = Directory.GetDirectories(Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.netcore.app.ref")).First(p => Directory.Exists(Path.Combine(p, "ref/net10.0"))) + "/ref/net10.0";
var candidate = Path.Combine(root, "src/RPF.PresentationCore/bin", configuration, "net10.0");
var dependencies = new[] { ("RPF.WindowsBase", "RPF.WindowsBase.dll"), ("RPF.System.Xaml", "System.Xaml.dll"), ("RPF.Core", "RPF.Core.dll") }.Select(p => Path.Combine(root, "src", p.Item1, "bin", configuration, "net10.0", p.Item2)).ToArray();
var documented = XDocument.Load(Path.Combine(reference, "PresentationCore.xml")).Descendants("member").Single(m => (string?)m.Attribute("name") == "M:System.Windows.UIElement.AddHandler(System.Windows.RoutedEvent,System.Delegate,System.Boolean)");
File.WriteAllText(Path.Combine(records, "reference-xml.xml"), documented.ToString());
var declarations = new Dictionary<string, string>();
foreach (var (name, directory) in new[] { ("reference", reference), ("candidate", candidate) })
{
    var paths = new[] { Path.Combine(directory, "PresentationCore.dll") }.Concat(name == "candidate" ? dependencies : []).Concat(Directory.GetFiles(directory, "*.dll")).Concat(Directory.GetFiles(reference, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var path = Path.Combine(directory, "PresentationCore.dll");
    var assembly = context.LoadFromAssemblyPath(path);
    var type = assembly.GetType("System.Windows.UIElement", true)!;
    var method = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Single(m => m.Name == "AddHandler" && m.GetParameters().Length == 3);
    var nullability = new NullabilityInfoContext();
    var declaration = new { declaringType = type.FullName, method.Name, flags = method.Attributes.ToString(), returnType = method.ReturnType.FullName, returnNullability = Describe(nullability.Create(method.ReturnParameter)), parameters = method.GetParameters().Select(p => new { p.Name, type = p.ParameterType.FullName, flags = p.Attributes.ToString(), p.HasDefaultValue, nullability = Describe(nullability.Create(p)) }).ToArray(), interfaceHasOverload = assembly.GetType("System.Windows.IInputElement", true)!.GetMethods().Any(m => m.Name == "AddHandler" && m.GetParameters().Length == 3) };
    declarations.Add(name, JsonSerializer.Serialize(declaration));
    var data = new { scope = "Public declaration metadata and effective parameter/return nullability only; metadata-only loading; no target method bodies or private fields inspected or executed.", path, sha256 = Hash(path), assembly = assembly.FullName, declaration };
    File.WriteAllText(Path.Combine(records, name + "-metadata.json"), JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
}
var matches = declarations["reference"] == declarations["candidate"];
File.WriteAllText(Path.Combine(records, "declaration-comparison.json"), JsonSerializer.Serialize(new { passed = matches, reference = JsonElement.Parse(declarations["reference"]), candidate = JsonElement.Parse(declarations["candidate"]) }, new JsonSerializerOptions { WriteIndented = true }));
var baseline = Git("rev-parse HEAD").Trim();
var productPaths = new[] { "src/RPF.PresentationCore/UIElement.cs", "src/RPF.PresentationCore/DrawingContext.Viewport3D.cs", "src/RPF.PresentationCore/Media3D/SceneHitTester.cs" };
var diff = Git("diff --unified=0 -- " + string.Join(' ', productPaths));
var files = new List<object>();
foreach (var path in productPaths)
{
    var ranges = new List<object>();
    foreach (var line in Git("diff --unified=0 -- " + path).Split('\n').Where(l => l.StartsWith("@@", StringComparison.Ordinal)))
    {
        var token = line.Split(' ')[2][1..].Split(','); var start = int.Parse(token[0]); var length = token.Length == 1 ? 1 : int.Parse(token[1]);
        if (length != 0) ranges.Add(new { start, end = start + length - 1 });
    }
    files.Add(new { path, ranges });
}
File.WriteAllText(Path.Combine(records, "baseline.txt"), baseline + "\n");
File.WriteAllText(Path.Combine(records, "product.diff"), diff);
File.WriteAllText(Path.Combine(records, "changed-lines.json"), JsonSerializer.Serialize(new { files }, new JsonSerializerOptions { WriteIndented = true }));
var inputs = new[] { $"src/RPF.PresentationCore/bin/{configuration}/net10.0/PresentationCore.dll", $"src/RPF.PresentationCore/bin/{configuration}/net10.0/PresentationCore.pdb", $"src/RPF.WindowsBase/bin/{configuration}/net10.0/RPF.WindowsBase.dll", $"src/RPF.System.Xaml/bin/{configuration}/net10.0/System.Xaml.dll", $"src/RPF.Core/bin/{configuration}/net10.0/RPF.Core.dll", $"src/RPF.PresentationCore/bin/{configuration}/net10.0/RPF.WindowsBase.dll", $"src/RPF.PresentationCore/bin/{configuration}/net10.0/System.Xaml.dll", $"src/RPF.PresentationCore/bin/{configuration}/net10.0/RPF.Core.dll", "validation/HandledEventRouting/Genuine/bin/Debug/net10.0/HandledEventRouting.Genuine.dll", "src/RPF.PresentationCore/UIElement.cs", "src/RPF.PresentationCore/DrawingContext.Viewport3D.cs", "src/RPF.PresentationCore/Media3D/SceneHitTester.cs", "schema/wpf-events.json" };
File.WriteAllLines(Path.Combine(records, "input-sha256.txt"), inputs.Select(p => Hash(Path.Combine(root, p)) + "  " + p).Append(Hash(Path.Combine(reference, "PresentationCore.dll")) + "  " + Path.Combine(reference, "PresentationCore.dll")).Append(Hash(Path.Combine(reference, "PresentationCore.xml")) + "  " + Path.Combine(reference, "PresentationCore.xml")));
Console.WriteLine("Recorded public metadata, exact changed-line scope, and binary/source hashes.");
Console.WriteLine("Public signature and effective nullability parity: " + (matches ? "PASS" : "FAIL"));
Environment.ExitCode = matches ? 0 : 1;
string Git(string command) { using var process = Process.Start(new ProcessStartInfo("git", command) { WorkingDirectory = root, RedirectStandardOutput = true })!; var output = process.StandardOutput.ReadToEnd(); process.WaitForExit(); if (process.ExitCode != 0) throw new InvalidOperationException(command); return output; }
static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
static object Describe(NullabilityInfo info) => new { readState = info.ReadState.ToString(), writeState = info.WriteState.ToString(), genericTypeArguments = info.GenericTypeArguments.Select(Describe).ToArray(), elementType = info.ElementType is null ? null : Describe(info.ElementType) };

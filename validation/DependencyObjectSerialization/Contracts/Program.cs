using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

if (args is not [var wpf, var framework, var candidate, var output]) throw new ArgumentException("Use WPF-REF FRAMEWORK-REF CANDIDATE-DIR NEW-OUTPUT.");
var referencePaths = new[] { "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml" }.Select(n => Path.Combine(wpf, n + ".dll")).ToArray();
var candidatePaths = new[] { "RPF.Core", "RPF.WindowsBase", "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml" }.Select(n => Path.Combine(candidate, n + ".dll")).ToArray();
using var expectedContext = Context(referencePaths, wpf, framework);
using var actualContext = Context(candidatePaths, wpf, framework);
var expectedType = expectedContext.LoadFromAssemblyPath(Path.Combine(wpf, "WindowsBase.dll")).GetType("System.Windows.DependencyObject", true)!;
var actualType = actualContext.LoadFromAssemblyPath(Path.Combine(candidate, "RPF.WindowsBase.dll")).GetType(expectedType.FullName!, true)!;
var expected = Shape(expectedType);
var actual = Shape(actualType);
var matches = JsonSerializer.Serialize(expected) == JsonSerializer.Serialize(actual);
if (File.Exists(output)) throw new IOException("Output must be new.");
File.WriteAllText(output, JsonSerializer.Serialize(new { scope = "Canonical ShouldSerializeProperty declaration and per-position nullable metadata only; metadata-only loading without execution or Microsoft body reading.", reference = referencePaths.Select(Guard), candidate = candidatePaths.Select(Guard), expected, actual, matches }, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine("Canonical serialization hook metadata match: " + matches);
return matches ? 0 : 1;

static object Shape(Type type)
{
    var method = type.GetMethod("ShouldSerializeProperty", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly) ?? throw new MissingMethodException(type.FullName, "ShouldSerializeProperty");
    var context = new NullabilityInfoContext();
    return new { method.Name, flags = method.Attributes.ToString(), returnType = method.ReturnType.FullName, positions = method.GetParameters().Prepend(method.ReturnParameter).Select(p => new { p.Name, type = p.ParameterType.FullName, read = context.Create(p).ReadState.ToString(), write = context.Create(p).WriteState.ToString() }).ToArray() };
}

static MetadataLoadContext Context(IEnumerable<string> primary, string wpf, string framework)
{
    var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    foreach (var path in primary.Concat(Directory.GetFiles(wpf, "*.dll")).Concat(Directory.GetFiles(framework, "*.dll"))) paths.TryAdd(AssemblyName.GetAssemblyName(path).Name!, path);
    return new(new PathAssemblyResolver(paths.Values), "System.Runtime");
}

static object Guard(string path) => new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), bytes = new FileInfo(path).Length };

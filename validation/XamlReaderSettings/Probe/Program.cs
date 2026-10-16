using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var path = Path.GetFullPath(args[0]);
var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
var type = assembly.GetType("System.Xaml.XamlReaderSettings", true)!;
var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
var booleans = properties.Where(p => p.PropertyType == typeof(bool)).ToArray();
var rows = new List<object>();
object New() => Activator.CreateInstance(type)!;
object Copy(object? value) => Activator.CreateInstance(type, [value])!;
object?[] State(object value) => properties.Select(p => p.GetValue(value) switch { Assembly a => a.FullName, Uri u => u.OriginalString, var v => v }).ToArray();
var defaults = New();
rows.Add(new { name = "defaults", state = State(defaults) });
try { rows.Add(new { name = "null-copy", state = State(Copy(null)) }); }
catch (TargetInvocationException error) { rows.Add(new { name = "null-copy", error = error.InnerException!.GetType().FullName, parameter = (error.InnerException as ArgumentException)?.ParamName }); }
var uris = new Uri?[] { null, new("relative/../path?x=1", UriKind.Relative), new("https://example.test/base?q=1#fragment"), new("", UriKind.Relative) };
var assemblies = new Assembly?[] { null, typeof(object).Assembly, assembly };
for (var mask = 0; mask < 1 << booleans.Length; mask++)
foreach (var uri in uris)
foreach (var local in assemblies)
{
    var value = New();
    for (var index = 0; index < booleans.Length; index++) booleans[index].SetValue(value, (mask & (1 << index)) != 0);
    type.GetProperty("BaseUri")!.SetValue(value, uri);
    type.GetProperty("LocalAssembly")!.SetValue(value, local);
    var copy = Copy(value);
    var state = State(value);
    var equal = JsonSerializer.Serialize(state) == JsonSerializer.Serialize(State(copy));
    var uriIdentity = ReferenceEquals(uri, type.GetProperty("BaseUri")!.GetValue(copy));
    var assemblyIdentity = ReferenceEquals(local, type.GetProperty("LocalAssembly")!.GetValue(copy));
    foreach (var boolean in booleans) boolean.SetValue(value, !(bool)boolean.GetValue(value)!);
    type.GetProperty("BaseUri")!.SetValue(value, null);
    type.GetProperty("LocalAssembly")!.SetValue(value, null);
    var isolated = JsonSerializer.Serialize(state) == JsonSerializer.Serialize(State(copy));
    rows.Add(new { name = "copy", mask, uri = uri?.OriginalString, local = local == assembly ? "System.Xaml" : local?.FullName, equal, uriIdentity, assemblyIdentity, isolated });
}
File.WriteAllText(args[1], JsonSerializer.Serialize(new { assembly = assembly.FullName, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), properties = properties.Select(p => p.Name), rows }, new JsonSerializerOptions { WriteIndented = true }));

using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var path = Path.GetFullPath(args[0]);
var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
var type = assembly.GetType("System.Xaml.XamlObjectReaderSettings", true)!;
var baseType = type.BaseType!;
var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
var booleans = properties.Where(p => p.PropertyType == typeof(bool)).ToArray();
var rows = new List<object>();
object New() => Activator.CreateInstance(type)!;
object Copy(object? value) => Activator.CreateInstance(baseType, [value])!;
object?[] State(object value) => properties.Where(p => p.DeclaringType != type || type.IsInstanceOfType(value)).Select(p => p.GetValue(value) switch { Assembly a => a == assembly ? "System.Xaml" : a.FullName, Uri u => u.OriginalString, var v => v }).ToArray();
rows.Add(new { name = "defaults", state = State(New()) });
rows.Add(new { name = "null-base-copy", state = State(Copy(null)) });
rows.Add(new { name = "declared-constructors", count = type.GetConstructors().Length, objectCopy = type.GetConstructor([type]) is not null, baseCopy = type.GetConstructor([baseType]) is not null });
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
    var copyState = State(copy);
    var equal = JsonSerializer.Serialize(copyState) == JsonSerializer.Serialize(State(value).Where((_, i) => properties[i].DeclaringType != type));
    var uriIdentity = ReferenceEquals(uri, type.GetProperty("BaseUri")!.GetValue(copy));
    var assemblyIdentity = ReferenceEquals(local, type.GetProperty("LocalAssembly")!.GetValue(copy));
    foreach (var boolean in booleans) boolean.SetValue(value, !(bool)boolean.GetValue(value)!);
    type.GetProperty("BaseUri")!.SetValue(value, null);
    type.GetProperty("LocalAssembly")!.SetValue(value, null);
    var isolated = JsonSerializer.Serialize(copyState) == JsonSerializer.Serialize(State(copy));
    rows.Add(new { name = "base-copy", mask, uri = uri?.OriginalString, local = local == assembly ? "System.Xaml" : local?.FullName, equal, uriIdentity, assemblyIdentity, isolated });
}
// Define only a new observer subclass through the public constructor and public property calls.
var builder = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("SettingsObserver"), AssemblyBuilderAccess.Run).DefineDynamicModule("Observer").DefineType("DerivedSettings", TypeAttributes.Public, type);
builder.DefineDefaultConstructor(MethodAttributes.Public);
var derived = builder.CreateType()!;
var instance = Activator.CreateInstance(derived)!;
type.GetProperty("RequireExplicitContentVisibility")!.SetValue(instance, true);
baseType.GetProperty("ProvideLineInfo")!.SetValue(instance, true);
rows.Add(new { name = "derived-base-copy", state = State(Copy(instance)), source = State(instance) });
var independent = New();
rows.Add(new { name = "independent-default", state = State(independent) });
File.WriteAllText(args[1], JsonSerializer.Serialize(new { assembly = assembly.FullName, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), properties = properties.Select(p => p.Name), rows }, new JsonSerializerOptions { WriteIndented = true }));

using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var path = Path.GetFullPath(args[0]);
var pins = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(args[2]))!;
foreach (var pin in pins)
{
    if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(pin.Key))) != pin.Value)
        throw new InvalidOperationException("Prelaunch byte pin mismatch: " + pin.Key);
}
var directory = Path.GetDirectoryName(path)!;
var context = new ProbeContext(directory);
var assembly = context.LoadFromAssemblyPath(path);
var type = assembly.GetType("System.Windows.Controls.AlternationConverter", true)!;
var dependency = assembly.GetType("System.Windows.DependencyProperty") ?? context.LoadFromAssemblyPath(Path.Combine(directory, "WindowsBase.dll")).GetType("System.Windows.DependencyProperty");
var unset = dependency!.GetField("UnsetValue")!.GetValue(null);
var rows = new List<object>();
object converter = Activator.CreateInstance(type)!;
var values = (IList)type.GetProperty("Values")!.GetValue(converter)!;
rows.Add(new { operation = "collection", same = ReferenceEquals(values, type.GetProperty("Values")!.GetValue(converter)), otherInstanceDistinct = !ReferenceEquals(values, type.GetProperty("Values")!.GetValue(Activator.CreateInstance(type))), values.IsFixedSize, values.IsReadOnly, values.IsSynchronized, values.Count, type = values.GetType().FullName });
var convert = type.GetMethod("Convert")!;
var back = type.GetMethod("ConvertBack")!;
var marker = new object();
var input = new object?[] { null, 0, 1, -1, 2, -2, 3, -3, 4, -4, int.MinValue, int.MaxValue, 0L, 0U, (short)0, (byte)0, 0.0, "0", false, marker };
foreach (var count in new[] { 0, 1, 2, 3 })
{
    values.Clear();
    for (var i = 0; i < count; i++) values.Add("v" + i);
    foreach (var value in input) Call("convert", convert, value, null, null, null);
    foreach (var value in new object?[] { null, "v0", new string(['v', '0']), "v1", "absent", 0, marker }) Call("back", back, value, null, null, null);
}
values.Clear(); values.Add("first"); values.Add(null); values.Add("first"); values.Add(marker);
foreach (var value in new object?[] { null, "first", marker }) Call("back", back, value, typeof(int), "ignored", CultureInfo.GetCultureInfo("fr-FR"));
foreach (var target in new Type?[] { null, typeof(string), typeof(int), typeof(void) }) Call("convert", convert, -1, target, marker, CultureInfo.GetCultureInfo("tr-TR"));
values.RemoveAt(0); values.Insert(0, "inserted"); values[1] = "changed";
Call("convert", convert, 0, null, null, null);
Call("convert", convert, 1, null, null, null);
Call("convert-unset", convert, unset, null, null, null);
Call("back-unset", back, unset, null, null, null);
values.Clear(); values.Add(new MatchValue("equal")); values.Add(new MatchValue("equal"));
Call("back-equality", back, new MatchValue("equal"), null, null, null);
Call("back-equality-missing", back, new MatchValue("missing"), null, null, null);
values.Clear(); values.Add(new ThrowingValue());
Call("back-equality-throws", back, marker, null, null, null);
File.WriteAllText(args[1], JsonSerializer.Serialize(new { assembly = assembly.FullName, path, mvid = assembly.ManifestModule.ModuleVersionId, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), rows }, new JsonSerializerOptions { WriteIndented = true }));
void Call(string operation, MethodInfo method, object? value, Type? target, object? parameter, CultureInfo? culture)
{
    try
    {
        var result = method.Invoke(converter, [value, target, parameter, culture]);
        rows.Add(new { operation, count = values.Count, input = ReferenceEquals(value, unset) ? "<unset>" : value?.ToString(), inputType = ReferenceEquals(value, unset) ? "<unset>" : value?.GetType().FullName, target = target?.FullName, culture = culture?.Name, result = ReferenceEquals(result, unset) ? "<unset>" : ReferenceEquals(result, marker) ? "<marker>" : result?.ToString(), resultType = ReferenceEquals(result, unset) ? "<unset>" : result?.GetType().FullName, sameReference = ReferenceEquals(result, value) });
    }
    catch (TargetInvocationException e) { rows.Add(new { operation, count = values.Count, input = value?.ToString(), inputType = value?.GetType().FullName, error = e.InnerException!.GetType().FullName, parameter = (e.InnerException as ArgumentException)?.ParamName }); }
}
sealed class ProbeContext(string directory) : AssemblyLoadContext(isCollectible: true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
sealed class MatchValue(string value)
{
    public override bool Equals(object? other) => other is MatchValue match && match.ToString() == value;
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(value);
    public override string ToString() => value;
}
sealed class ThrowingValue
{
    public override bool Equals(object? other) => throw new InvalidOperationException("Equality failure.");
    public override int GetHashCode() => 0;
}

using System.Globalization;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args[0] is "compare" or "compare-success")
{
    using var expected = JsonDocument.Parse(File.ReadAllText(args[1]));
    using var actual = JsonDocument.Parse(File.ReadAllText(args[2]));
    string Key(JsonElement row) => row.GetProperty("method").GetString() + "/" + row.GetProperty("input").GetString() + "/" + row.GetProperty("context").GetString();
    var left = expected.RootElement.GetProperty("observations").EnumerateArray().ToArray();
    var selected = left.Where(row => args[0] != "compare-success" || row.GetProperty("error").ValueKind == JsonValueKind.Null).ToArray();
    var right = actual.RootElement.GetProperty("observations").EnumerateArray().ToDictionary(Key, row => row.GetRawText());
    var passed = selected.Length != 0 && selected.All(row => right.TryGetValue(Key(row), out var other) && row.GetRawText() == other);
    var receipt = JsonSerializer.Serialize(new { passed, selected = selected.Length, blocked = left.Length - selected.Length, expected = args[1], actual = args[2], scope = args[0] == "compare-success" ? "Only successful public observations from the fully matching official runtime; blocked native observations excluded explicitly" : "Unchanged independently authored public probe observations; dependency substitution retained in source records" }, new JsonSerializerOptions { WriteIndented = true });
    File.WriteAllText(args[3], receipt);
    Console.WriteLine(receipt);
    Environment.ExitCode = passed ? 0 : 1;
    return;
}

var path = Path.GetFullPath(args[1]);
if (args[0] == "metadata")
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var r = pe.GetMetadataReader();
    string TypeName(EntityHandle h) => h.Kind switch
    {
        HandleKind.TypeReference => r.GetString(r.GetTypeReference((TypeReferenceHandle)h).Namespace) + "." + r.GetString(r.GetTypeReference((TypeReferenceHandle)h).Name),
        HandleKind.TypeDefinition => r.GetString(r.GetTypeDefinition((TypeDefinitionHandle)h).Namespace) + "." + r.GetString(r.GetTypeDefinition((TypeDefinitionHandle)h).Name),
        _ => h.Kind.ToString(),
    };
    object[] Attributes(CustomAttributeHandleCollection attrs) => attrs.Select(h => r.GetCustomAttribute(h)).Select(a => new { type = a.Constructor.Kind == HandleKind.MemberReference ? TypeName(r.GetMemberReference((MemberReferenceHandle)a.Constructor).Parent) : TypeName(r.GetMethodDefinition((MethodDefinitionHandle)a.Constructor).GetDeclaringType()), blob = Convert.ToHexString(r.GetBlobBytes(a.Value)) }).Cast<object>().ToArray();
    var type = r.TypeDefinitions.Select(r.GetTypeDefinition).Single(t => r.GetString(t.Name) == "BooleanToVisibilityConverter");
    Console.WriteLine(JsonSerializer.Serialize(new { name = r.GetString(type.Namespace) + "." + r.GetString(type.Name), attributes = type.Attributes.ToString(), baseType = TypeName(type.BaseType), interfaces = type.GetInterfaceImplementations().Select(h => TypeName(r.GetInterfaceImplementation(h).Interface)), customAttributes = Attributes(type.GetCustomAttributes()), methods = type.GetMethods().Select(r.GetMethodDefinition).Select(m => new { name = r.GetString(m.Name), attributes = m.Attributes.ToString(), impl = m.ImplAttributes.ToString(), signature = Convert.ToHexString(r.GetBlobBytes(m.Signature)), customAttributes = Attributes(m.GetCustomAttributes()), parameters = m.GetParameters().Select(r.GetParameter).Select(p => new { sequence = p.SequenceNumber, name = r.GetString(p.Name), attributes = p.Attributes.ToString(), customAttributes = Attributes(p.GetCustomAttributes()) }) }) }, new JsonSerializerOptions { WriteIndented = true }));
    return;
}
var dependencyDirectory = args.Length > 2 ? Path.GetFullPath(args[2]) : Path.GetDirectoryName(path)!;
var alc = new AssemblyLoadContext("ManagedPublicOracle", true);
alc.Resolving += (_, n) => File.Exists(Path.Combine(dependencyDirectory, n.Name + ".dll")) ? alc.LoadFromAssemblyPath(Path.Combine(dependencyDirectory, n.Name + ".dll")) : null;
var asm = alc.LoadFromAssemblyPath(path);
var t = asm.GetType("System.Windows.Controls.BooleanToVisibilityConverter", true)!;
var converter = Activator.CreateInstance(t)!;
var visibility = alc.Assemblies.Select(a => a.GetType("System.Windows.Visibility")).FirstOrDefault(x => x != null) ?? alc.LoadFromAssemblyPath(Path.Combine(dependencyDirectory, "PresentationCore.dll")).GetType("System.Windows.Visibility", true)!;
var values = new List<(string name, object? value)> { ("true", true), ("false", false), ("nullable-true", (bool?)true), ("nullable-false", (bool?)false), ("nullable-null", (bool?)null), ("null", null), ("integer-zero", 0), ("integer-one", 1), ("string-true", "true"), ("string-empty", ""), ("object", new object()), ("convertible-bomb", new Bomb()), ("other-enum", DayOfWeek.Sunday) };
if (args[0] != "oracle-nonenum") values.AddRange([("visible", Enum.ToObject(visibility, 0)), ("hidden", Enum.ToObject(visibility, 1)), ("collapsed", Enum.ToObject(visibility, 2)), ("invalid-negative", Enum.ToObject(visibility, -1)), ("invalid-large", Enum.ToObject(visibility, int.MaxValue))]);
var contexts = new (string name, Type? target, object? parameter, CultureInfo? culture)[] { ("all-null", null, null, null), ("regular", visibility, "ignored", CultureInfo.InvariantCulture), ("incompatible-target", typeof(int), new Bomb(), CultureInfo.GetCultureInfo("tr-TR")), ("open-generic-target", typeof(List<>), false, CultureInfo.GetCultureInfo("ar-SA")) };
var observations = new List<object>();
foreach (var method in new[] { "Convert", "ConvertBack" })
foreach (var input in values)
foreach (var context in contexts)
{
    try
    {
        var result = t.GetMethod(method)!.Invoke(converter, [input.value, context.target, context.parameter, context.culture]);
        observations.Add(new { method, input = input.name, context = context.name, resultType = result?.GetType().FullName, result = result is Enum e ? System.Convert.ToInt64(e).ToString(CultureInfo.InvariantCulture) : result?.ToString(), error = (string?)null });
    }
    catch (Exception e)
    {
        while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
        observations.Add(new { method, input = input.name, context = context.name, resultType = (string?)null, result = (string?)null, error = e.GetType().FullName, e.Message });
    }
}
Console.WriteLine(JsonSerializer.Serialize(new { implementation = path, dependencies = dependencyDirectory, substitution = args.Length > 2, loadedAssemblies = alc.Assemblies.OrderBy(a => a.GetName().Name, StringComparer.Ordinal).Select(a => new { identity = a.FullName, path = a.Location, mvid = a.ManifestModule.ModuleVersionId, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(a.Location))) }), observations }, new JsonSerializerOptions { WriteIndented = true }));

sealed class Bomb : IConvertible
{
    public TypeCode GetTypeCode() => throw new InvalidOperationException("must not convert");
    public bool ToBoolean(IFormatProvider? provider) => throw new InvalidOperationException("must not convert");
    public byte ToByte(IFormatProvider? provider) => throw new InvalidOperationException();
    public char ToChar(IFormatProvider? provider) => throw new InvalidOperationException();
    public DateTime ToDateTime(IFormatProvider? provider) => throw new InvalidOperationException();
    public decimal ToDecimal(IFormatProvider? provider) => throw new InvalidOperationException();
    public double ToDouble(IFormatProvider? provider) => throw new InvalidOperationException();
    public short ToInt16(IFormatProvider? provider) => throw new InvalidOperationException();
    public int ToInt32(IFormatProvider? provider) => throw new InvalidOperationException();
    public long ToInt64(IFormatProvider? provider) => throw new InvalidOperationException();
    public sbyte ToSByte(IFormatProvider? provider) => throw new InvalidOperationException();
    public float ToSingle(IFormatProvider? provider) => throw new InvalidOperationException();
    public string ToString(IFormatProvider? provider) => throw new InvalidOperationException();
    public object ToType(Type conversionType, IFormatProvider? provider) => throw new InvalidOperationException();
    public ushort ToUInt16(IFormatProvider? provider) => throw new InvalidOperationException();
    public uint ToUInt32(IFormatProvider? provider) => throw new InvalidOperationException();
    public ulong ToUInt64(IFormatProvider? provider) => throw new InvalidOperationException();
}

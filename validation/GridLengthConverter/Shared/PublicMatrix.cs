using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

public static class GridLengthPublicMatrix
{
public static string Run(string actorPath)
{
var actor = Path.GetFullPath(actorPath);
var context = new ActorContext(Path.GetDirectoryName(actor)!);
var assembly = context.LoadFromAssemblyPath(actor);
var expectedPath = Environment.GetEnvironmentVariable("GRID_LENGTH_EXPECTED_ACTOR_PATH");
if (expectedPath is not null)
{
    var expectedMvid = Guid.Parse(Environment.GetEnvironmentVariable("GRID_LENGTH_EXPECTED_MVID")!);
    var originalHash = Environment.GetEnvironmentVariable("GRID_LENGTH_ORIGINAL_SHA256");
    var runtimeHash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor)));
    using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("GRID_LENGTH_EXECUTION_RECEIPT")!));
    var coverage = Environment.GetEnvironmentVariable("GRID_LENGTH_COVERAGE") == "1";
    if (assembly.Location != expectedPath || assembly.ManifestModule.ModuleVersionId != expectedMvid || receipt.RootElement.GetProperty("files").GetProperty(actor).GetString() != originalHash || receipt.RootElement.GetProperty("coverage").GetBoolean() != coverage || (!coverage && runtimeHash != originalHash)) throw new InvalidOperationException("Loaded actor differs from independent prelaunch receipt.");
}
var converter = (TypeConverter)Activator.CreateInstance(assembly.GetType("System.Windows.GridLengthConverter", true)!)!;
var gridType = assembly.GetType("System.Windows.GridLength", true)!;
var unitType = assembly.GetType("System.Windows.GridUnitType", true)!;
var rows = new List<object>();
using var reflectionScope = context.EnterContextualReflection();
void Add(string id, Func<object?> action)
{
    try { rows.Add(new { id, result = Normalize(action()), error = (object?)null }); }
    catch (Exception e) { while (e is TargetInvocationException && e.InnerException is not null) e = e.InnerException; rows.Add(new { id, result = (object?)null, error = (object)new { type = e.GetType().FullName, parameter = (e as ArgumentException)?.ParamName, message = e.Message } }); }
}
object? Normalize(object? value)
{
    if (value is null || value is bool || value is string) return value;
    if (value.GetType() == gridType) return new { type = "GridLength", value = ((double)gridType.GetProperty("Value")!.GetValue(value)!).ToString("R", CultureInfo.InvariantCulture), unit = gridType.GetProperty("GridUnitType")!.GetValue(value)!.ToString() };
    if (value is InstanceDescriptor d) return new { type = "InstanceDescriptor", member = d.MemberInfo!.ToString(), declaringType = d.MemberInfo.DeclaringType!.FullName, complete = d.IsComplete, arguments = d.Arguments.Cast<object?>().Select(x => new { type = x?.GetType().FullName, value = Convert.ToString(x, CultureInfo.InvariantCulture) }).ToArray(), invoked = Normalize(d.Invoke()) };
    return new { type = value.GetType().FullName, value = Convert.ToString(value, CultureInfo.InvariantCulture) };
}
var types = new Type?[] { null, typeof(string), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(bool), typeof(char), typeof(object), typeof(DateTime), typeof(DBNull), typeof(InstanceDescriptor), gridType, unitType };
foreach (var type in types) { Add("can-from/" + type?.FullName, () => converter.CanConvertFrom(null, type!)); Add("can-to/" + type?.FullName, () => converter.CanConvertTo(null, type)); }
 Add("type-descriptor", () => TypeDescriptor.GetConverter(gridType).GetType().FullName);
Add("from-custom-provider", () => converter.ConvertFrom(new UnusedContext(), CultureInfo.GetCultureInfo("fr-FR"), new ConvertibleNumber()));
Add("from-custom-null-provider", () => converter.ConvertFrom(new UnusedContext(), null, new ConvertibleNumber()));
Add("context-can-from", () => converter.CanConvertFrom(new UnusedContext(), typeof(double)));
Add("context-can-to", () => converter.CanConvertTo(new UnusedContext(), typeof(string)));
Add("context-to-default", () => converter.ConvertTo(new UnusedContext(), CultureInfo.InvariantCulture, Activator.CreateInstance(gridType), typeof(string)));
var values = new (string, object?)[] { ("null",null), ("object",new object()), ("bool",true), ("char",'3'), ("datetime",new DateTime(2000,1,1)), ("dbnull",DBNull.Value), ("byte",(byte)3), ("sbyte",(sbyte)3), ("short",(short)3), ("ushort",(ushort)3), ("int",3), ("uint",3u), ("long",3L), ("ulong",3UL), ("float",3.5f), ("double",3.5d), ("decimal",3.5m), ("negative",-1d), ("negative-zero",-0d), ("nan",double.NaN), ("posinf",double.PositiveInfinity), ("neginf",double.NegativeInfinity), ("floatnan",float.NaN), ("floatinf",float.PositiveInfinity), ("max",double.MaxValue), ("decmax",decimal.MaxValue), ("ulongmax",ulong.MaxValue), ("enum",DayOfWeek.Wednesday) };
foreach (var (name,value) in values) Add("from/"+name, () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, value!));
string[] strings = ["", " ", "Auto", "auto", "AUTO", " Auto ", "Auto*", "*", " * ", "1*", "0*", "1.0*", "2.5*", "2 *", "*2", "**", "1**", "1", "+1", "-1", "-0", "-0*", "NaN", "NaN*", "Infinity", "Infinity*", "-Infinity", "∞", "1e309", "1e309*", "1e2", "1e2*", "0x10", "1px", "1PX", "1 px", "px", "1in", "1IN", "1 in", "1cm", "1mm", "1pt", "1pc", "1em", "1dip", "1.5in", "1e308in", "0in", "-1in", "Auto px", "2,5", "1,234.5", "1.234,5", "2\u00a0*", "2\t*", "\tAuto\r\n", "1\u00a0in", "1e-400", "1e-400*", "1e-400in", "1pX", "1cM", "1iN", "1pT"];
foreach (var culture in new CultureInfo?[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("de-DE"), null })
{
    foreach (var s in strings) Add("string/"+(culture?.Name ?? "null")+"/"+s, () => converter.ConvertFrom(null, culture, s));
    foreach (var unit in new[] { 0, 1, 2 }) foreach (var number in new[] { 0d, -0d, 1d, 1.5d, double.MaxValue, 1D - (9D * 2.2204460492503131e-16D), 1D + (9D * 2.2204460492503131e-16D), 1D - (10D * 2.2204460492503131e-16D), 1D + (10D * 2.2204460492503131e-16D) })
    {
        var grid = Activator.CreateInstance(gridType, number, Enum.ToObject(unitType,unit));
        foreach (var destination in new Type?[] { typeof(string), typeof(InstanceDescriptor), typeof(double), null }) Add("to/"+(culture?.Name ?? "null")+"/"+unit+"/"+number.ToString("R",CultureInfo.InvariantCulture)+"/"+destination?.Name, () => converter.ConvertTo(null, culture, grid, destination!));
    }
}
foreach (var (name,value) in values.Take(7)) foreach (var type in new Type?[] { null, typeof(string), typeof(InstanceDescriptor), typeof(int) }) Add("invalid-to/"+name+"/"+type?.Name, () => converter.ConvertTo(null, CultureInfo.InvariantCulture, value, type!));
var previousCulture = CultureInfo.CurrentCulture;
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
Add("current-culture-from", () => converter.ConvertFrom(null,null,"1,5*"));
var example = Activator.CreateInstance(gridType, 1.5d, Enum.ToObject(unitType,2));
Add("current-culture-to", () => converter.ConvertTo(null,null,example,typeof(string)));
CultureInfo.CurrentCulture = previousCulture;
return JsonSerializer.Serialize(new { actor = new { path = actor, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor))), mvid = assembly.ManifestModule.ModuleVersionId }, rows }, new JsonSerializerOptions { WriteIndented = true });
}
sealed class ActorContext(string directory) : AssemblyLoadContext("GridLengthPublicProbe", true)
{
    protected override Assembly? Load(AssemblyName name) { var candidate = Path.Combine(directory,name.Name+".dll"); return File.Exists(candidate) && name.Name is not ("System.ComponentModel.TypeConverter" or "System.Runtime") ? LoadFromAssemblyPath(candidate) : null; }
}
}
sealed class UnusedContext : ITypeDescriptorContext
{
    public IContainer? Container => throw new InvalidOperationException("Unexpected context access");
    public object? Instance => throw new InvalidOperationException("Unexpected context access");
    public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("Unexpected context access");
    public object? GetService(Type serviceType) => throw new InvalidOperationException("Unexpected context access");
    public bool OnComponentChanging() => throw new InvalidOperationException("Unexpected context access");
    public void OnComponentChanged() => throw new InvalidOperationException("Unexpected context access");
}
sealed class ConvertibleNumber : IConvertible
{
    public TypeCode GetTypeCode() => TypeCode.Object;
    public double ToDouble(IFormatProvider? provider) => provider is null ? 7.25 : ReferenceEquals(provider, CultureInfo.GetCultureInfo("fr-FR")) ? 8.25 : throw new InvalidOperationException("Unexpected provider");
    public bool ToBoolean(IFormatProvider? provider) => throw new NotSupportedException();
    public byte ToByte(IFormatProvider? provider) => throw new NotSupportedException();
    public char ToChar(IFormatProvider? provider) => throw new NotSupportedException();
    public DateTime ToDateTime(IFormatProvider? provider) => throw new NotSupportedException();
    public decimal ToDecimal(IFormatProvider? provider) => throw new NotSupportedException();
    public short ToInt16(IFormatProvider? provider) => throw new NotSupportedException();
    public int ToInt32(IFormatProvider? provider) => throw new NotSupportedException();
    public long ToInt64(IFormatProvider? provider) => throw new NotSupportedException();
    public sbyte ToSByte(IFormatProvider? provider) => throw new NotSupportedException();
    public float ToSingle(IFormatProvider? provider) => throw new NotSupportedException();
    public string ToString(IFormatProvider? provider) => throw new NotSupportedException();
    public object ToType(Type conversionType, IFormatProvider? provider) => throw new NotSupportedException();
    public ushort ToUInt16(IFormatProvider? provider) => throw new NotSupportedException();
    public uint ToUInt32(IFormatProvider? provider) => throw new NotSupportedException();
    public ulong ToUInt64(IFormatProvider? provider) => throw new NotSupportedException();
}

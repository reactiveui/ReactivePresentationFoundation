using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

public static class LengthPublicMatrix
{
    public static string Run(string actorPath)
    {
        var actor = Path.GetFullPath(actorPath);
        var context = new ActorContext(Path.GetDirectoryName(actor)!);
        var assembly = context.LoadFromAssemblyPath(actor);
        using var reflectionScope = context.EnterContextualReflection();
        var converter = (TypeConverter)Activator.CreateInstance(assembly.GetType("System.Windows.LengthConverter", true)!)!;
        var rows = new List<object>();
        void Add(string id, Func<object?> action)
        {
            try { rows.Add(new { id, result = Normalize(action()), error = (object?)null }); }
            catch (Exception e) { while (e is TargetInvocationException && e.InnerException is not null) e = e.InnerException; rows.Add(new { id, result = (object?)null, error = (object)new { type = e.GetType().FullName, parameter = (e as ArgumentException)?.ParamName, message = e.Message } }); }
        }
        object? Normalize(object? value)
        {
            if (value is null || value is bool || value is string) return value;
            if (value is InstanceDescriptor d) return new { type = "InstanceDescriptor", member = d.MemberInfo?.ToString(), declaringType = d.MemberInfo?.DeclaringType?.FullName, complete = d.IsComplete, arguments = d.Arguments.Cast<object?>().Select(Normalize).ToArray(), invoked = Normalize(d.Invoke()) };
            return new { type = value.GetType().FullName, value = value is double number ? number.ToString("R", CultureInfo.InvariantCulture) : Convert.ToString(value, CultureInfo.InvariantCulture) };
        }
        Type?[] types = [null, typeof(string), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(bool), typeof(char), typeof(object), typeof(DateTime), typeof(DBNull), typeof(InstanceDescriptor), typeof(DayOfWeek), typeof(ByteEnum), typeof(ShortEnum), typeof(DecimalEnum), typeof(Guid), typeof(int?), typeof(IntPtr)];
        foreach (var type in types) { Add("can-from/" + type?.FullName, () => converter.CanConvertFrom(null, type!)); Add("can-to/" + type?.FullName, () => converter.CanConvertTo(null, type)); }
        var values = new (string, object?)[] { ("null", null), ("string", "12.5"), ("byteenum", ByteEnum.Three), ("shortenum", ShortEnum.Three), ("object", new object()), ("bool", true), ("char", '3'), ("datetime", new DateTime(2000,1,1)), ("dbnull", DBNull.Value), ("byte", (byte)3), ("sbyte", (sbyte)3), ("short", (short)3), ("ushort", (ushort)3), ("int", 3), ("uint", 3u), ("long", 3L), ("ulong", 3UL), ("float", 3.5f), ("double", 3.5d), ("decimal", 3.5m), ("negative", -1d), ("negative-zero", -0d), ("nan", double.NaN), ("posinf", double.PositiveInfinity), ("neginf", double.NegativeInfinity), ("floatnan", float.NaN), ("floatinf", float.PositiveInfinity), ("max", double.MaxValue), ("decmax", decimal.MaxValue), ("ulongmax", ulong.MaxValue), ("enum", DayOfWeek.Wednesday), ("convertible", new ConvertibleNumber()), ("descriptor", new InstanceDescriptor(typeof(double).GetConstructor([typeof(int)]), new object[] { 3 })) };
        foreach (var (name, value) in values) Add("from/" + name, () => converter.ConvertFrom(new UnusedContext(), CultureInfo.InvariantCulture, value!));
        string[] strings = ["", " ", "Auto", "auto", "AUTO", " Auto ", "*", "1*", "1", "+1", "-1", "-0", "NaN", "Infinity", "-Infinity", "∞", "1e309", "1e2", "0x10", "1px", "1PX", "1 px", "px", "1in", "1IN", "1 in", "1cm", "1mm", "1pt", "in", "cm", "pt", " in ", " cm", "pt ", " px", " px ", "1pc", "1em", "1dip", "1.5in", "1e308in", "0in", "-1in", "Auto px", "2,5", "1,234.5", "1.234,5", "2\u00a0in", "2\tin", "\t3\r\n", "1e-400", "1pX", "1cM", "1iN", "1pT", "NaNpx", "Infinityin", "-Infinitypt", "12pt ", "12 pt", "12PX", "12.5 px", "1.2.3", "1,2,3", "1,", ",1"];
        foreach (var culture in new CultureInfo?[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("de-DE"), CultureInfo.GetCultureInfo("tr-TR"), CultureInfo.GetCultureInfo("ar-SA"), null })
        {
            foreach (var text in strings) Add("string/" + (culture?.Name ?? "null") + "/" + text, () => converter.ConvertFrom(new UnusedContext(), culture, text));
            foreach (var (name, value) in values) foreach (var destination in types) Add("to/" + (culture?.Name ?? "null") + "/" + name + "/" + destination?.Name, () => converter.ConvertTo(new UnusedContext(), culture, value, destination!));
            Add("convertible/" + (culture?.Name ?? "null"), () => converter.ConvertFrom(null, culture, new ConvertibleNumber()));
        }
        Add("context-can-from", () => converter.CanConvertFrom(new UnusedContext(), typeof(double)));
        Add("context-can-to", () => converter.CanConvertTo(new UnusedContext(), typeof(string)));
        var previous = CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR"); Add("current-culture-from", () => converter.ConvertFrom(null, null, "1,5pt")); Add("current-culture-to", () => converter.ConvertTo(null,null,1.5d,typeof(string))); }
        finally { CultureInfo.CurrentCulture = previous; }
        return JsonSerializer.Serialize(new { actor = new { path = actor, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor))), mvid = assembly.ManifestModule.ModuleVersionId }, rows }, new JsonSerializerOptions { WriteIndented = true });
    }
    sealed class ActorContext(string directory) : AssemblyLoadContext("LengthPublicProbe", true)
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
    public double ToDouble(IFormatProvider? provider) => provider is null ? 7.25 : ReferenceEquals(provider, CultureInfo.GetCultureInfo("fr-FR")) ? 8.25 : 9.25;
    public bool ToBoolean(IFormatProvider? provider) => throw new NotSupportedException(); public byte ToByte(IFormatProvider? provider) => throw new NotSupportedException(); public char ToChar(IFormatProvider? provider) => throw new NotSupportedException(); public DateTime ToDateTime(IFormatProvider? provider) => throw new NotSupportedException(); public decimal ToDecimal(IFormatProvider? provider) => throw new NotSupportedException(); public short ToInt16(IFormatProvider? provider) => throw new NotSupportedException(); public int ToInt32(IFormatProvider? provider) => throw new NotSupportedException(); public long ToInt64(IFormatProvider? provider) => throw new NotSupportedException(); public sbyte ToSByte(IFormatProvider? provider) => throw new NotSupportedException(); public float ToSingle(IFormatProvider? provider) => throw new NotSupportedException(); public string ToString(IFormatProvider? provider) => throw new NotSupportedException(); public object ToType(Type type, IFormatProvider? provider) => throw new NotSupportedException(); public ushort ToUInt16(IFormatProvider? provider) => throw new NotSupportedException(); public uint ToUInt32(IFormatProvider? provider) => throw new NotSupportedException(); public ulong ToUInt64(IFormatProvider? provider) => throw new NotSupportedException();
}
enum ByteEnum : byte { Three = 3 }
enum ShortEnum : short { Three = 3 }
enum DecimalEnum : long { Three = 3 }

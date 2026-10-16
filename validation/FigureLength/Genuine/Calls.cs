using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;

public static class FigureLengthCalls
{
    public static string Run()
    {
        var rows = new List<object>();
        TypeConverter converter = new DerivedConverter();
        object? Normalize(object? value) => value switch
        {
            FigureLength f => new { value = f.Value.ToString("R", CultureInfo.InvariantCulture), unit = f.FigureUnitType.ToString(), f.IsAbsolute, f.IsAuto, f.IsColumn, f.IsContent, f.IsPage },
            InstanceDescriptor d => new { member = d.MemberInfo!.ToString(), complete = d.IsComplete, args = d.Arguments.Cast<object>().Select(x => Convert.ToString(x, CultureInfo.InvariantCulture)).ToArray(), invoked = Normalize(d.Invoke()) },
            double d => d.ToString("R", CultureInfo.InvariantCulture),
            _ => value,
        };
        void Add(string id, Func<object?> call)
        {
            try { rows.Add(new { id, result = Normalize(call()), error = (object?)null }); }
            catch (Exception e) { rows.Add(new { id, result = (object?)null, error = (object)new { type = e.GetType().FullName, parameter = (e as ArgumentException)?.ParamName, e.Message } }); }
        }
        Add("default", () => default(FigureLength));
        Add("size", () => Marshal.SizeOf<FigureLength>());
        Add("type-descriptor", () => TypeDescriptor.GetConverter(typeof(FigureLength)).GetType().FullName);
        var numbers = new[] { double.NaN, double.NegativeInfinity, double.PositiveInfinity, -double.Epsilon, -1d, -0d, 0d, double.Epsilon, 0.25, 0.5, 1d, Math.BitIncrement(1d), 1.5, 2d, 1000d, Math.BitIncrement(1000d), 1000000d, Math.BitIncrement(1000000d), double.MaxValue };
        foreach (var n in numbers)
        {
            Add("pixels/" + n.ToString("R", CultureInfo.InvariantCulture), () => new FigureLength(n));
            foreach (var u in new[] { -1, 0, 1, 2, 3, 4, 5 })
                Add("ctor/" + u + "/" + n.ToString("R", CultureInfo.InvariantCulture), () => new FigureLength(n, (FigureUnitType)u));
        }
        var figures = new[] { default, new FigureLength(1, FigureUnitType.Auto), new FigureLength(0), new FigureLength(-0d), new FigureLength(1), new FigureLength(1.5), new FigureLength(2, FigureUnitType.Column), new FigureLength(1, FigureUnitType.Column), new FigureLength(.5, FigureUnitType.Content), new FigureLength(1, FigureUnitType.Page), new FigureLength(1, FigureUnitType.Content), new FigureLength(1000000) };
        for (var a = 0; a < figures.Length; a++)
        {
            var f = figures[a];
            Add("hash/" + a, () => f.GetHashCode());
            Add("text/" + a, () => f.ToString());
            Add("equals-null/" + a, () => f.Equals(null));
            Add("equals-object/" + a, () => f.Equals("x"));
            for (var b = 0; b < figures.Length; b++)
            {
                var other = figures[b];
                Add("equals/" + a + "/" + b, () => new[] { f.Equals(other), f.Equals((object)other), f == other, f != other, ((IEquatable<FigureLength>)f).Equals(other) });
            }
        }
        var types = new Type?[] { null, typeof(string), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(bool), typeof(char), typeof(object), typeof(DateTime), typeof(DBNull), typeof(InstanceDescriptor), typeof(FigureLength), typeof(FigureUnitType) };
        foreach (var t in types)
        {
            Add("can-from/" + t?.FullName, () => converter.CanConvertFrom(null, t!));
            Add("can-to/" + t?.FullName, () => converter.CanConvertTo(null, t));
        }
        object?[] values = [null, new object(), true, '3', new DateTime(2000,1,1), DBNull.Value, (byte)3, (sbyte)3, (short)3, (ushort)3, 3, 3u, 3L, 3UL, 3.5f, 3.5d, 3.5m, -1d, -0d, double.NaN, double.PositiveInfinity, double.NegativeInfinity, float.NaN, float.PositiveInfinity, double.MaxValue, decimal.MaxValue, ulong.MaxValue, DayOfWeek.Wednesday, new ConvertibleNumber()];
        for (var i = 0; i < values.Length; i++) { var v = values[i]; Add("from/" + i, () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, v!)); }
        string[] strings = ["", " ", "Auto", "auto", "AUTO", " Auto ", "Auto*", "*", "1", "+1", "-1", "-0", "NaN", "Infinity", "-Infinity", "∞", "1e309", "1e2", "0x10", "1px", "1PX", "1 px", "px", "1in", "1IN", "1 in", "1cm", "1mm", "1pt", "1pc", "1em", "1dip", "1.5in", "1e308in", "0in", "-1in", "Auto px", "2,5", "1,234.5", "1.234,5", "\tAuto\r\n", "1e-400", "1pX", "1cM", "1iN", "1pT", "Column", "column", "Columns", "1Column", "1 Column", "1 columns", "2 Columns", "1.5 Column", "1000 Column", "1000.1 Columns", "Content", "1Content", "0.5 Content", "1.01 Content", "Page", "1Page", "0.5 Page", "1.01 Page", "Auto Column", "NaN Column", "Infinity Page", "1column ", "1 COLUMN", "1 pages", "1 contents"];
        foreach (var culture in new CultureInfo?[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("de-DE"), null })
        {
            foreach (var s in strings) Add("string/" + (culture?.Name ?? "null") + "/" + s, () => converter.ConvertFrom(null,culture,s));
            for (var i = 0; i < figures.Length; i++) foreach (var t in new Type?[] { null, typeof(string), typeof(InstanceDescriptor), typeof(int) })
            {
                var f = figures[i]; Add("to/" + (culture?.Name ?? "null") + "/" + i + "/" + t?.Name, () => converter.ConvertTo(null,culture,f,t!));
            }
        }
        for (var i = 0; i < 7; i++) foreach (var t in new Type?[] { null, typeof(string), typeof(InstanceDescriptor), typeof(int) }) { var v = values[i]; Add("invalid-to/" + i + "/" + t?.Name, () => converter.ConvertTo(null,CultureInfo.InvariantCulture,v,t!)); }
        Add("context-from", () => converter.ConvertFrom(new UnusedContext(), CultureInfo.GetCultureInfo("fr-FR"), new ConvertibleNumber()));
        Add("context-null-culture", () => converter.ConvertFrom(new UnusedContext(),null,new ConvertibleNumber()));
        Add("context-can-from", () => converter.CanConvertFrom(new UnusedContext(),typeof(double)));
        Add("context-can-to", () => converter.CanConvertTo(new UnusedContext(),typeof(string)));
        Add("context-to", () => converter.ConvertTo(new UnusedContext(),null,default(FigureLength),typeof(string)));
        var prior = CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR"); Add("current-from", () => converter.ConvertFrom(null,null,"0,5 Content")); Add("current-to", () => converter.ConvertTo(null,null,new FigureLength(1.5),typeof(string))); Add("current-tostring", () => new FigureLength(1.5).ToString()); }
        finally { CultureInfo.CurrentCulture = prior; }
        return JsonSerializer.Serialize(rows,new JsonSerializerOptions { WriteIndented = true });
    }
    private sealed class DerivedConverter : FigureLengthConverter { }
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
    public double ToDouble(IFormatProvider? provider) => provider is null ? 7.25 : ReferenceEquals(provider,CultureInfo.GetCultureInfo("fr-FR")) ? 8.25 : 9.25;
    public bool ToBoolean(IFormatProvider? p) => throw new NotSupportedException();
    public byte ToByte(IFormatProvider? p) => throw new NotSupportedException();
    public char ToChar(IFormatProvider? p) => throw new NotSupportedException();
    public DateTime ToDateTime(IFormatProvider? p) => throw new NotSupportedException();
    public decimal ToDecimal(IFormatProvider? p) => throw new NotSupportedException();
    public short ToInt16(IFormatProvider? p) => throw new NotSupportedException();
    public int ToInt32(IFormatProvider? p) => throw new NotSupportedException();
    public long ToInt64(IFormatProvider? p) => throw new NotSupportedException();
    public sbyte ToSByte(IFormatProvider? p) => throw new NotSupportedException();
    public float ToSingle(IFormatProvider? p) => throw new NotSupportedException();
    public string ToString(IFormatProvider? p) => throw new NotSupportedException();
    public object ToType(Type t,IFormatProvider? p) => throw new NotSupportedException();
    public ushort ToUInt16(IFormatProvider? p) => throw new NotSupportedException();
    public uint ToUInt32(IFormatProvider? p) => throw new NotSupportedException();
    public ulong ToUInt64(IFormatProvider? p) => throw new NotSupportedException();
}

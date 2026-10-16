using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Markup;
using System.Xml;

namespace DateTimePolicy;

public static class Caller
{
    public static int Control()
    {
        var owner = new FrameworkElement();
        owner.SetValue(dp: FrameworkElement.DataContextProperty, value: "date-policy");
        return owner.CheckAccess() && Equals(owner.GetValue(dp: FrameworkElement.DataContextProperty), "date-policy") ? 31 : 0;
    }
    public static int Capabilities() => Run(CapabilitiesCore);
    public static int Errors() => Run(ErrorsCore);
    public static int RoundTrips() => Run(RoundTripsCore);
    public static int Lexicals() => Run(LexicalsCore);
    public static int CultureAndContext() => Run(CultureAndContextCore);
    public static int Overrides() => Run(OverridesCore);
    public static int Factory() => Run(FactoryCore);
    public static int FactoryPrecedence() => Run(FactoryPrecedenceCore);
    private static int Run(Func<bool> action) => Control() == 31 && action() ? 31 : 0;
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool CapabilitiesCore()
    {
        var serializer = new DateTimeValueSerializer();
        return !serializer.CanConvertFromString(value: null, context: null) &&
            new[] { "", " ", "not-a-date", "2026-02-30", "2026-10-16T12:34:56Z" }.All(text => serializer.CanConvertFromString(value: text, context: null)) &&
            serializer.CanConvertToString(value: DateTime.MinValue, context: null) && !serializer.CanConvertToString(value: null, context: null) &&
            !serializer.CanConvertToString(value: "date", context: null) && !serializer.CanConvertToString(value: DateTimeOffset.MinValue, context: null);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ErrorsCore()
    {
        var serializer = new DateTimeValueSerializer();
        var hostile = new Hostile();
        return Failure(() => serializer.ConvertFromString(value: null, context: null)) is NotSupportedException &&
            Failure(() => serializer.ConvertToString(value: null, context: null)) is NotSupportedException &&
            Failure(() => serializer.ConvertToString(value: hostile, context: null)) is NotSupportedException && hostile.Calls == 0 &&
            new[] { "", " ", "bad", "2026-02-30T00:00:00Z", "2026-10-16T24:00:00Z", "2026-10-16T12:34:60Z", "16/10/2026", "2026-10-16t12:34:56z" }
                .All(text => Failure(() => serializer.ConvertFromString(value: text, context: null)) is FormatException);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool RoundTripsCore()
    {
        var serializer = new DateTimeValueSerializer();
        var values = new[] { DateTime.MinValue, DateTime.MaxValue, new DateTime(2024, 2, 29, 0, 0, 0).AddTicks(1),
            new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Unspecified).AddTicks(1234567), new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Utc).AddTicks(1234567),
            new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Local).AddTicks(1234567) };
        return values.All(value =>
        {
            var text = serializer.ConvertToString(value: value, context: null);
            var parsed = (DateTime)serializer.ConvertFromString(value: text, context: null);
            return text == XmlConvert.ToString(value, XmlDateTimeSerializationMode.RoundtripKind) && parsed.Ticks == value.Ticks && parsed.Kind == value.Kind &&
                !serializer.TypeReferences(value: value, context: null).Any();
        });
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool LexicalsCore()
    {
        var serializer = new DateTimeValueSerializer();
        var texts = new[] { "2026-10-16T12:34:56Z", "2026-10-16T12:34:56.1234567Z", "2026-10-16T12:34:56", "2026-10-16", "2026", "2026-10",
            " 2026-10-16T12:34:56Z ", "2026-10-16T12:34:56.12345678Z", "2026-10-16T12:34:56.1234567+02:30", "2026-10-16T12:34:56+14:01" };
        if (!texts.All(text => Same((DateTime)serializer.ConvertFromString(value: text, context: null), XmlConvert.ToDateTime(text, XmlDateTimeSerializationMode.RoundtripKind)))) return false;
        // A time-only parse uses today's date. Bound its expectation across a possible midnight boundary.
        var before = (DateTime)serializer.ConvertFromString(value: "12:34:56Z", context: null);
        var bcl = XmlConvert.ToDateTime("12:34:56Z", XmlDateTimeSerializationMode.RoundtripKind);
        var after = (DateTime)serializer.ConvertFromString(value: "12:34:56Z", context: null);
        return Same(before, bcl) || Same(after, bcl);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool CultureAndContextCore()
    {
        var original = CultureInfo.CurrentCulture;
        var context = new PoisonContext();
        var serializer = new DateTimeValueSerializer();
        try
        {
            foreach (var culture in new[] { "en-US", "fr-FR", "ar-SA" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                var value = new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Utc).AddTicks(1234567);
                if (!serializer.CanConvertFromString(value: "bad", context: context) || !serializer.CanConvertToString(value: value, context: context) ||
                    serializer.ConvertToString(value: value, context: context) != "2026-10-16T12:34:56.1234567Z" ||
                    !Same((DateTime)serializer.ConvertFromString(value: "2026-10-16T12:34:56.1234567Z", context: context), value)) return false;
            }
            return context.Calls == 0;
        }
        finally { CultureInfo.CurrentCulture = original; }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool OverridesCore()
    {
        DateTimeValueSerializer serializer = new Extended();
        string? text = null; object? value = null; IValueSerializerContext? context = null;
        var extended = (Extended)serializer;
        return serializer.CanConvertFromString(value: text, context: context) && serializer.CanConvertToString(value: value, context: context) &&
            ReferenceEquals(serializer.ConvertFromString(value: text, context: context), serializer) && serializer.ConvertToString(value: value, context: context) == "custom" &&
            extended.Calls == 4 && extended.FromError(null) is InvalidOperationException && extended.ToError(null, null) is InvalidOperationException;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool FactoryCore()
    {
        var type = ValueSerializer.GetSerializerFor(type: typeof(DateTime));
        var property = TypeDescriptor.GetProperties(typeof(Host))[nameof(Host.Plain)] ?? throw new InvalidOperationException();
        var discovered = ValueSerializer.GetSerializerFor(descriptor: property);
        return type?.GetType() == typeof(DateTimeValueSerializer) && ReferenceEquals(type, discovered) &&
            ReferenceEquals(type, ValueSerializer.GetSerializerFor(type: typeof(DateTime), context: null));
    }
    private static bool FactoryPrecedenceCore()
    {
        var properties = TypeDescriptor.GetProperties(typeof(Host));
        var attributed = properties[nameof(Host.Attributed)] ?? throw new InvalidOperationException();
        var converted = properties[nameof(Host.Converted)] ?? throw new InvalidOperationException();
        var selected = new Replacement();
        var context = new SelectingContext(selected);
        if (!ReferenceEquals(ValueSerializer.GetSerializerFor(type: typeof(DateTime), context: context), selected) ||
            !ReferenceEquals(ValueSerializer.GetSerializerFor(descriptor: converted, context: context), selected) || context.Calls != 2 ||
            ValueSerializer.GetSerializerFor(descriptor: attributed) is not Replacement || ValueSerializer.GetSerializerFor(descriptor: converted)?.ConvertToString(value: DateTime.MinValue, context: null) != "property-converter") return false;
        var constructor = typeof(ValueSerializerAttribute).GetConstructor([typeof(Type)]) ?? throw new InvalidOperationException();
        var none = (ValueSerializerAttribute)constructor.Invoke([null]);
        var suppressed = TypeDescriptor.CreateProperty(typeof(Host), nameof(Host.Plain), typeof(DateTime), none);
        if (ValueSerializer.GetSerializerFor(descriptor: suppressed) is not null) return false;
        var provider = TypeDescriptor.AddAttributes(typeof(DateTime), new ValueSerializerAttribute(typeof(Replacement)));
        try { if (ValueSerializer.GetSerializerFor(type: typeof(DateTime)) is not Replacement) return false; }
        finally { TypeDescriptor.RemoveProvider(provider, typeof(DateTime)); }
        return ValueSerializer.GetSerializerFor(type: typeof(DateTime))?.GetType() == typeof(DateTimeValueSerializer);
    }
    private static bool Same(DateTime left, DateTime right) => left.Ticks == right.Ticks && left.Kind == right.Kind;
    private static Exception? Failure(Func<object?> action) { try { _ = action(); return null; } catch (Exception error) { return error; } }
}
public sealed class Hostile { public int Calls { get; private set; } public override string ToString() { Calls++; throw new InvalidOperationException(); } }
public sealed class Host
{
    public DateTime Plain { get; set; }
    [ValueSerializer(typeof(Replacement))] public DateTime Attributed { get; set; }
    [TypeConverter(typeof(PropertyConverter))] public DateTime Converted { get; set; }
}
public sealed class Replacement : ValueSerializer;
public sealed class PropertyConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string);
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => DateTime.MinValue;
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => "property-converter";
}
public sealed class Extended : DateTimeValueSerializer
{
    public int Calls { get; private set; }
    public override bool CanConvertFromString(string value, IValueSerializerContext context) { Calls++; return true; }
    public override bool CanConvertToString(object value, IValueSerializerContext context) { Calls++; return true; }
    public override object ConvertFromString(string value, IValueSerializerContext context) { Calls++; return this; }
    public override string ConvertToString(object value, IValueSerializerContext context) { Calls++; return "custom"; }
    public Exception FromError(object? value) => GetConvertFromException(value);
    public Exception ToError(object? value, Type? destinationType) => GetConvertToException(value, destinationType);
}
public class PoisonContext : IValueSerializerContext
{
    public int Calls { get; protected set; }
    protected Exception Fail() { Calls++; return new InvalidOperationException("Context must not be consulted by a direct DateTime conversion."); }
    public IContainer? Container => throw Fail(); public object? Instance => throw Fail(); public PropertyDescriptor? PropertyDescriptor => throw Fail();
    public object? GetService(Type serviceType) => throw Fail(); public bool OnComponentChanging() => throw Fail(); public void OnComponentChanged() => throw Fail();
    public virtual ValueSerializer GetValueSerializerFor(Type type) => throw Fail(); public virtual ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor) => throw Fail();
}
public sealed class SelectingContext(ValueSerializer selected) : PoisonContext
{
    public override ValueSerializer GetValueSerializerFor(Type type) { Calls++; return selected; }
    public override ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor) { Calls++; return selected; }
}

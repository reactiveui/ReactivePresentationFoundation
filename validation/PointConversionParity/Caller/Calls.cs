using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Converters;
using System.Windows.Markup;

public static class PointCalls
{
    public static string Run()
    {
        AssertIdentity();
        var converter = new PointConverter();
        var serializer = new PointValueSerializer();
        var context = new UnusedContext();
        var rows = new List<object>();
        void Add(string id, Func<object?> action)
        {
            try { rows.Add(new { id, result = Normalize(action()), error = (object?)null }); }
            catch (Exception e) { while (e is TargetInvocationException && e.InnerException is not null) e = e.InnerException; rows.Add(new { id, result = (object?)null, error = new { type = e.GetType().FullName, parameter = (e as ArgumentException)?.ParamName, message = e.Message } }); }
        }
        static object? Normalize(object? value) => value is Point point ? new { type = "Point", x = point.X.ToString("R", CultureInfo.InvariantCulture), y = point.Y.ToString("R", CultureInfo.InvariantCulture) } : value;
        Type?[] types = [null, typeof(string), typeof(Point), typeof(object), typeof(int), typeof(InstanceDescriptor)];
        foreach (var type in types)
        {
            Add("can-from/" + type?.FullName, () => converter.CanConvertFrom(context, type!));
            Add("can-to/" + type?.FullName, () => converter.CanConvertTo(context, type));
        }
        Add("type-discovery", () => TypeDescriptor.GetConverter(typeof(Point)).GetType().FullName);
        Add("serializer-discovery", () => ValueSerializer.GetSerializerFor(typeof(Point))?.GetType().FullName);
        var property = TypeDescriptor.GetProperties(typeof(PointOwner))["Position"]!;
        Add("property-discovery", () => property.Converter.GetType().FullName);
        Add("property-roundtrip", () => { var owner = new PointOwner(); property.SetValue(owner, property.Converter.ConvertFromInvariantString("1.25,2.5")); return owner.Position; });
        Add("serializer-property-discovery", () => ValueSerializer.GetSerializerFor(property)?.GetType().FullName);
        Add("nullable-named-calls", () => { ITypeDescriptorContext? nullableContext = null; CultureInfo? nullableCulture = null; Type? nullableType = null; object? nullableValue = null; _ = converter.CanConvertFrom(context: nullableContext, sourceType: nullableType!); _ = converter.CanConvertTo(context: nullableContext, destinationType: nullableType); _ = converter.ConvertFrom(context: nullableContext, culture: nullableCulture, value: "1,2"); _ = converter.ConvertTo(context: nullableContext, culture: nullableCulture, value: nullableValue, destinationType: typeof(string)); return serializer.ConvertToString(value: new Point(1,2), context: null); });
        var descriptor = new InstanceDescriptor(typeof(Point).GetConstructor([typeof(double), typeof(double)]), new object[] { 1.25, 2.5 });
        object?[] values = [null, new object(), 3, "1.25,2.5", new Point(1.25, 2.5), descriptor, DBNull.Value];
        foreach (var (value,index) in values.Select((value,index)=>(value,index)))
        {
            Add("from-value/" + index, () => converter.ConvertFrom(context, CultureInfo.InvariantCulture, value!));
            Add("serializer-can-to/" + index, () => serializer.CanConvertToString(value!, context));
            Add("serializer-to/" + index, () => serializer.ConvertToString(value!, context));
            foreach (var type in types) Add("to-value/" + index + "/" + type?.FullName, () => converter.ConvertTo(context, CultureInfo.InvariantCulture, value, type!));
        }
        string?[] strings = [null,""," ","1,2","1 2","1\t2"," 1 , 2 ","1, 2",",1,2","1,,2","1,2,","1,2,3","1","1;2","1.25,2.5","1,25;2,5","NaN,Infinity","-Infinity,+Infinity","∞,−∞","1e309,-1e309","+1,-2","-0,0","1e-2,3E+2","1\0,2","1,2\0","\u00a01\u00a0,\u00a02\u00a0","١,٢","1_0,2","1\n2","1,\n2"];
        var customCulture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        customCulture.NumberFormat.NegativeSign = "minus";
        customCulture.NumberFormat.PositiveSign = "plus";
        foreach (var culture in new CultureInfo?[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("de-DE"), customCulture, null })
        {
            var name = ReferenceEquals(culture, customCulture) ? "custom" : culture?.Name ?? "null";
            foreach (var (text,index) in strings.Select((text,index)=>(text,index))) Add("parse/"+name+"/"+index, () => converter.ConvertFrom(context, culture, text!));
            foreach (var point in new[] { new Point(1.25, -2.5), new Point(-0d, double.NaN), new Point(double.PositiveInfinity, double.NegativeInfinity) }) Add("format/"+name+"/"+point.ToString(CultureInfo.InvariantCulture), () => converter.ConvertTo(context, culture, point, typeof(string)));
        }
        foreach (var (text,index) in strings.Select((text,index)=>(text,index)))
        {
            Add("serializer-can-from/"+index, () => serializer.CanConvertFromString(text!, context));
            Add("serializer-from/"+index, () => serializer.ConvertFromString(text!, context));
        }
        var previous = CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR"); Add("null-culture-format", () => converter.ConvertTo(context, null, new Point(1.25,-2.5), typeof(string))); Add("null-culture-parse", () => converter.ConvertFrom(context, null,"1.25,2.5")); Add("serializer-current-culture", () => serializer.ConvertToString(new Point(1.25,-2.5),context)); }
        finally { CultureInfo.CurrentCulture = previous; }
        Add("custom-provider-point", () => new Point(1.25, -2.5).ToString(new TrackingProvider()));
        Add("custom-provider-formattable", () => ((IFormattable)new Point(1.25,-2.5)).ToString("F1",new TrackingProvider()));
        var provider = new OwnerProvider();
        TypeDescriptor.AddProvider(provider, typeof(PointOwner));
        try { Add("custom-type-provider", () => TypeDescriptor.GetProperties(typeof(PointOwner))["Position"]!.Converter.ConvertFromInvariantString("ignored")); }
        finally { TypeDescriptor.RemoveProvider(provider, typeof(PointOwner)); }
        return JsonSerializer.Serialize(new { rows }, new JsonSerializerOptions { WriteIndented = true });
    }
    static void AssertIdentity()
    {
        var manifestPath = Environment.GetEnvironmentVariable("POINT_MANIFEST");
        if (manifestPath is null) return;
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        foreach (var assembly in new[] { typeof(Point).Assembly, typeof(ValueSerializer).Assembly, typeof(PointCalls).Assembly })
        {
            var item = manifest.RootElement.GetProperty("runtime").EnumerateArray().Single(item => item.GetProperty("name").GetString() == assembly.GetName().Name);
            if (assembly.Location != item.GetProperty("path").GetString() || assembly.ManifestModule.ModuleVersionId.ToString() != item.GetProperty("mvid").GetString()) throw new InvalidOperationException("Actor/caller path or MVID differs from immutable prelaunch manifest: " + assembly.FullName);
        }
    }
    public sealed class PointOwner { public Point Position { get; set; } }
    sealed class TrackingProvider : IFormatProvider, ICustomFormatter
    {
        public object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : CultureInfo.GetCultureInfo("fr-FR").GetFormat(formatType!);
        public string Format(string? format, object? arg, IFormatProvider? provider) => $"[{arg?.GetType().Name}:{(arg is IFormattable f ? f.ToString(format,CultureInfo.InvariantCulture) : arg?.ToString())}]";
    }
    sealed class OwnerProvider : TypeDescriptionProvider
    {
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) => new OwnerDescriptor();
    }
    sealed class OwnerDescriptor : CustomTypeDescriptor
    {
        public override PropertyDescriptorCollection GetProperties() => new([new PositionDescriptor()]);
    }
    sealed class PositionDescriptor : PropertyDescriptor
    {
        public PositionDescriptor() : base("Position", []) { }
        public override Type ComponentType => typeof(PointOwner);
        public override Type PropertyType => typeof(Point);
        public override bool IsReadOnly => false;
        public override TypeConverter Converter => new CustomConverter();
        public override bool CanResetValue(object component) => false;
        public override object? GetValue(object? component) => ((PointOwner)component!).Position;
        public override void ResetValue(object component) { }
        public override void SetValue(object? component, object? value) => ((PointOwner)component!).Position = (Point)value!;
        public override bool ShouldSerializeValue(object component) => true;
    }
    sealed class CustomConverter : TypeConverter { public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => new Point(7,9); }
    sealed class UnusedContext : ITypeDescriptorContext, IValueSerializerContext
    {
        public IContainer? Container => throw new InvalidOperationException("Unexpected context access");
        public object? Instance => throw new InvalidOperationException("Unexpected context access");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("Unexpected context access");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("Unexpected context access");
        public bool OnComponentChanging() => throw new InvalidOperationException("Unexpected context access");
        public void OnComponentChanged() => throw new InvalidOperationException("Unexpected context access");
        public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor) => throw new InvalidOperationException("Unexpected context access");
        public ValueSerializer GetValueSerializerFor(Type type) => throw new InvalidOperationException("Unexpected context access");
    }
}

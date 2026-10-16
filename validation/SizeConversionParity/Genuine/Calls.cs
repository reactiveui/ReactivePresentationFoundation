using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Converters;
using System.Windows.Markup;

public static class Calls
{
    public static string[] Run()
    {
        var original = CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; return RunCore(); }
        finally { CultureInfo.CurrentCulture = original; }
    }
    private static string[] RunCore()
    {
        var rows = new List<string>();
        void Record(string key, Func<object?> action)
        {
            try { rows.Add(key + " => " + Describe(action())); }
            catch (Exception e) { rows.Add(key + " => !" + e.GetType().FullName + "|" + (e is ArgumentException a ? a.ParamName : "") + "|" + e.Message); }
        }
        var converter = new SizeConverter();
        var serializer = new SizeValueSerializer();
        Type?[] types = [null, typeof(string), typeof(Size), typeof(int), typeof(object), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor)];
        foreach (var type in types)
        {
            Record("CanFrom:" + type, () => converter.CanConvertFrom(null, type!));
            Record("CanTo:" + type, () => converter.CanConvertTo(null, type));
        }
        object?[] objects = [null, new object(), 1, "1,2", new Size(1.25, 2.5)];
        foreach (var value in objects)
        {
            Record("ConvertFromObject:" + Describe(value), () => converter.ConvertFrom(null, null, value!));
            Record("SerializerCanTo:" + Describe(value), () => serializer.CanConvertToString(value!, null));
            Record("SerializerTo:" + Describe(value), () => serializer.ConvertToString(value!, null));
            foreach (var type in types)
                Record("ConvertTo:" + Describe(value) + ":" + type, () => converter.ConvertTo(null, CultureInfo.InvariantCulture, value, type!));
        }
        string?[] inputs = [null, "", " ", "1", "1,2", "1 2", "1\t2", " 1 , 2 ", ",1,2", "1,,2", "1, ,2", "1,2,", "1,2 , ", "1,2,3", "1 2 3", "1;2", "1.25,2.5", "1,25;2,5", "NaN,Infinity", "-Infinity,NaN", "nan,+infinity", "1e309,-1e309", "+1,-0", "0x1,2", "1_0,2", "1\u00a02", "1\u20032", "1\0,2", "1,2\0", "1, 2;", "1 ,", "a,b", "1,a", "a", "1,,", "1,,a", "1,2,,3", "Empty", " Empty ", "Empty,", "Empty,1", "Empty 1", "Empty,,", "empty", "EMPTY", "-1,2", "1,-2", "-1,-2", "-1,a", "-1,2,3", "-1,2,", "NaN,-1", "-0,-0", "0,0", "1.7976931348623157E308,5E-324", "1e309,1e309"];
        foreach (var input in inputs)
        {
            Record("Parse:" + Escape(input), () => Size.Parse(input!));
            Record("SerializerCanFrom:" + Escape(input), () => serializer.CanConvertFromString(input!, null));
            Record("SerializerFrom:" + Escape(input), () => serializer.ConvertFromString(input!, null));
            foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("en-US") })
                Record("ConvertFrom:" + culture.Name + ":" + Escape(input), () => converter.ConvertFrom(null, culture, input!));
        }
        var values = new[] { new Size(1.25,2.5), new Size(double.NaN,double.PositiveInfinity), Size.Empty, new Size(1e-30,1e30) };
        var custom = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
        custom.NumberDecimalSeparator = ",,";
        IFormatProvider?[] providers = [null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("de-DE"), custom, new EmptyProvider()];
        foreach (var current in new[] { "en-US", "fr-FR" })
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(current);
            foreach (var value in values)
            {
                Record("ToString:" + current + ":" + Describe(value), () => value.ToString());
                foreach (var provider in providers)
                {
                    var key = current + ":" + Describe(value) + ":" + (provider is CultureInfo c ? c.Name : provider?.GetType().Name ?? "null");
                    Record("Provider:" + key, () => value.ToString(provider));
                    Record("ConverterTo:" + key, () => converter.ConvertTo(null, provider as CultureInfo, value, typeof(string)));
                    foreach (var format in new string?[] { null, "", "G", "F2", "R", "0.000", "{bad" })
                        Record("Formatted:" + key + ":" + format, () => ((IFormattable)value).ToString(format, provider));
                }
            }
        }
        Record("DescriptorConverter", () => TypeDescriptor.GetConverter(typeof(Size)).GetType().FullName);
        Record("DescriptorSerializer", () => ValueSerializer.GetSerializerFor(typeof(Size))?.GetType().FullName);
        var host = new Host();
        var property = TypeDescriptor.GetProperties(host)[nameof(Host.Value)]!;
        Record("PropertyConverter", () => property.Converter.GetType().FullName);
        Record("PropertySerializer", () => ValueSerializer.GetSerializerFor(property)?.GetType().FullName);
        Record("PropertySet", () => { property.SetValue(host, property.Converter.ConvertFromInvariantString("2.5,3.5")); return host.Value; });
        var customCulture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        customCulture.NumberFormat.NumberDecimalSeparator = ",";
        Record("CustomCultureFromInvariant", () => converter.ConvertFrom(null, customCulture, "1.25,2.5"));
        Record("CustomCultureFromLocal", () => converter.ConvertFrom(null, customCulture, "1,25;2,5"));
        Record("CustomCultureTo", () => converter.ConvertTo(null, customCulture, new Size(1.25, 2.5), typeof(string)));
        var descriptor = new System.ComponentModel.Design.Serialization.InstanceDescriptor(typeof(Size).GetConstructor([typeof(double), typeof(double)])!, new object[] { 3d, 4d });
        Record("DescriptorFrom", () => converter.ConvertFrom(descriptor));
        var context = new HostileContext();
        Record("HostileContextFrom", () => converter.ConvertFrom(context, null, "1,2"));
        Record("HostileContextTo", () => converter.ConvertTo(context, null, Size.Empty, typeof(string)));
        Record("HostileValueNullType", () => converter.ConvertTo(context, null, new HostileValue(), null!));
        Record("SerializerHostileContext", () => serializer.ConvertFromString("Empty", new HostileSerializerContext()));
        var customProvider = new HostProvider(TypeDescriptor.GetProvider(typeof(Host)));
        TypeDescriptor.AddProvider(customProvider, typeof(Host));
        try
        {
            Record("CustomDescriptorConverter", () => TypeDescriptor.GetConverter(host).GetType().FullName);
            Record("CustomDescriptorConversion", () => TypeDescriptor.GetConverter(host).ConvertFromInvariantString("Empty"));
        }
        finally { TypeDescriptor.RemoveProvider(customProvider, typeof(Host)); }
        return rows.ToArray();
    }
    private static string Escape(string? value) => value is null ? "<null>" : value.Replace("\0", "\\0").Replace("\t", "\\t");
    private static string Describe(object? value) => value switch { null => "<null>", Size v => "Size:" + BitConverter.DoubleToInt64Bits(v.Width).ToString("x16", CultureInfo.InvariantCulture) + "," + BitConverter.DoubleToInt64Bits(v.Height).ToString("x16", CultureInfo.InvariantCulture), _ => Convert.ToString(value, CultureInfo.InvariantCulture)! };
    private sealed class EmptyProvider : IFormatProvider { public object? GetFormat(Type? formatType) => null; }
    public sealed class Host { public Size Value { get; set; } }
    private sealed class HostProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) => new HostDescriptor(base.GetTypeDescriptor(objectType, instance));
    }
    private sealed class HostDescriptor(ICustomTypeDescriptor? parent) : CustomTypeDescriptor(parent)
    {
        public override TypeConverter GetConverter() => new SizeConverter();
    }
    private sealed class HostileValue { public override string ToString() => throw new InvalidOperationException("value touched"); }
    private sealed class HostileContext : ITypeDescriptorContext
    {
        public IContainer? Container => throw new InvalidOperationException("context touched");
        public object? Instance => throw new InvalidOperationException("context touched");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("context touched");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("context touched");
        public void OnComponentChanged() => throw new InvalidOperationException("context touched");
        public bool OnComponentChanging() => throw new InvalidOperationException("context touched");
    }
    private sealed class HostileSerializerContext : IValueSerializerContext
    {
        public IContainer? Container => throw new InvalidOperationException("context touched");
        public object? Instance => throw new InvalidOperationException("context touched");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("context touched");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("context touched");
        public void OnComponentChanged() => throw new InvalidOperationException("context touched");
        public bool OnComponentChanging() => throw new InvalidOperationException("context touched");
        public ValueSerializer? GetValueSerializerFor(PropertyDescriptor descriptor) => throw new InvalidOperationException("context touched");
        public ValueSerializer? GetValueSerializerFor(Type type) => throw new InvalidOperationException("context touched");
    }
}

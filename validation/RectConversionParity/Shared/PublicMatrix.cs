using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Markup;
using RectConversionValidation;

public static class SerializerMatrix
{
    public static string Run()
    {
        var observations = new List<object>();
        void Observe(string operation, string? input, Func<object?> action)
        {
            try { var value = action(); observations.Add(new { operation, input, result = value is Rect rect ? ((IFormattable)rect).ToString("R", CultureInfo.InvariantCulture) : value?.ToString(), resultType = value?.GetType().FullName }); }
            catch(Exception error) { observations.Add(new { operation, input, failure = error.GetType().FullName, error.Message, parameter = (error as ArgumentException)?.ParamName }); }
        }
        var context = new Context();
        var original = CultureInfo.CurrentCulture;
        try
        {
            foreach (var cultureName in new[] { "", "en-US", "fr-FR", "de-DE", "ar-SA" })
            {
                var culture = CultureInfo.GetCultureInfo(cultureName);
                CultureInfo.CurrentCulture = culture;
                foreach (var text in new string?[] { null, "", " ", "Empty", " Empty ", "empty", "EMPTY", "Empty,", "Empty 1", "0,0,0,0", "1,2,3,4", "1 2 3 4", "1, 2 3 ,4", "1\t2\r\n3 4", "1,2,3,4,", ",1,2,3,4", "1,,2,3,4", "1,2,3", "1,2,3,4,5", "1.5,2.5,3.5,4.5", "1,5;2,5;3,5;4,5", "1;2;3;4", "1,2,-3,4", "1,2,3,-4", "1,2,-3,-4", "NaN,NaN,NaN,NaN", "Infinity,-Infinity,Infinity,Infinity", "1,2,-Infinity,3", "1e2,2e-2,3,4", "1,2,3,not", "1 2 3 4,", "1,2,3,4  ", "1\u00a02\u20033\u20284", "1,2,3,4\0", "1,2,3,4,,", "1,2,3,4 ," })
                {
                    var key = cultureName + ":" + (text ?? "<null>");
                    Observe("CanRead",key,() => Calls.CanRead(text,context));
                    Observe("Read",key,() => Calls.Read(text,context));
                    Observe("From",key,() => Calls.From(text,culture,context));
                }
                foreach(var value in new object?[] { null, 1, "1,2,3,4", true, new object(), default(Rect), Rect.Empty, new Rect(1.25,-2.5,3.75,4.125), new Rect(double.NaN,double.PositiveInfinity,double.NaN,double.PositiveInfinity), new Rect(-0.0,-0.0,-0.0,-0.0) })
                {
                    var key = cultureName + ":" + (value is Rect rect ? rect.ToString(CultureInfo.InvariantCulture) : value?.GetType().Name ?? "<null>");
                    Observe("CanWrite",key,() => Calls.CanWrite(value,context));
                    Observe("Write",key,() => Calls.Write(value,context));
                    foreach(var destination in new Type?[] { null, typeof(string), typeof(Rect), typeof(object), typeof(int), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor) })
                    {
                        Observe("To:" + destination?.FullName,key,() => Calls.To(value,destination,culture,context));
                    }
                    if(value is not string) Observe("From:wrong",key,() => Calls.From(value,culture,context));
                }
            }
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            foreach (var type in new Type?[] { null, typeof(string), typeof(Rect), typeof(object), typeof(int), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor) })
            {
                Observe("CanFrom",type?.FullName,() => Calls.CanFrom(type,context));
                Observe("CanTo",type?.FullName,() => Calls.CanTo(type,context));
            }
            Observe("From:nullculture",null,() => Calls.From("1,2,3,4",null,null));
            Observe("To:nullculture",null,() => Calls.To(new Rect(1.5,2.5,3.5,4.5),typeof(string),null,null));
            Observe("Read:nullcontext",null,() => Calls.Read("Empty",null));
            Observe("Write:nullcontext",null,() => Calls.Write(Rect.Empty,null));
            foreach(var text in new string?[] { null, "", "Empty", "1,2,3,4", "1,2,-3,4", "1,2,3,-4", "1,2,-3,no", "1,2,-3,4,5", "NaN,Infinity,NaN,Infinity" })
                Observe("Parse",text,() => Calls.Parse(text));
            var descriptor = new System.ComponentModel.Design.Serialization.InstanceDescriptor(typeof(Rect).GetConstructor([typeof(double),typeof(double),typeof(double),typeof(double)]), new object[] { 1.0,2.0,3.0,4.0 });
            Observe("From:InstanceDescriptor",null,() => Calls.From(descriptor,null,context));
            var formatter = new TrackingCulture();
            Observe("To:customformatter",null,() => Calls.To(new Rect(1.25,2.5,3.75,4.0),typeof(string),formatter,context));
            Observe("To:customformatter:calls",null,() => string.Join("|",formatter.Calls));
            formatter.Calls.Clear();
            Observe("To:customformatter:empty",null,() => Calls.To(Rect.Empty,typeof(string),formatter,context));
            Observe("To:customformatter:empty:calls",null,() => string.Join("|",formatter.Calls));
            var custom = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            custom.NumberFormat.NumberDecimalSeparator = ",,";
            Observe("To:customdecimal",null,() => Calls.To(new Rect(1.5,2.5,3.5,4.5),typeof(string),custom,null));
            foreach(var text in new[] { "1,2,-3,4,5", "1,2,-3,no", "Empty,,", " Empty\t,\t", "1,2,3,4, ,", "not,,2,3,4", "1,2,3,4 \t 5", "1,2,3,4\0junk", "1,234,5,6", "∞,∞,∞,∞" })
            {
                Observe("Order:Read",text,() => Calls.Read(text,context));
                Observe("Order:From",text,() => Calls.From(text,null,context));
            }
            Observe("Discover",null,() => Calls.Discover()?.GetType().FullName);
            Observe("Discover:converter",null,() => TypeDescriptor.GetConverter(typeof(Rect)).GetType().FullName);
            Observe("Discover:property",null,() => ValueSerializer.GetSerializerFor(TypeDescriptor.GetProperties(typeof(Bounds))[nameof(Bounds.Value)]!)?.GetType().FullName);
            foreach(var attribute in typeof(Rect).GetCustomAttributesData().Where(a => a.AttributeType == typeof(ValueSerializerAttribute) || a.AttributeType == typeof(TypeConverterAttribute)))
                Observe("Attribute:" + attribute.AttributeType.FullName,null,() => attribute.Constructor.GetParameters().Single().ParameterType.FullName + ":" + (attribute.ConstructorArguments.Single().Value is Type type ? type.FullName : attribute.ConstructorArguments.Single().Value));
            var provider = new Provider();
            TypeDescriptor.AddProvider(provider,typeof(Rect));
            try
            {
                Observe("Provider:CanRead",null,() => Calls.CanRead(null,context));
                Observe("Provider:CanWrite",null,() => Calls.CanWrite(Rect.Empty,context));
                Observe("Provider:Read",null,() => Calls.Read("1,2,3,4",context));
                Observe("Provider:Write",null,() => Calls.Write(Rect.Empty,context));
                Observe("Provider:Converter",null,() => TypeDescriptor.GetConverter(typeof(Rect)).ConvertFromInvariantString("raw"));
                Observe("Provider:Calls",null,() => provider.Converter.Count);
            }
            finally { TypeDescriptor.RemoveProvider(provider,typeof(Rect)); }
            Observe("Provider:Restored",null,() => TypeDescriptor.GetConverter(typeof(Rect)).GetType().FullName);
        }
        finally { CultureInfo.CurrentCulture = original; }
        return JsonSerializer.Serialize(new { actor = typeof(System.Windows.Converters.RectValueSerializer).Assembly.Location, caller = typeof(Calls).Assembly.Location, observations },new JsonSerializerOptions { WriteIndented = true });
    }
    public sealed class Bounds { public Rect Value { get; set; } }
    private sealed class Provider : TypeDescriptionProvider
    {
        public TrackingConverter Converter { get; } = new();
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) => new Descriptor(Converter);
    }
    private sealed class Descriptor(TrackingConverter converter) : CustomTypeDescriptor
    {
        public override TypeConverter GetConverter() => converter;
    }
    private sealed class TrackingConverter : TypeConverter
    {
        public int Count { get; private set; }
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) { Count++; return "provider:" + value; }
    }
    private sealed class TrackingCulture : CultureInfo, ICustomFormatter
    {
        public TrackingCulture() : base("fr-FR") { }
        public List<string> Calls { get; } = new();
        public override object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : base.GetFormat(formatType);
        public string Format(string? format, object? arg, IFormatProvider? formatProvider)
        {
            Calls.Add($"{arg?.GetType().Name}:{format ?? "<null>"}:{(arg is IFormattable f ? f.ToString(null,CultureInfo.InvariantCulture) : arg)}");
            return arg is IFormattable formattable ? formattable.ToString(format,CultureInfo.InvariantCulture) : arg?.ToString() ?? "";
        }
    }
    private sealed class Context : IValueSerializerContext
    {
        public IContainer? Container => throw new InvalidOperationException("context accessed");
        public object? Instance => throw new InvalidOperationException("context accessed");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("context accessed");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("context accessed");
        public void OnComponentChanged() => throw new InvalidOperationException("context accessed");
        public bool OnComponentChanging() => throw new InvalidOperationException("context accessed");
        public ValueSerializer? GetValueSerializerFor(PropertyDescriptor descriptor) => throw new InvalidOperationException("context accessed");
        public ValueSerializer? GetValueSerializerFor(Type type) => throw new InvalidOperationException("context accessed");
    }
}

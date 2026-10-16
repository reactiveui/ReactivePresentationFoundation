using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Markup;
using MatrixConversionValidation;

public static class SerializerMatrix
{
    public static string Run()
    {
        var observations = new List<object>();
        void Observe(string operation, string? input, Func<object?> action)
        {
            try { var value = action(); observations.Add(new { operation, input, result = value is Matrix rect ? ((IFormattable)rect).ToString("R", CultureInfo.InvariantCulture) : value?.ToString(), resultType = value?.GetType().FullName }); }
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
                foreach (var text in new string?[] { null, "", " ", "Identity", " Identity ", "identity", "IDENTITY", "Identity,", "Identity 1", "0,0,0,0,0,0", "1,2,3,4,5,6", "1 2 3 4 5 6", "1, 2 3 ,4", "1\t2\r\n3 4", "1,2,3,4,5,6,", ",1,2,3,4,5,6", "1,,2,3,4", "1,2,3", "1,2,3,4,5,6,5", "1.5,2.5,3.5,4.5,5.5,6.5", "1,5;2,5;3,5;4,5", "1;2;3;4", "1,2,-3,4", "1,2,3,-4", "1,2,-3,-4", "NaN,NaN,NaN,NaN,NaN,NaN", "Infinity,-Infinity,Infinity,Infinity,Infinity,-Infinity", "1,2,-Infinity,3", "1e2,2e-2,3,4,5,6", "1,2,3,4,5,not", "1 2 3 4 5 6,", "1,2,3,4,5,6  ", "1\u00a02\u20033\u20284", "1,2,3,4,5,6\0", "1,2,3,4,5,6,,", "1,2,3,4,5,6 ," })
                {
                    var key = cultureName + ":" + (text ?? "<null>");
                    Observe("CanRead",key,() => Calls.CanRead(text,context));
                    Observe("Read",key,() => Calls.Read(text,context));
                    Observe("From",key,() => Calls.From(text,culture,context));
                }
                foreach(var value in new object?[] { null, 1, "1,2,3,4,5,6", true, new object(), default(Matrix), Matrix.Identity, new Matrix(1.25,-2.5,3.75,4.125,5.5,-6.25), new Matrix(double.NaN,double.PositiveInfinity,double.NaN,double.PositiveInfinity,double.NegativeInfinity,-0.0), new Matrix(-0.0,-0.0,-0.0,-0.0,-0.0,-0.0) })
                {
                    var key = cultureName + ":" + (value is Matrix rect ? rect.ToString(CultureInfo.InvariantCulture) : value?.GetType().Name ?? "<null>");
                    Observe("CanWrite",key,() => Calls.CanWrite(value,context));
                    Observe("Write",key,() => Calls.Write(value,context));
                    foreach(var destination in new Type?[] { null, typeof(string), typeof(Matrix), typeof(object), typeof(int), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor) })
                    {
                        Observe("To:" + destination?.FullName,key,() => Calls.To(value,destination,culture,context));
                    }
                    if(value is not string) Observe("From:wrong",key,() => Calls.From(value,culture,context));
                }
            }
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            foreach (var type in new Type?[] { null, typeof(string), typeof(Matrix), typeof(object), typeof(int), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor) })
            {
                Observe("CanFrom",type?.FullName,() => Calls.CanFrom(type,context));
                Observe("CanTo",type?.FullName,() => Calls.CanTo(type,context));
            }
            Observe("From:nullculture",null,() => Calls.From("1,2,3,4,5,6",null,null));
            Observe("To:nullculture",null,() => Calls.To(new Matrix(1.5,2.5,3.5,4.5,5.5,6.5),typeof(string),null,null));
            Observe("Read:nullcontext",null,() => Calls.Read("Identity",null));
            Observe("Write:nullcontext",null,() => Calls.Write(Matrix.Identity,null));
            foreach(var text in new string?[] { null, "", "Identity", "1,2,3,4,5,6", "1,2,-3,4", "1,2,3,-4", "1,2,-3,no", "1,2,-3,4,5", "NaN,Infinity,NaN,Infinity" })
                Observe("Parse",text,() => Calls.Parse(text));
            var descriptor = new System.ComponentModel.Design.Serialization.InstanceDescriptor(typeof(Matrix).GetConstructor([typeof(double),typeof(double),typeof(double),typeof(double),typeof(double),typeof(double)]), new object[] { 1.0,2.0,3.0,4.0,5.0,6.0 });
            Observe("From:InstanceDescriptor",null,() => Calls.From(descriptor,null,context));
            var formatter = new TrackingCulture();
            Observe("To:customformatter",null,() => Calls.To(new Matrix(1.25,2.5,3.75,4.0,5.25,6.5),typeof(string),formatter,context));
            Observe("To:customformatter:calls",null,() => string.Join("|",formatter.Calls));
            formatter.Calls.Clear();
            Observe("To:customformatter:identity",null,() => Calls.To(Matrix.Identity,typeof(string),formatter,context));
            Observe("To:customformatter:identity:calls",null,() => string.Join("|",formatter.Calls));
            var custom = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            custom.NumberFormat.NumberDecimalSeparator = ",,";
            Observe("To:customdecimal",null,() => Calls.To(new Matrix(1.5,2.5,3.5,4.5,5.5,6.5),typeof(string),custom,null));
            foreach(var text in new[] { "1,2,-3,4,5", "1,2,-3,no", "Identity,,", " Identity\t,\t", "1,2,3,4,5,6, ,", "not,,2,3,4", "1,2,3,4,5,6 \t 5", "1,2,3,4,5,6\0junk", "1,234,5,6", "∞,∞,∞,∞,∞,∞" })
            {
                Observe("Order:Read",text,() => Calls.Read(text,context));
                Observe("Order:From",text,() => Calls.From(text,null,context));
            }
            foreach(var text in new string?[] { "1,0,0,1,0,0", "1,0,0,1,-0,-0", "-1,-2,-3,-4,-5,-6", "1, 2 3 ,4\t5\n6", "1\u00a02\u20033\u20284\t5 6", "1,2,3,4,5", "1,2,3,4,5,,6", "1,2,3,4,5,6,7", "1,2,3,4,not,6", "1,2,3,4,5,not,7", "1,2,3,4,5,not,,", "Identity 2", "Identity;", "Identity\0", "1e309,-1e309,NaN,NaN,0,0", "1,2,3,4,5,6\0junk", "NaN,Infinity,-Infinity,0,-0,1" })
            {
                Observe("Six:Read",text,() => Calls.Read(text,null));
                Observe("Six:From",text,() => Calls.From(text,null,null));
                Observe("Six:Parse",text,() => Calls.Parse(text));
            }
            foreach(var value in new[] { Matrix.Identity, new Matrix(1,0,0,1,-0.0,-0.0), new Matrix(1.25,-2.5,3.75,4.125,5.5,-6.25) })
            foreach(var cultureName in new[] { "", "fr-FR", "ar-SA" })
            foreach(var format in new string?[] { null, "R", "F2", "E3", "Q" })
                Observe("Format",cultureName + ":" + format + ":" + value.ToString(CultureInfo.InvariantCulture),() => Calls.Format(value,format,CultureInfo.GetCultureInfo(cultureName)));
            Observe("Format:custom",null,() => Calls.Format(new Matrix(1.25,2.5,3.75,4,5.25,6.5),"F2",formatter));
            Observe("Format:custom:calls",null,() => string.Join("|",formatter.Calls));
            Observe("Format:nullprovider",null,() => Calls.Format(new Matrix(1.25,2.5,3.75,4,5.25,6.5),null,null));
            Observe("Text:current",null,() => Calls.Text(new Matrix(1.25,2.5,3.75,4,5.25,6.5)));
            Observe("Text:provider",null,() => Calls.Text(new Matrix(1.25,2.5,3.75,4,5.25,6.5),CultureInfo.GetCultureInfo("fr-FR")));
            Observe("Discover",null,() => Calls.Discover()?.GetType().FullName);
            Observe("Discover:converter",null,() => TypeDescriptor.GetConverter(typeof(Matrix)).GetType().FullName);
            Observe("Discover:property",null,() => ValueSerializer.GetSerializerFor(TypeDescriptor.GetProperties(typeof(Bounds))[nameof(Bounds.Value)]!)?.GetType().FullName);
            foreach(var attribute in typeof(Matrix).GetCustomAttributesData().Where(a => a.AttributeType == typeof(ValueSerializerAttribute) || a.AttributeType == typeof(TypeConverterAttribute)))
                Observe("Attribute:" + attribute.AttributeType.FullName,null,() => attribute.Constructor.GetParameters().Single().ParameterType.FullName + ":" + (attribute.ConstructorArguments.Single().Value is Type type ? type.FullName : attribute.ConstructorArguments.Single().Value));
            var provider = new Provider();
            TypeDescriptor.AddProvider(provider,typeof(Matrix));
            try
            {
                Observe("Provider:CanRead",null,() => Calls.CanRead(null,context));
                Observe("Provider:CanWrite",null,() => Calls.CanWrite(Matrix.Identity,context));
                Observe("Provider:Read",null,() => Calls.Read("1,2,3,4,5,6",context));
                Observe("Provider:Write",null,() => Calls.Write(Matrix.Identity,context));
                Observe("Provider:Converter",null,() => TypeDescriptor.GetConverter(typeof(Matrix)).ConvertFromInvariantString("raw"));
                Observe("Provider:Calls",null,() => provider.Converter.Count);
            }
            finally { TypeDescriptor.RemoveProvider(provider,typeof(Matrix)); }
            Observe("Provider:Restored",null,() => TypeDescriptor.GetConverter(typeof(Matrix)).GetType().FullName);
        }
        finally { CultureInfo.CurrentCulture = original; }
        return JsonSerializer.Serialize(new { actor = typeof(System.Windows.Media.Converters.MatrixValueSerializer).Assembly.Location, caller = typeof(Calls).Assembly.Location, observations },new JsonSerializerOptions { WriteIndented = true });
    }
    public sealed class Bounds { public Matrix Value { get; set; } }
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

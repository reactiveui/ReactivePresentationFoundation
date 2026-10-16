using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Converters;
using System.Windows.Markup;

public static class Calls
{
    public static string[] Run()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var rows = new List<string>();
        void Record(string key, Func<object?> action)
        {
            try { rows.Add(key + " => " + Describe(action())); }
            catch (Exception e) { rows.Add(key + " => !" + e.GetType().FullName + "|" + (e is ArgumentException a ? a.ParamName : "") + "|" + e.Message); }
        }
        var converter = new VectorConverter();
        var serializer = new VectorValueSerializer();
        Type?[] types = [null, typeof(string), typeof(Vector), typeof(int), typeof(object), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor)];
        foreach (var type in types)
        {
            Record("CanFrom:" + type, () => converter.CanConvertFrom(null, type!));
            Record("CanTo:" + type, () => converter.CanConvertTo(null, type));
        }
        var descriptor = new System.ComponentModel.Design.Serialization.InstanceDescriptor(typeof(Vector).GetConstructor([typeof(double), typeof(double)]), new object[] { 3d, 4d });
        object?[] objects = [null, new object(), 1, "1,2", new Vector(1.25, -2.5), descriptor];
        foreach (var value in objects)
        {
            Record("ConvertFromObject:" + Describe(value), () => converter.ConvertFrom(null, null, value!));
            Record("SerializerCanTo:" + Describe(value), () => serializer.CanConvertToString(value!, null));
            Record("SerializerTo:" + Describe(value), () => serializer.ConvertToString(value!, null));
            foreach (var type in types)
                Record("ConvertTo:" + Describe(value) + ":" + type, () => converter.ConvertTo(null, CultureInfo.InvariantCulture, value, type!));
        }
        string?[] inputs = [null, "", " ", "1", "1,2", "1 2", "1\t2", " 1 , 2 ", ",1,2", "1,,2", "1, ,2", "1,2,", "1,2 , ", "1,2,3", "1 2 3", "1;2", "1.25,-2.5", "1,25;2,5", "NaN,Infinity", "-Infinity,NaN", "nan,+infinity", "1e309,-1e309", "+1,-0", "0x1,2", "1_0,2", "1\u00a02", "1\u20032", "1\0,2", "1,2\0", "1, 2;", "1 ,", "a,b", "1,a", "a", "1,,", "1,,a", "1,2,,3"];
        foreach (var input in inputs)
        {
            Record("Parse:" + Escape(input), () => Vector.Parse(input!));
            Record("SerializerCanFrom:" + Escape(input), () => serializer.CanConvertFromString(input!, null));
            Record("SerializerFrom:" + Escape(input), () => serializer.ConvertFromString(input!, null));
            foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("en-US") })
                Record("ConvertFrom:" + culture.Name + ":" + Escape(input), () => converter.ConvertFrom(null, culture, input!));
        }
        foreach (var prefix in new[] { "", "1", "a", ",", " " })
        foreach (var first in new[] { "", "1", "a", ",", " " })
        foreach (var second in new[] { "", "1", "a", ",", " " })
        foreach (var suffix in new[] { "", "1", "a", ",", " " })
        {
            var input = prefix + first + second + suffix;
            Record("Grammar:" + input, () => Vector.Parse(input));
        }
        var values = new[] { new Vector(1.25,-2.5), new Vector(double.NaN,double.PositiveInfinity), new Vector(-0d,double.NegativeInfinity), new Vector(1e-30,1e30) };
        var custom = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
        custom.NumberDecimalSeparator = ",,";
        IFormatProvider?[] providers = [null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("de-DE"), custom, new EmptyProvider(), new CustomProvider()];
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
        Record("DescriptorConverter", () => TypeDescriptor.GetConverter(typeof(Vector)).GetType().FullName);
        Record("DescriptorSerializer", () => ValueSerializer.GetSerializerFor(typeof(Vector))?.GetType().FullName);
        return rows.ToArray();
    }
    private static string Escape(string? value) => value is null ? "<null>" : value.Replace("\0", "\\0").Replace("\t", "\\t");
    private static string Describe(object? value) => value switch { null => "<null>", Vector v => "Vector:" + BitConverter.DoubleToInt64Bits(v.X).ToString("x16", CultureInfo.InvariantCulture) + "," + BitConverter.DoubleToInt64Bits(v.Y).ToString("x16", CultureInfo.InvariantCulture), _ => Convert.ToString(value, CultureInfo.InvariantCulture)! };
    private sealed class CustomProvider : IFormatProvider, ICustomFormatter
    {
        public object? GetFormat(Type? type) => type == typeof(ICustomFormatter) ? this : null;
        public string Format(string? format, object? value, IFormatProvider? provider) => "[" + (format ?? "<null>") + "|" + Convert.ToString(value, CultureInfo.InvariantCulture) + "]";
    }
    private sealed class EmptyProvider : IFormatProvider { public object? GetFormat(Type? formatType) => null; }
}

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
        var converter = new Int32RectConverter();
        var serializer = new Int32RectValueSerializer();
        Type?[] types = [null, typeof(string), typeof(Int32Rect), typeof(int), typeof(object), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor)];
        foreach (var type in types)
        {
            Record("CanFrom:" + type, () => converter.CanConvertFrom(null, type!));
            Record("CanTo:" + type, () => converter.CanConvertTo(null, type));
        }
        var descriptor = new System.ComponentModel.Design.Serialization.InstanceDescriptor(typeof(Int32Rect).GetConstructor([typeof(int), typeof(int), typeof(int), typeof(int)]), new object[] { 1, 2, -3, 4 });
        object?[] objects = [null, new object(), 1, "1,2,3,4", new Int32Rect(1, -2, 3, -4), descriptor, Int32Rect.Empty];
        foreach (var value in objects)
        {
            Record("ConvertFromObject:" + Describe(value), () => converter.ConvertFrom(null, null, value!));
            Record("SerializerCanTo:" + Describe(value), () => serializer.CanConvertToString(value!, null));
            Record("SerializerTo:" + Describe(value), () => serializer.ConvertToString(value!, null));
            foreach (var type in types)
                Record("ConvertTo:" + Describe(value) + ":" + type, () => converter.ConvertTo(null, CultureInfo.InvariantCulture, value, type!));
        }
        string?[] inputs = [null, "", " ", "Empty", " Empty ", "empty", "Empty,", "Empty 1", "Empty,1", "Empty,,", "0,0,0,0", "1", "1,2", "1,2,3", "1,2,3,4", "1 2 3 4", "1\t2\n3\r4", " 1 , 2 , 3 , 4 ", ",1,2,3,4", "1,,2,3,4", "1, ,2,3,4", "1,2,3,4,", "1,2,3,4,5", "1;2;3;4", "1.25,2,3,4", "1,25;2;3;4", "NaN,Infinity,0,0", "1e2,2,3,4", "+1,-0,-3,-4", "0x1,2,3,4", "1_0,2,3,4", "1\u00a02\u20033 4", "1\0,2,3,4", "1,2,3,4\0", "1, 2,3, 4;", "1 ,", "a,b,c,d", "1,a,3,4", "a", "1,,", "2147483647,-2147483648,-2147483648,2147483647", "2147483648,0,0,0", "-2147483649,0,0,0", "0,2147483648,0,0", "0,0,2147483648,0", "0,0,0,2147483648"];
        foreach (var input in inputs)
        {
            Record("Parse:" + Escape(input), () => Int32Rect.Parse(input!));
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
            Record("Grammar:" + input, () => Int32Rect.Parse(input));
        }
        var values = new List<Int32Rect> { default, Int32Rect.Empty, new(1,2,3,4), new(-1,-2,-3,-4), new(int.MinValue,int.MaxValue,int.MaxValue,int.MinValue) };
        foreach (var field in Enumerable.Range(0,4))
        foreach (var component in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            var value = Int32Rect.Empty;
            switch (field) { case 0: value.X = component; break; case 1: value.Y = component; break; case 2: value.Width = component; break; case 3: value.Height = component; break; }
            values.Add(value);
        }
        foreach (var value in values)
        {
            Record("IsEmpty:"+Describe(value), () => value.IsEmpty);
            Record("HasArea:"+Describe(value), () => value.HasArea);
            Record("Hash:"+Describe(value), () => value.GetHashCode());
            Record("ObjectEqualsNull:"+Describe(value), () => value.Equals((object?)null));
            Record("ObjectEqualsWrong:"+Describe(value), () => value.Equals((object)1));
            foreach (var other in values)
            {
                var key = Describe(value)+":"+Describe(other);
                Record("EqualOp:"+key, () => value == other);
                Record("NotEqualOp:"+key, () => value != other);
                Record("StaticEquals:"+key, () => Int32Rect.Equals(value,other));
                Record("TypedEquals:"+key, () => value.Equals(other));
                Record("ObjectEquals:"+key, () => value.Equals((object)other));
            }
        }
        var custom = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
        custom.NumberDecimalSeparator = ",,";
        IFormatProvider?[] providers = [null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("de-DE"), custom, new EmptyProvider(), new CustomProvider()];
        foreach (var current in new[] { "en-US", "fr-FR" })
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(current);
            foreach (var value in values.Take(5))
            {
                Record("ToString:" + current + ":" + Describe(value), () => value.ToString());
                foreach (var provider in providers)
                {
                    var key = current + ":" + Describe(value) + ":" + (provider is CultureInfo c ? c.Name : provider?.GetType().Name ?? "null");
                    Record("Provider:" + key, () => value.ToString(provider));
                    Record("ConverterTo:" + key, () => converter.ConvertTo(null, provider as CultureInfo, value, typeof(string)));
                    foreach (var format in new string?[] { null, "", "G", "F2", "D10", "X", "0.000", "{bad", "Q" })
                        Record("Formatted:" + key + ":" + format, () => ((IFormattable)value).ToString(format, provider));
                }
            }
        }
        Record("DescriptorConverter", () => TypeDescriptor.GetConverter(typeof(Int32Rect)).GetType().FullName);
        Record("DescriptorSerializer", () => ValueSerializer.GetSerializerFor(typeof(Int32Rect))?.GetType().FullName);
        return rows.ToArray();
    }
    private static string Escape(string? value) => value is null ? "<null>" : value.Replace("\0", "\\0").Replace("\t", "\\t");
    private static string Describe(object? value) => value switch { null => "<null>", Int32Rect v => "Int32Rect:" + v.X.ToString(CultureInfo.InvariantCulture) + "," + v.Y.ToString(CultureInfo.InvariantCulture) + "," + v.Width.ToString(CultureInfo.InvariantCulture) + "," + v.Height.ToString(CultureInfo.InvariantCulture), _ => Convert.ToString(value, CultureInfo.InvariantCulture)! };
    private sealed class CustomProvider : IFormatProvider, ICustomFormatter
    {
        public object? GetFormat(Type? type) => type == typeof(ICustomFormatter) ? this : null;
        public string Format(string? format, object? value, IFormatProvider? provider) => "[" + (format ?? "<null>") + "|" + Convert.ToString(value, CultureInfo.InvariantCulture) + "]";
    }
    private sealed class EmptyProvider : IFormatProvider { public object? GetFormat(Type? formatType) => null; }
}

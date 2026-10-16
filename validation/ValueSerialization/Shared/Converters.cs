using System.ComponentModel;
using System.Globalization;

namespace ValueSerializerPolicy;

[TypeConverter(typeof(BothConverter))]
public sealed record ConvertibleParcel(int Units);

[TypeConverter(typeof(FromOnlyConverter))]
public sealed record FromOnlyParcel(int Units);

[TypeConverter(typeof(ToOnlyConverter))]
public sealed record ToOnlyParcel(int Units);

public class BothConverter : TypeConverter
{
    public static int ConversionCalls { get; private set; }
    public static void ResetCalls() => ConversionCalls = 0;
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string);
    public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        ConversionCalls++;
        return value is string text ? new ConvertibleParcel(int.Parse(text, culture ?? CultureInfo.InvariantCulture)) : throw new NotSupportedException();
    }

    public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        ConversionCalls++;
        return destinationType == typeof(string) && value is ConvertibleParcel parcel ? parcel.Units.ToString(culture ?? CultureInfo.InvariantCulture) : throw new NotSupportedException();
    }
}

public sealed class FromOnlyConverter : BothConverter
{
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => false;
}

public sealed class ToOnlyConverter : BothConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => false;
}

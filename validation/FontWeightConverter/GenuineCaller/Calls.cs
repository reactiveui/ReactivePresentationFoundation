using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows;

public static class FontWeightReferenceCalls
{
    public static string Run()
    {
        var converter = new FontWeightConverter();
        var named = (FontWeight)converter.ConvertFrom(td: null, ci: CultureInfo.InvariantCulture, value: "UltraLight")!;
        var numeric = (FontWeight)converter.ConvertFrom(td: null, ci: CultureInfo.InvariantCulture, value: "350")!;
        var descriptor = (InstanceDescriptor)converter.ConvertTo(context: null, culture: CultureInfo.InvariantCulture, value: numeric, destinationType: typeof(InstanceDescriptor))!;
        var recreated = (FontWeight)descriptor.Invoke()!;
        if (!converter.CanConvertFrom(null, typeof(string)) || converter.CanConvertFrom(null, typeof(int)) || !converter.CanConvertTo(null, typeof(InstanceDescriptor))) throw new InvalidOperationException("Converter capabilities differ.");
        if (named.ToOpenTypeWeight() != 200 || numeric.ToOpenTypeWeight() != 350 || recreated != numeric || !descriptor.IsComplete) throw new InvalidOperationException("Reference-compiled conversion differs.");
        if (TypeDescriptor.GetConverter(typeof(FontWeight)).GetType() != typeof(FontWeightConverter)) throw new InvalidOperationException("TypeDescriptor converter discovery differs.");
        _ = NullableNamedCalls();
        return string.Join("|", converter.ConvertTo(null, CultureInfo.InvariantCulture, named, typeof(string)), converter.ConvertTo(null, CultureInfo.InvariantCulture, numeric, typeof(string)), descriptor.MemberInfo!.ToString());
    }

    public static string NullableNamedCalls()
    {
        var converter = new FontWeightConverter();
        ITypeDescriptorContext? td = null;
        CultureInfo? ci = null;
        object? value = null;
        Type? t = null;
        _ = converter.CanConvertFrom(td: td, t: t);
        _ = converter.CanConvertTo(context: td, destinationType: t);
        _ = converter.ConvertFrom(td: td, ci: ci, value: "Bold");
        _ = converter.ConvertTo(context: td, culture: ci, value: value, destinationType: typeof(string));
        return "nullable-named-calls-compiled";
    }
}

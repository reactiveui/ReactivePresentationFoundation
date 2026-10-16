using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Media.Animation;

public static class Calls
{
    public static RepeatBehavior Count(double value) => new(value);
    public static RepeatBehavior Duration(TimeSpan value) => new(value);
    public static RepeatBehavior Forever() => RepeatBehavior.Forever;
    public static RepeatBehavior Default() => default;
    public static bool HasCount(RepeatBehavior value) => value.HasCount;
    public static bool HasDuration(RepeatBehavior value) => value.HasDuration;
    public static double ReadCount(RepeatBehavior value) => value.Count;
    public static TimeSpan ReadDuration(RepeatBehavior value) => value.Duration;
    public static bool Equal(RepeatBehavior left, RepeatBehavior right) => left == right;
    public static bool Unequal(RepeatBehavior left, RepeatBehavior right) => left != right;
    public static bool TypedEqual(RepeatBehavior left, RepeatBehavior right) => left.Equals(right);
    public static bool StaticEqual(RepeatBehavior left, RepeatBehavior right) => RepeatBehavior.Equals(left, right);
    public static bool BoxedEqual(RepeatBehavior left, object? right) => left.Equals(right);
    public static int Hash(RepeatBehavior value) => value.GetHashCode();
    public static string Text(RepeatBehavior value) => value.ToString();
    public static string ProviderText(RepeatBehavior value, IFormatProvider? provider) => value.ToString(provider);
    public static string Formatted(RepeatBehavior value, string? format, IFormatProvider? provider) => ((IFormattable)value).ToString(format, provider);
    public static int ManagedSize() => Unsafe.SizeOf<RepeatBehavior>();
    public static int NativeSize() => Marshal.SizeOf<RepeatBehavior>();
    public static TypeConverter Converter() => new RepeatBehaviorConverter();
    public static TypeConverter DiscoveredConverter() => TypeDescriptor.GetConverter(typeof(RepeatBehavior));
    public static object? ConvertFrom(object? value, CultureInfo? culture = null, ITypeDescriptorContext? context = null) => Converter().ConvertFrom(context, culture, value!);
    public static object? ConvertTo(object? value, Type? destination, CultureInfo? culture = null, ITypeDescriptorContext? context = null) => Converter().ConvertTo(context, culture, value, destination!);
    public static object? InvokeDescriptor(RepeatBehavior value) => ((InstanceDescriptor)ConvertTo(value, typeof(InstanceDescriptor))!).Invoke();
}

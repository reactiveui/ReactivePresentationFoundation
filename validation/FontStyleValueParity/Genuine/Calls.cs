using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;

namespace FontStyleValueParityValidation;

public static class Calls
{
    public static FontStyle[] Values() => [default, new FontStyle(), FontStyles.Normal, FontStyles.Oblique, FontStyles.Italic];
    public static bool Equal(FontStyle left, FontStyle right) => left == right;
    public static bool Unequal(FontStyle left, FontStyle right) => left != right;
    public static bool TypedEqual(FontStyle left, FontStyle right) => left.Equals(obj: right);
    public static bool BoxedEqual(FontStyle left, object? right) => left.Equals(obj: right);
    public static string Text(FontStyle style) => style.ToString();
    public static string Formatted(FontStyle style, string? format, IFormatProvider? provider) => ((IFormattable)style).ToString(format: format, formatProvider: provider);
    public static string Composite(FontStyle style, CultureInfo culture) => string.Format(culture, "[{0:ignored}]", style);
    public static int Hash(FontStyle style) => style.GetHashCode();
    public static int ManagedSize() => Unsafe.SizeOf<FontStyle>();
    public static int NativeSize() => Marshal.SizeOf<FontStyle>();
}

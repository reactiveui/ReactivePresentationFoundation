using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;

namespace FontStretchValueParityValidation;

public static class Calls
{
    public static FontStretch[] NamedValues() => [FontStretches.UltraCondensed, FontStretches.ExtraCondensed, FontStretches.Condensed, FontStretches.SemiCondensed, FontStretches.Normal, FontStretches.SemiExpanded, FontStretches.Expanded, FontStretches.ExtraExpanded, FontStretches.UltraExpanded];
    public static FontStretch[] NormalValues() => [default, new FontStretch(), FontStretches.Normal, FontStretches.Medium];
    public static FontStretch Create(int width) => FontStretch.FromOpenTypeStretch(stretchValue: width);
    public static int Width(FontStretch value) => value.ToOpenTypeStretch();
    public static int Compare(FontStretch left, FontStretch right) => FontStretch.Compare(left: left, right: right);
    public static bool Equal(FontStretch left, FontStretch right) => left == right;
    public static bool Unequal(FontStretch left, FontStretch right) => left != right;
    public static bool Less(FontStretch left, FontStretch right) => left < right;
    public static bool LessOrEqual(FontStretch left, FontStretch right) => left <= right;
    public static bool Greater(FontStretch left, FontStretch right) => left > right;
    public static bool GreaterOrEqual(FontStretch left, FontStretch right) => left >= right;
    public static bool TypedEqual(FontStretch value, FontStretch other) => value.Equals(obj: other);
    public static bool BoxedEqual(FontStretch value, object? other) => value.Equals(obj: other);
    public static int Hash(FontStretch value) => value.GetHashCode();
    public static string Text(FontStretch value) => value.ToString();
    public static string Formatted(FontStretch value, string? format, IFormatProvider? provider) => ((IFormattable)value).ToString(format: format, formatProvider: provider);
    public static string Composite(FontStretch value, CultureInfo culture) => string.Format(culture, "[{0:ignored}]", value);
    public static int ManagedSize() => Unsafe.SizeOf<FontStretch>();
    public static int NativeSize() => Marshal.SizeOf<FontStretch>();
    public static int OffsetStorage(FontStretch value) => Unsafe.As<FontStretch, int>(ref value);
}

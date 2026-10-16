using System.Globalization;
using System.Text.Json;
using System.Windows;
namespace FontWeightValueParity.Genuine;
public static class Calls
{
    public static FontWeight Create(int value) => FontWeight.FromOpenTypeWeight(value);
    public static FontWeight Default() => default;
    public static int OpenType(FontWeight value) => value.ToOpenTypeWeight();
    public static int Hash(FontWeight value) => value.GetHashCode();
    public static string Text(FontWeight value) => value.ToString();
    public static string Format(FontWeight value, string? format, IFormatProvider? provider) => ((IFormattable)value).ToString(format, provider);
    public static bool ObjectEquals(FontWeight value, object? other) => value.Equals(other);
    public static (int comparison, bool equal, bool unequal, bool less, bool lessEqual, bool greater, bool greaterEqual, bool typedEqual) Compare(FontWeight left, FontWeight right) => (FontWeight.Compare(left, right), left == right, left != right, left < right, left <= right, left > right, left >= right, left.Equals(right));
    public static FontWeight[] Standard() => [FontWeights.Thin, FontWeights.ExtraLight, FontWeights.UltraLight, FontWeights.Light, FontWeights.Normal, FontWeights.Regular, FontWeights.Medium, FontWeights.DemiBold, FontWeights.SemiBold, FontWeights.Bold, FontWeights.ExtraBold, FontWeights.UltraBold, FontWeights.Black, FontWeights.Heavy, FontWeights.ExtraBlack, FontWeights.UltraBlack];
    public static string Run()
    {
        var rows = new List<object>();
        foreach (var value in Enumerable.Range(1, 999))
        {
            var weight = Create(value);
            rows.Add(new { value, openType = OpenType(weight), hash = Hash(weight), text = Text(weight), formatted = Format(weight, "X", CultureInfo.InvariantCulture), normalDifference = Compare(weight, Default()).comparison });
        }
        rows.Add(new { standard = Standard().Select(OpenType).ToArray(), defaultWeight = OpenType(Default()) });
        return JsonSerializer.Serialize(rows);
    }
}

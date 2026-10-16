using System.Globalization;
using System.Windows;
using System.Windows.Media;
var provider = new Formatter();
Console.WriteLine(new Point(1.5, 2.5).ToString(provider));
Console.WriteLine(new Vector(1.5, 2.5).ToString(provider));
Console.WriteLine(new Size(1.5, 2.5).ToString(provider));
Console.WriteLine(new Rect(1.5, 2.5, 3.5, 4.5).ToString(provider));
Console.WriteLine(new Matrix(1.5, 0, 0, 1, 2.5, 3.5).ToString(provider));
Console.WriteLine(Size.Empty.ToString(provider));
Console.WriteLine(Rect.Empty.ToString(provider));
Console.WriteLine(Matrix.Identity.ToString(provider));
Console.WriteLine(((IFormattable)new Point(1.5,2.5)).ToString("F1",provider));
var centered = Matrix.Identity; centered.RotateAt(90, 10, 20); Console.WriteLine("centered:" + Bits(centered));
var rotated = Matrix.Identity; rotated.Rotate(90); Console.WriteLine("rotated:" + Bits(rotated));
static string PointText(Point value) => ((IFormattable)value).ToString("R", CultureInfo.InvariantCulture);
static string Bits(Matrix value) => string.Join("|", new[] { value.M11, value.M12, value.M21, value.M22, value.OffsetX, value.OffsetY }.Select(number => number.ToString("R", CultureInfo.InvariantCulture) + ":" + BitConverter.DoubleToInt64Bits(number).ToString("X16", CultureInfo.InvariantCulture)));
Console.WriteLine("explicit-centered-transform:" + PointText(new Matrix(6.123233995736766E-17, 1, -1, 6.123233995736766E-17, 30, 9.999999999999996).Transform(new Point(11, 20))));
Console.WriteLine("large-point-forward:" + PointText(new Matrix(1, 1, 1, 1, 1e16, -1e16).Transform(new Point(1, 1e16))));
Console.WriteLine("large-point-reversed:" + PointText(new Matrix(1, 1, 1, 1, 1e16, -1e16).Transform(new Point(1e16, 1))));
Console.Error.WriteLine(string.Join("\n", provider.Trace));
internal sealed class Formatter : IFormatProvider, ICustomFormatter
{
    public List<string> Trace {get;} = [];
    public object? GetFormat(Type? type)
    {
        Trace.Add("get:" + type?.Name);
        return type == typeof(ICustomFormatter) ? this : type == typeof(NumberFormatInfo) ? CultureInfo.GetCultureInfo("fr-FR").NumberFormat : null;
    }
    public string Format(string? format, object? arg, IFormatProvider? provider)
    {
        Trace.Add("format:" + (format is null ? "<null>" : format) + ":" + arg?.GetType().Name + ":" + arg?.ToString());
        return "<" + ((IFormattable?)arg)?.ToString(format, CultureInfo.InvariantCulture) + ">";
    }
}

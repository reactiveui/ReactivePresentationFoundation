using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Windows.Media;

internal static class Program
{
    private static readonly string[] Header = { "id", "entry", "culture", "currentCulture", "inputJson", "outcome", "a", "r", "g", "b", "scABits", "scRBits", "scGBits", "scBBits", "origin", "formattedJson", "exceptionType", "paramName" };

    private static int Main(string[] args)
    {
        if (Environment.Version != new Version(10, 0, 13))
            throw new InvalidOperationException("This source oracle requires exactly runtime 10.0.13; got " + Environment.Version);
        if (args.Length != 0)
            throw new ArgumentException("Write CSV on stdout with no arguments. Freeze it before candidate execution.");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        var converter = new ColorConverter();
        Write(Header);
        int count = 0;
        foreach (ParseVector vector in Vectors.All())
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(vector.CurrentCulture);
            CultureInfo culture = Vectors.Culture(vector.Culture);
            var cells = Enumerable.Repeat("", Header.Length).ToArray();
            cells[0] = vector.Id;
            cells[1] = vector.Entry;
            cells[2] = vector.Culture;
            cells[3] = vector.CurrentCulture;
            cells[4] = JsonSerializer.Serialize(vector.Text);
            // This is a scope marker, never an invented expected ICC outcome.
            if (vector.Text?.Trim().StartsWith("ContextColor ", StringComparison.OrdinalIgnoreCase) == true)
            {
                cells[5] = "excluded-icc";
            }
            else
            {
                try
                {
                    object result = vector.Entry switch
                    {
                        "static" => ColorConverter.ConvertFromString(vector.Text),
                        "instance" => converter.ConvertFrom(null, culture, vector.Text),
                        "inherited" => ((TypeConverter)converter).ConvertFromString(null, culture, vector.Text),
                        _ => throw new InvalidOperationException("Unknown vector entry " + vector.Entry)
                    };
                    if (result == null)
                        cells[5] = "null";
                    else
                    {
                        Color color = (Color)result;
                        cells[5] = "color";
                        cells[6] = color.A.ToString(CultureInfo.InvariantCulture);
                        cells[7] = color.R.ToString(CultureInfo.InvariantCulture);
                        cells[8] = color.G.ToString(CultureInfo.InvariantCulture);
                        cells[9] = color.B.ToString(CultureInfo.InvariantCulture);
                        cells[10] = Bits(color.ScA);
                        cells[11] = Bits(color.ScR);
                        cells[12] = Bits(color.ScG);
                        cells[13] = Bits(color.ScB);
                        cells[14] = color.isFromScRgb ? "sc" : "byte";
                        cells[15] = JsonSerializer.Serialize(color.ToString(culture));
                    }
                }
                catch (Exception ex)
                {
                    cells[5] = "exception";
                    cells[16] = ex.GetType().FullName;
                    cells[17] = ex is ArgumentException argument ? argument.ParamName ?? "" : "";
                }
            }
            Write(cells);
            count++;
        }
        Console.Error.WriteLine("Source-derived v10.0.13 oracle; runtime=" + Environment.Version + "; rows=" + count + "; no Windows runtime behavior claim.");
        return 0;
    }

    private static string Bits(float value) => float.IsNaN(value) ? "NaN" : BitConverter.SingleToUInt32Bits(value).ToString("X8", CultureInfo.InvariantCulture);
    private static void Write(string[] cells) => Console.WriteLine(string.Join(",", cells.Select(value => "\"" + value.Replace("\"", "\"\"") + "\"")));
}

using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Media.Converters;

public sealed class Contracts
{
    [Test]
    public void ActualCandidateAndOptionalGenuineReplay()
    {
        var rows = Scenarios.Run();
        var records = Environment.GetEnvironmentVariable("ILIST_CONVERTERS_RECORDS") ?? AppContext.BaseDirectory;
        Directory.CreateDirectory(records);
        File.WriteAllText(Path.Combine(records, "candidate-observations.json"), JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
        var genuine = Environment.GetEnvironmentVariable("ILIST_CONVERTERS_GENUINE");
        if (genuine is not null && !rows.SequenceEqual(JsonSerializer.Deserialize<string[]>(File.ReadAllText(genuine))!)) throw new InvalidOperationException("Genuine runtime replay differs.");
        Require(rows.Contains("CharCopyTo=ok:True"));
        foreach (var converter in new BaseIListConverter[] { new BoolIListConverter(), new DoubleIListConverter(), new UShortIListConverter(), new PointIListConverter() })
        {
            Require(converter.CanConvertFrom(typeof(string)) && !converter.CanConvertFrom(typeof(int)));
            Require(converter.CanConvertTo(typeof(string)) && !converter.CanConvertTo(typeof(int)));
            foreach (var invalid in new[] { "1  2", "1 ", "1\t  \t2" })
            {
                try { converter.ConvertFromInvariantString(invalid); throw new InvalidDataException("Expected empty-token error."); }
                catch (InvalidOperationException error) { Require(error.Message.Contains("Empty token", StringComparison.Ordinal)); }
            }
        }
        var characters = new CharIListConverter();
        var text = "\ud800\0 \udfff";
        Require(new string((char[])characters.ConvertFrom(text)!) == text);
        Require((string)characters.ConvertTo(text.ToCharArray(), typeof(int))! == text);
        var booleans = (IList<bool>)new BoolIListConverter().ConvertFromInvariantString("0 -1 2")!;
        Require(booleans.SequenceEqual(new[] { false, true, true }));
        var doubles = (IList<double>)new DoubleIListConverter().ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), "1,5\t2,5")!;
        Require(doubles.SequenceEqual(new[] { 1.5, 2.5 }));
        var points = (IList<Point>)new PointIListConverter().ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), "1.5,2.5 3,4")!;
        Require(points.SequenceEqual(new[] { new Point(1.5, 2.5), new Point(3, 4) }));
        Require((string)new PointIListConverter().ConvertTo(null, CultureInfo.GetCultureInfo("fr-FR"), points, typeof(int))! == "1,5;2,5 3;4");
    }

    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("IList conversion contract failed."); }
}

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Documents;
using System.Xml.Linq;

namespace RichXamlFontWeightParsing.Contracts;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void LoadedActorAndCallerMatchIndependentlyPreboundPathsAndMvids()
    {
        var receiptPath = Environment.GetEnvironmentVariable("RICH_XAML_PRELAUNCH_RECEIPT") ?? throw new InvalidOperationException("Use Evidence to prebind the actor.");
        using var receipt = JsonDocument.Parse(File.ReadAllText(receiptPath));
        var expected = receipt.RootElement.GetProperty("expected");
        var observed = new List<object>();
        foreach (var assembly in new[] { typeof(FlowDocument).Assembly, typeof(FontWeight).Assembly, typeof(DependencyObject).Assembly, typeof(Contracts).Assembly })
        {
            var file = Path.GetFileName(assembly.Location);
            var pinned = expected.GetProperty(file);
            Require(assembly.Location == pinned.GetProperty("path").GetString(), file + " path");
            Require(assembly.ManifestModule.ModuleVersionId == pinned.GetProperty("mvid").GetGuid(), file + " MVID");
            Require(receipt.RootElement.GetProperty("files").GetProperty(assembly.Location).GetString() == pinned.GetProperty("sha256").GetString(), file + " prelaunch hash");
            observed.Add(new { assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, pinnedSha256 = pinned.GetProperty("sha256").GetString() });
        }

        File.WriteAllText(Environment.GetEnvironmentVariable("RICH_XAML_RUNTIME_OBSERVATION")!, JsonSerializer.Serialize(observed, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static readonly (string Name, int Weight)[] Aliases =
    [
        ("Thin", 100), ("ExtraLight", 200), ("UltraLight", 200), ("Light", 300),
        ("Normal", 400), ("Regular", 400), ("Medium", 500), ("DemiBold", 600),
        ("SemiBold", 600), ("Bold", 700), ("ExtraBold", 800), ("UltraBold", 800),
        ("Black", 900), ("Heavy", 900), ("ExtraBlack", 950), ("UltraBlack", 950),
    ];

    [Test]
    public void AllSixteenNamesAndCaseVariantsLoadThroughPublicTextRange()
    {
        foreach (var (name, weight) in Aliases)
        foreach (var text in new[] { name, name.ToLowerInvariant(), name.ToUpperInvariant() })
        {
            var document = Read(text);
            Require(Weight(document) == weight, text);
            Require(new TextRange(document.ContentStart, document.ContentEnd).Text == "x\r\n", text);
        }
    }

    [Test]
    public void All999NumericValuesLoadAndActuallySerializeThenParse()
    {
        foreach (var number in Enumerable.Range(1, 999))
        {
            var text = number.ToString(CultureInfo.InvariantCulture);
            var parsed = Read(text);
            Require(Weight(parsed) == number, text);
            var serialized = Save(parsed);
            var attribute = XDocument.Parse(serialized).Descendants().First(node => node.Name.LocalName == "Run").Attribute("FontWeight");
            Require(attribute?.Value == FontWeight.FromOpenTypeWeight(number).ToString(), text);
            Require(Weight(ReadXml(serialized)) == number, text);

            var source = new FlowDocument(new Paragraph(new Run("x") { FontWeight = FontWeight.FromOpenTypeWeight(number) }));
            Require(Weight(ReadXml(Save(source))) == number, $"programmatic {text}");
        }
    }

    [Test]
    public void DefaultAndAliasesRoundTripWithCanonicalSerializerNames()
    {
        Require(Weight(ReadXml(Save(new FlowDocument(new Paragraph(new Run("x")))))) == 400, "default");
        foreach (var (name, weight) in Aliases)
        {
            var serialized = Save(Read(name));
            var canonical = FontWeight.FromOpenTypeWeight(weight).ToString();
            Require(serialized.Contains($"FontWeight=\"{canonical}\"", StringComparison.Ordinal), name);
            Require(Weight(ReadXml(serialized)) == weight, name);
        }
    }

    [Test]
    public void HtmlNumericCssWeightsPassThroughCanonicalRichXamlAndRoundTrip()
    {
        foreach (var number in new[] { 200, 800, 950 })
        {
            var document = new FlowDocument();
            var html = $"<html><body><p><span style=\"font-weight:{number}\">x</span></p></body></html>";
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(html));
            new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.Html);
            Require(Weight(document) == number, html);
            Require(new TextRange(document.ContentStart, document.ContentEnd).Text == "x\r\n", html);
            Require(Weight(ReadXml(Save(document))) == number, html + " XAML roundtrip");
        }
    }

    [Test]
    public void InvariantNumericParsingIgnoresCustomDefaultCultureSigns()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUiCulture = CultureInfo.CurrentUICulture;
        var previousDefault = CultureInfo.DefaultThreadCurrentCulture;
        var previousDefaultUi = CultureInfo.DefaultThreadCurrentUICulture;
        try
        {
            var custom = (CultureInfo)CultureInfo.GetCultureInfo("ar-SA").Clone();
            custom.NumberFormat.PositiveSign = "positive";
            custom.NumberFormat.NegativeSign = "negative";
            CultureInfo.DefaultThreadCurrentCulture = custom;
            CultureInfo.DefaultThreadCurrentUICulture = custom;
            CultureInfo.CurrentCulture = custom;
            CultureInfo.CurrentUICulture = custom;
            foreach (var value in new[] { "+451", " 451 ", "\t451\n", "000451" })
            {
                Require(Weight(Read(value)) == 451, value);
            }

            Require(Weight(ReadXml(Save(Read("451")))) == 451, "custom culture roundtrip");
            Expect<FormatException>("positive451");
            Expect<FormatException>("negative451");
            Expect<ArgumentOutOfRangeException>("-451");
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
            CultureInfo.DefaultThreadCurrentCulture = previousDefault;
            CultureInfo.DefaultThreadCurrentUICulture = previousDefaultUi;
        }
    }

    [Test]
    public void InvalidTokensAndOutOfRangeValuesKeepExactExceptionContractsAndDocument()
    {
        foreach (var text in new[] { "", " ", "unknown", "Extra Light", " ExtraLight", "ExtraLight ", "Normal Bold", "1.5", "1,000", "2147483648", "-2147483649", "NaN" })
        {
            Expect<FormatException>(text);
        }

        foreach (var text in new[] { "0", "-1", "1000", "2147483647", "-2147483648" })
        {
            var failure = Expect<ArgumentOutOfRangeException>(text);
            Require(failure.ParamName == "weightValue", text);
            Require(Equals(failure.ActualValue, int.Parse(text, CultureInfo.InvariantCulture)), text);
        }
    }

    [Test]
    public void RootParagraphAndRunFontWeightsUseCanonicalPropertyOwnerAndInheritance()
    {
        Require(TextElement.FontWeightProperty.PropertyType == typeof(FontWeight), "property type");
        Require(TextElement.FontWeightProperty.OwnerType == typeof(TextElement), "property owner");
        foreach (var xml in new[]
        {
            "<FlowDocument FontWeight=\"UltraBlack\"><Paragraph><Run>x</Run></Paragraph></FlowDocument>",
            "<FlowDocument><Paragraph FontWeight=\"UltraBold\"><Run>x</Run></Paragraph></FlowDocument>",
            "<FlowDocument FontWeight=\"ExtraBlack\"><Paragraph FontWeight=\"ExtraBold\"><Run FontWeight=\"ExtraLight\">x</Run></Paragraph></FlowDocument>",
        })
        {
            var expected = xml.Contains("ExtraLight", StringComparison.Ordinal) ? 200 : xml.Contains("UltraBold", StringComparison.Ordinal) ? 800 : 950;
            Require(Weight(ReadXml(xml)) == expected, xml);
        }
    }

    private static FlowDocument Read(string weight) => ReadXml(new XElement("FlowDocument", new XElement("Paragraph", new XElement("Run", new XAttribute("FontWeight", weight), "x"))).ToString());

    private static FlowDocument ReadXml(string xml)
    {
        var document = new FlowDocument();
        using var stream = new MemoryStream(XmlBytes(xml));
        new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.Xaml);
        return document;
    }

    private static string Save(FlowDocument document)
    {
        using var stream = new MemoryStream();
        new TextRange(document.ContentStart, document.ContentEnd).Save(stream, DataFormats.Xaml);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static byte[] XmlBytes(string xml)
    {
        var root = XElement.Parse(xml);
        foreach (var node in root.DescendantsAndSelf())
        {
            if (node.Name.NamespaceName.Length == 0)
            {
                node.Name = XName.Get(node.Name.LocalName, "http://schemas.microsoft.com/winfx/2006/xaml/presentation");
            }
        }

        return Encoding.UTF8.GetBytes(root.ToString(SaveOptions.DisableFormatting));
    }

    private static int Weight(FlowDocument document) => ((FontWeight)new TextRange(document.ContentStart, document.ContentStart.GetPositionAtOffset(1)!).GetPropertyValue(TextElement.FontWeightProperty)!).ToOpenTypeWeight();

    private static T Expect<T>(string value) where T : Exception
    {
        var document = new FlowDocument(new Paragraph(new Run("unchanged")));
        var xml = new XElement("FlowDocument", new XElement("Paragraph", new XElement("Run", new XAttribute("FontWeight", value), "x"))).ToString();
        using var stream = new MemoryStream(XmlBytes(xml));
        try
        {
            new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.Xaml);
        }
        catch (T exception) when (exception.GetType() == typeof(T))
        {
            Require(new TextRange(document.ContentStart, document.ContentEnd).Text == "unchanged\r\n", value);
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}: {value}");
    }

    private static void Require(bool condition, string detail)
    {
        if (!condition)
        {
            throw new InvalidOperationException(detail);
        }
    }
}

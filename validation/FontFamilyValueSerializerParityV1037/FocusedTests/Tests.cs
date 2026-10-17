using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Media;

public sealed class Tests
{
    [Test]
    public void PublicStringContractAndGenuineReferenceCaller()
    {
        var rows = Scenarios.Run();
        foreach (var culture in new[] { "", "en-US", "fr-FR", "tr-TR", "ja-JP" })
        {
            Require(culture + ":null:canfrom=True");
            Require(culture + ":null:ctor=!System.ArgumentNullException:familyName:", true);
            Require(culture + ":null:from=!System.NotSupportedException:", true);
            Require(culture + ":\"\":from=!System.NotSupportedException:", true);
            Require(culture + ":\"\":canto=False");
            Require(culture + ":\"\":to=");
            Require(culture + ":\" \":from= ");
        }
        Require("discovery=True");
        Require("value:null:canto=False");
        Require("value:String:canto=False");
        Require("value:DerivedFamily:canto=True");
        Require("value:DerivedFamily:to=Derived");
        Require("value:null:to=!System.NotSupportedException:", true);
        Require("value:String:to=!System.NotSupportedException:", true);
        Require("context:canfrom=True");
        Require("context:from=Arial");
        Require("context:canto=True");
        Require("context:to=Arial");
        Require("base:type-references=0");
        var serializer = new FontFamilyValueSerializer();
        foreach (var source in new[] { "\t\r\n", "  Arial  ", "A,,B", "日本語 字体", "İıßé😀", "./fonts/#Family%20Name", "#", "\0" })
        {
            var family = (FontFamily)serializer.ConvertFromString(source, null!);
            if (family.Source != source || serializer.ConvertToString(family, null!) != source || !serializer.CanConvertToString(family, null!))
            {
                throw new InvalidOperationException("String source was altered");
            }
        }
        var genuinePath = Environment.GetEnvironmentVariable("FONT_FAMILY_SERIALIZER_GENUINE");
        if (genuinePath is not null)
        {
            var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(genuinePath))!;
            if (!rows.SequenceEqual(expected)) throw new InvalidOperationException("Genuine observations differ:\n" + string.Join('\n', rows.Except(expected).Select(x => "candidate: " + x).Concat(expected.Except(rows).Select(x => "genuine: " + x))));
        }
        var output = Environment.GetEnvironmentVariable("FONT_FAMILY_SERIALIZER_RECORDS");
        if (output is not null)
        {
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "candidate-observations.json"), JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
        }

        void Require(string expected, bool prefix = false)
        {
            if (!rows.Any(x => prefix ? x.StartsWith(expected, StringComparison.Ordinal) : x == expected)) throw new InvalidOperationException("Missing behavior: " + expected);
        }
    }

    [Test]
    public void DefensiveNullSourceBranchWithExplicitlyUninitializedFoundationObject()
    {
        // Foundation has no public anonymous-family constructor. This bypasses its
        // invariant solely to cover the serializer's defensive null-Source branch;
        // it is not a genuine-WPF observation or an anonymous-font implementation.
        var family = (FontFamily)RuntimeHelpers.GetUninitializedObject(typeof(FontFamily));
        var serializer = new FontFamilyValueSerializer();
        if (serializer.CanConvertToString(family, null!)) throw new InvalidOperationException("Null Source is serializable");
        try { serializer.ConvertToString(family, null!); }
        catch (NotSupportedException) { return; }
        throw new InvalidOperationException("Null Source must fail");
    }
}

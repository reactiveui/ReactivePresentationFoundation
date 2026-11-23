// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Text;
using System.Windows.Markup;

namespace RPF.Media.Tests;

/// <summary>Checks the reader of composite font files against the rules of the WPF composite font parser.</summary>
public sealed class CompositeFontParserTests
{
    /// <summary>The XML namespace of composite font elements.</summary>
    private const string CompositeNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/composite-font";

    /// <summary>The XML namespace of the key attribute.</summary>
    private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The CLR namespace prefix that makes string elements.</summary>
    private const string SystemNamespace = "clr-namespace:System;assembly=mscorlib";

    /// <summary>The fixture content of a font with one name and one map.</summary>
    private const string NamesAndMaps =
        "<FontFamily.FamilyNames><s:String x:Key=\"en-US\">N</s:String></FontFamily.FamilyNames><FontFamily.FamilyMaps><FontFamilyMap Target=\"A\" /></FontFamily.FamilyMaps>";

    /// <summary>The family names property element with one English name.</summary>
    private const string NamesOnly = "<FontFamily.FamilyNames><s:String x:Key=\"en-US\">N</s:String></FontFamily.FamilyNames>";

    /// <summary>The start of a family maps property element with one family map element.</summary>
    private const string MapOpen = "<FontFamily.FamilyMaps><FontFamilyMap ";

    /// <summary>The end of a family map element and its family maps property element.</summary>
    private const string MapClose = "/></FontFamily.FamilyMaps>";

    /// <summary>The baseline of the family collection fixture in em units.</summary>
    private const double NewerBaseline = 0.5;

    /// <summary>The code point of the Latin capital letter A.</summary>
    private const int LatinA = 0x41;

    /// <summary>The baseline of the fixture in em units.</summary>
    private const double FixtureBaseline = 0.8;

    /// <summary>The line spacing of the fixture in em units.</summary>
    private const double FixtureLineSpacing = 1.25;

    /// <summary>The scale of the fixture family map.</summary>
    private const double FixtureScale = 1.1;

    /// <summary>The number of family names of the fixture.</summary>
    private const int FixtureNames = 2;

    /// <summary>The caps height of the fixture typeface in em units.</summary>
    private const double FixtureCapsHeight = 0.7;

    /// <summary>The weight of the bold fixture typeface.</summary>
    private const int BoldWeight = 700;

    /// <summary>Names, metrics, typefaces and family maps are read with their values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsNamesMetricsTypefacesAndMaps()
    {
        var info = Parse(Document(
            """Baseline="0.8" LineSpacing="1.25" """,
            """
            <FontFamily.FamilyNames>
              <s:String x:Key="en-US">Fixture Family</s:String>
              <s:String x:Key="fr-FR">Famille</s:String>
            </FontFamily.FamilyNames>
            <FontFamily.FamilyTypefaces>
              <FamilyTypeface Style="Italic" Weight="Bold" Stretch="Condensed" CapsHeight="0.7" XHeight="0.4" UnderlinePosition="-0.1" UnderlineThickness="0.05"
                              StrikethroughPosition="0.3" StrikethroughThickness="0.06" DeviceFontName="Device" />
            </FontFamily.FamilyTypefaces>
            <FontFamily.FamilyMaps>
              <FontFamilyMap Unicode="0041-005A" Target="Alpha, Beta" Scale="1.1" Language="fr-FR" />
              <FontFamilyMap Target="Gamma" />
            </FontFamily.FamilyMaps>
            """));

        await Assert.That(info.Baseline).IsEqualTo(FixtureBaseline);
        await Assert.That(info.LineSpacing).IsEqualTo(FixtureLineSpacing);
        await Assert.That(info.FamilyNames.Count).IsEqualTo(FixtureNames);
        await Assert.That(info.FamilyNames[XmlLanguage.GetLanguage("en-US")]).IsEqualTo("Fixture Family");
        await Assert.That(info.PrimaryName).IsEqualTo("Fixture Family");
        await Assert.That(info.Typefaces.Count).IsEqualTo(1);
        await Assert.That(info.Typefaces[0].Style).IsEqualTo(FontStyles.Italic);
        await Assert.That(info.Typefaces[0].Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(info.Typefaces[0].Stretch).IsEqualTo(FontStretches.Condensed);
        await Assert.That(info.Typefaces[0].CapsHeight).IsEqualTo(FixtureCapsHeight);
        await Assert.That(info.Typefaces[0].DeviceFontName).IsEqualTo("Device");
        await Assert.That(info.Maps.Count).IsEqualTo(FixtureNames);
        await Assert.That(info.Maps[0].Target).IsEqualTo("Alpha, Beta");
        await Assert.That(info.Maps[0].Scale).IsEqualTo(FixtureScale);
        await Assert.That(info.Maps[0].Language).IsEqualTo(XmlLanguage.GetLanguage("fr-FR"));
        await Assert.That(info.Maps[1].Scale).IsEqualTo(1);
        await Assert.That(info.Maps[0].InRange('M')).IsTrue();
        await Assert.That(info.Maps[0].InRange('a')).IsFalse();
    }

    /// <summary>Device font character metrics of a typeface are read into its dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsDeviceFontCharacterMetrics()
    {
        var info = Parse(Document(
            string.Empty,
            """
            <FontFamily.FamilyNames><s:String x:Key="en-US">M</s:String></FontFamily.FamilyNames>
            <FontFamily.FamilyTypefaces>
              <FamilyTypeface Weight="Normal">
                <FamilyTypeface.DeviceFontCharacterMetrics>
                  <CharacterMetrics x:Key="41" Metrics="0.1,0.2,0.3,0.4,0.5,0.6,0.7" />
                </FamilyTypeface.DeviceFontCharacterMetrics>
              </FamilyTypeface>
            </FontFamily.FamilyTypefaces>
            <FontFamily.FamilyMaps><FontFamilyMap Target="A" /></FontFamily.FamilyMaps>
            """));

        await Assert.That(info.Typefaces[0].DeviceFontCharacterMetrics.ContainsKey(LatinA)).IsTrue();
    }

    /// <summary>An element of a family collection whose operating system is known is chosen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectsTheFamilyOfAFamilyCollection()
    {
        const string xml = $"""
            <FontFamilyCollection xmlns="{CompositeNamespace}" xmlns:x="{XamlNamespace}" xmlns:s="{SystemNamespace}">
              <FontFamily OS="Windows10" Baseline="0.5" LineSpacing="1.5">
                <FontFamily.FamilyNames><s:String x:Key="en-US">Newer</s:String></FontFamily.FamilyNames>
                <FontFamily.FamilyMaps><FontFamilyMap Target="A" /></FontFamily.FamilyMaps>
              </FontFamily>
            </FontFamilyCollection>
            """;

        var info = Parse(xml);

        await Assert.That(info.PrimaryName).IsEqualTo("Newer");
        await Assert.That(info.Baseline).IsEqualTo(NewerBaseline);
    }

    /// <summary>A Mapping processing instruction that maps a namespace to System makes its elements family names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptsAMappingInstructionForTheSystemNamespace()
    {
        const string xml = $$"""
            <?Mapping XmlNamespace="urn:strings" ClrNamespace="System" Assembly="mscorlib" ?>
            <FontFamily xmlns="{{CompositeNamespace}}" xmlns:x="{{XamlNamespace}}" xmlns:q="urn:strings">
              <FontFamily.FamilyNames><q:String x:Key="en-US">Mapped</q:String></FontFamily.FamilyNames>
              <FontFamily.FamilyMaps><FontFamilyMap Target="{}{Braced}" /></FontFamily.FamilyMaps>
            </FontFamily>
            """;

        var info = Parse(xml);

        await Assert.That(info.PrimaryName).IsEqualTo("Mapped");
        await Assert.That(info.Maps[0].Target).IsEqualTo("{Braced}");
    }

    /// <summary>Attributes of a namespace declared ignorable are skipped, others are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkipsIgnorableNamespacesOnly()
    {
        const string accepted = $"""
            <FontFamily xmlns="{CompositeNamespace}" xmlns:x="{XamlNamespace}" xmlns:s="{SystemNamespace}"
                        xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006" xmlns:o="urn:other" mc:Ignorable="o" o:Flag="1">
              <FontFamily.FamilyNames><s:String x:Key="en-US">Ok</s:String></FontFamily.FamilyNames>
              <FontFamily.FamilyMaps><FontFamilyMap Target="A" /></FontFamily.FamilyMaps>
            </FontFamily>
            """;
        var rejected = accepted.Replace("mc:Ignorable=\"o\"", string.Empty, StringComparison.Ordinal);

        await Assert.That(Parse(accepted).PrimaryName).IsEqualTo("Ok");
        await Assert.That(() => Parse(rejected)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Documents that are not composite fonts, are incomplete or have invalid values fail with a file format exception.</summary>
    /// <param name="attributes">The attributes of the font family element.</param>
    /// <param name="content">The content of the font family element.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("", "")]
    [Arguments("", "<FontFamily.FamilyMaps><FontFamilyMap Target=\"A\" /></FontFamily.FamilyMaps>")]
    [Arguments("", "<FontFamily.FamilyNames><s:String x:Key=\"en-US\">N</s:String></FontFamily.FamilyNames>")]
    [Arguments("Unknown=\"1\"", NamesAndMaps)]
    [Arguments("Baseline=\"abc\"", NamesAndMaps)]
    [Arguments("Baseline=\"NaN\"", NamesAndMaps)]
    [Arguments("Baseline=\"-1\"", NamesAndMaps)]
    [Arguments("LineSpacing=\"0\"", NamesAndMaps)]
    [Arguments("", "<FontFamily.Surprise />")]
    [Arguments("", $"<FontFamily.FamilyNames><s:String>N</s:String></FontFamily.FamilyNames>{MapOpen}Target=\"A\" {MapClose}")]
    [Arguments("", $"<FontFamily.FamilyNames><s:String x:Key=\"en-US\"></s:String></FontFamily.FamilyNames>{MapOpen}Target=\"A\" {MapClose}")]
    [Arguments("", $"{NamesOnly}{MapOpen}{MapClose}")]
    [Arguments("", $"{NamesOnly}{MapOpen}Target=\"A\" Scale=\"0\" {MapClose}")]
    [Arguments("", $"{NamesOnly}{MapOpen}Target=\"A\" Unicode=\"zz\" {MapClose}")]
    [Arguments("", $"{NamesOnly}{MapOpen}Target=\"A\" Bogus=\"1\" {MapClose}")]
    [Arguments("", $"{NamesOnly}<FontFamily.FamilyTypefaces><FamilyTypeface Weight=\"Heavyish\" /></FontFamily.FamilyTypefaces>{MapOpen}Target=\"A\" {MapClose}")]
    [Arguments("", $"{NamesOnly}<FontFamily.FamilyTypefaces><FamilyTypeface /><FamilyTypeface /></FontFamily.FamilyTypefaces>{MapOpen}Target=\"A\" {MapClose}")]
    public async Task RejectsInvalidDocuments(string attributes, string content)
    {
        await Assert.That(() => Parse(Document(attributes, content))).ThrowsExactly<FileFormatException>();
    }

    /// <summary>A document that is not well formed XML fails with a file format exception that wraps the XML error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsDocumentsThatAreNotWellFormed()
    {
        var exception = await Assert.That(static () => Parse("<FontFamily")).ThrowsExactly<FileFormatException>();

        await Assert.That(exception!.InnerException).IsNotNull();
        await Assert.That(static () => Parse($"<Other xmlns=\"{CompositeNamespace}\" />")).ThrowsExactly<FileFormatException>();
        await Assert.That(static () => Parse("<!DOCTYPE d [<!ENTITY e \"x\">]><d />")).ThrowsExactly<FileFormatException>();
    }

    /// <summary>The baseline and line spacing bound at one hundred times the em.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClampsMetricsToTheGreatestMultiplier()
    {
        var info = Parse(Document("""Baseline="1000" LineSpacing="500" """, NamesAndMaps));

        await Assert.That(info.Baseline).IsEqualTo(CompositeFontInfo.GreatestMultiplierOfEm);
        await Assert.That(info.LineSpacing).IsEqualTo(CompositeFontInfo.GreatestMultiplierOfEm);
    }

    /// <summary>The names, maps and typefaces of a file become a composite font that matches by any family name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuildsACompositeFontFromAFile()
    {
        var info = Parse(Document(
            """Baseline="0.8" LineSpacing="1.25" """,
            """
            <FontFamily.FamilyNames>
              <s:String x:Key="en-US">Built</s:String>
              <s:String x:Key="de-DE">Gebaut</s:String>
            </FontFamily.FamilyNames>
            <FontFamily.FamilyTypefaces><FamilyTypeface Weight="Bold" CapsHeight="0.7" /></FontFamily.FamilyTypefaces>
            <FontFamily.FamilyMaps>
              <FontFamilyMap Unicode="0041-005A" Target="Upper" Language="en" />
              <FontFamilyMap Target="Other" />
            </FontFamily.FamilyMaps>
            """));

        var font = SystemCompositeFont.FromFile(info);

        await Assert.That(font.IsFromFile).IsTrue();
        await Assert.That(font.Name).IsEqualTo("Built");
        await Assert.That(font.HasName("gebaut")).IsTrue();
        await Assert.That(font.HasName("Missing")).IsFalse();
        await Assert.That(font.Baseline).IsEqualTo(FixtureBaseline);
        await Assert.That(font.LineSpacing).IsEqualTo(FixtureLineSpacing);
        await Assert.That(font.FindMap('B', "en-US")!.Target).IsEqualTo("Upper");
        await Assert.That(font.FindMap('B', "fr")!.Target).IsEqualTo("Other");
        await Assert.That(font.FindMap('b', "en")!.Target).IsEqualTo("Other");
        await Assert.That(font.FindTypeface(FontStyles.Normal, FontWeights.Normal, FontStretches.Normal)!.Weight.ToOpenTypeWeight()).IsEqualTo(BoldWeight);
    }

    /// <summary>Wraps content in a font family element of the composite font vocabulary.</summary>
    /// <param name="attributes">The attributes of the font family element.</param>
    /// <param name="content">The content.</param>
    /// <returns>The document.</returns>
    private static string Document(string attributes, string content) =>
        $"""<FontFamily xmlns="{CompositeNamespace}" xmlns:x="{XamlNamespace}" xmlns:s="{SystemNamespace}" {attributes}>{content}</FontFamily>""";

    /// <summary>Parses a document.</summary>
    /// <param name="xml">The document.</param>
    /// <returns>The parsed font.</returns>
    private static CompositeFontInfo Parse(string xml) => CompositeFontParser.Load(new MemoryStream(Encoding.UTF8.GetBytes(xml)), null);
}

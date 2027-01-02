// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks CFF1 PaintType and StrokeWidth through public glyph metrics and outlines.</summary>
public sealed class GlyphTypefaceCffPaintContractTests
{
    /// <summary>The TTC version that includes a DSIG header.</summary>
    private const int CollectionVersionTwo = 2;

    /// <summary>Pairs representative DICT entries with standalone OpenType and both TTC versions.</summary>
    /// <returns>The font container version, case description, and CFF DICT bytes.</returns>
    public static IEnumerable<(int CollectionVersion, string Description, string Dictionary)> PaintMetadataCases()
    {
        (string Description, string Dictionary)[] entries =
        [
            ("explicit zero values", "8B0C058B0C08"),
            ("PaintType 2 alone", "8D0C05"),
            ("StrokeWidth 1 alone", "8C0C08"),
            ("PaintType 2 and StrokeWidth 50", "8D0C05BD0C08"),
            ("PaintType 3 and StrokeWidth -50", "8E0C05590C08"),
            ("PaintType -1 and StrokeWidth 12.25", "8A0C051E12A25F0C08"),
            ("real PaintType 2.5 and real StrokeWidth -0.5", "1E2A5F0C051EE0A5FF0C08"),
            ("signed 32-bit PaintType minimum and StrokeWidth maximum", "1D800000000C051D7FFFFFFF0C08"),
            ("signed 16-bit PaintType 2 and compact StrokeWidth 108", "1C00020C05F7000C08"),
            ("compact PaintType -108 and signed 16-bit StrokeWidth -2", "FB000C051CFFFE0C08"),
            ("PaintType 0 then 2, with StrokeWidth 50", "8B0C05BD0C088D0C05"),
            ("PaintType 2 then 0, with StrokeWidth 50", "8D0C05BD0C088B0C05"),
            ("StrokeWidth 0 then 50, with PaintType 2", "8B0C088D0C05BD0C08"),
            ("StrokeWidth 50 then 0, with PaintType 2", "BD0C088D0C058B0C08"),
        ];
        foreach (var collectionVersion in (int[])[0, 1, CollectionVersionTwo])
        {
            foreach (var (description, dictionary) in entries)
            {
                yield return (collectionVersion, description, dictionary);
            }
        }
    }

    /// <summary>Encoded paint metadata yields the same public glyph data as omitted metadata.</summary>
    /// <param name="collectionVersion">The TTC version or zero for a standalone OTF.</param>
    /// <param name="description">The meaning of the encoded DICT entries.</param>
    /// <param name="dictionary">The encoded Top DICT entries in hexadecimal.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(PaintMetadataCases))]
    public async Task PaintMetadataPreservesGlyphMetricsAndOutlines(int collectionVersion, string description, string dictionary)
    {
        const double fractionalEm = 17.5;
        const double fractionalHintingEm = 13;
        const ushort standaloneGlyph = 1;
        const ushort collectionGlyph = 2;
        var control = LoadFace(collectionVersion, []);
        var candidate = LoadFace(collectionVersion, Convert.FromHexString(dictionary));
        var selectedGlyph = collectionVersion == 0 ? standaloneGlyph : collectionGlyph;
        (double Em, double HintingEm)[] sizes = [(UnitsPerEm, 0), (fractionalEm, fractionalHintingEm)];

        using (Assert.Multiple())
        {
            await Assert.That(control.GetGlyphOutline(selectedGlyph, UnitsPerEm, 0).Bounds.IsEmpty).IsFalse();
            await Assert.That(candidate.GlyphCount).IsEqualTo(GlyphCount);
            await Assert.That(candidate.CharacterToGlyphMap['A']).IsEqualTo(selectedGlyph);
            for (ushort glyph = 0; glyph < GlyphCount; glyph++)
            {
                await Assert.That(Metrics(candidate, glyph)).IsEqualTo(Metrics(control, glyph)).Because($"{description}, glyph {glyph}");
                foreach (var (em, hintingEm) in sizes)
                {
                    var actual = candidate.GetGlyphOutline(glyph, em, hintingEm);
                    var expected = control.GetGlyphOutline(glyph, em, hintingEm);
                    await Assert.That(actual.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expected.ToString(CultureInfo.InvariantCulture))
                        .Because($"{description}, glyph {glyph} at {em}/{hintingEm}");
                    await Assert.That(actual.Bounds).IsEqualTo(expected.Bounds).Because($"{description}, glyph {glyph} at {em}/{hintingEm}");
                }
            }
        }
    }

    /// <summary>Loads the CFF face in either the standalone or mixed collection fixture.</summary>
    /// <param name="collectionVersion">The TTC version or zero for a standalone OTF.</param>
    /// <param name="topDictionary">The additional Top DICT entries.</param>
    /// <returns>The initialized glyph face.</returns>
    private static GlyphTypeface LoadFace(int collectionVersion, byte[] topDictionary)
    {
        if (collectionVersion == 0)
        {
            return GlyphTypefaceCffContractTests.CreateFace(CreateCff(GlyphTypefaceCffContractTests.MixedOutline(), topDictionary: topDictionary));
        }

        var fixture = GlyphTypefaceCffCollectionContractTests.CreateSource(collectionVersion == CollectionVersionTwo, mixed: true, secondFaceTopDictionary: topDictionary);
        return new(new Uri($"{fixture.Uri.AbsoluteUri}#1"));
    }

    /// <summary>Collects all seven public per-glyph metrics.</summary>
    /// <param name="face">The initialized glyph face.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <returns>The advances, side bearings, and baseline-to-bottom distance.</returns>
    private static (double AdvanceWidth, double AdvanceHeight, double Left, double Right, double Top, double Bottom, double BaselineToBottom) Metrics(GlyphTypeface face, ushort glyph) =>
        (face.AdvanceWidths[glyph], face.AdvanceHeights[glyph], face.LeftSideBearings[glyph], face.RightSideBearings[glyph],
            face.TopSideBearings[glyph], face.BottomSideBearings[glyph], face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]);
}

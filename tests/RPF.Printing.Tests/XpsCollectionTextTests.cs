// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Xml.Linq;
using RPF.FontOracle;

namespace RPF.Printing.Tests;

/// <summary>Tests that text shaped with a face of a font collection is written as glyphs of that face and not as outlines.</summary>
[NotInParallel]
public sealed class XpsCollectionTextTests
{
    /// <summary>The width of the test pages.</summary>
    private const double PageWidth = 400;

    /// <summary>The height of the test pages.</summary>
    private const double PageHeight = 300;

    /// <summary>The font size of the test text.</summary>
    private const double FontSize = 20;

    /// <summary>The face of the collection the shaped runs name.</summary>
    private const int SecondFace = 1;

    /// <summary>The name of the glyphs element.</summary>
    private const string GlyphsElement = "Glyphs";

    /// <summary>A shaped run of the second face of a collection is written as a glyphs element whose font URI names that face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextOfASecondCollectionFaceIsWrittenAsGlyphsOfThatFace()
    {
        var glyphs = await WriteText(SecondFace);

        await Assert.That(glyphs.Count).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.Attribute(glyphs[0], "UnicodeString")).IsEqualTo("A");
        await Assert.That(XpsSavedPackage.Attribute(glyphs[0], "FontUri")).EndsWith("#1");
    }

    /// <summary>A shaped run of the first face of a collection is written without a face fragment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextOfTheFirstCollectionFaceIsWrittenWithoutAFaceFragment()
    {
        var glyphs = await WriteText(0);

        await Assert.That(glyphs.Count).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.Attribute(glyphs[0], "FontUri")!.Contains('#', StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Writes the letter A shaped with a face of a two-face collection.</summary>
    /// <param name="faceIndex">The face the shaped run names.</param>
    /// <returns>The glyphs elements of the page.</returns>
    private static async Task<List<XElement>> WriteText(int faceIndex)
    {
        var directory = Directory.CreateTempSubdirectory("rpf-xps-collection-");
        var previous = TextServices.Measurer;
        try
        {
            var path = Path.Combine(directory.FullName, "pair.ttc");
            await File.WriteAllBytesAsync(path, ControlledTrueTypeFont.CreateCollection(false, Guid.NewGuid().ToString("N")));
            var face = new GlyphTypeface(new Uri(faceIndex == 0 ? path : $"{new Uri(path).AbsoluteUri}#{faceIndex}"));
            TextServices.Measurer = new XpsGlyphTextMeasurer(face, path) { FaceIndex = faceIndex };
            var page = new FixedPage { Width = PageWidth, Height = PageHeight };
            _ = page.Children.Add(new TextBlock { Text = "A", FontSize = FontSize, Foreground = Brushes.Black });
            await using var stream = new MemoryStream();
            XpsSavedPackage.Save(stream, page);
            return [.. XpsSavedPackage.ReadPage(stream, 0, 0).Descendants(XpsSavedPackage.Xps + GlyphsElement)];
        }
        finally
        {
            TextServices.Measurer = previous;
            directory.Delete(true);
        }
    }
}

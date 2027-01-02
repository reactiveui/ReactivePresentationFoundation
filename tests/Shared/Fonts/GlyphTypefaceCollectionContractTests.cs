// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks face selection and source identity in TrueType font collections.</summary>
public sealed class GlyphTypefaceCollectionContractTests
{
    /// <summary>Uses the selected face's tables and the collection's shared table offsets.</summary>
    /// <param name="extension">The collection filename extension.</param>
    /// <param name="version2">Whether the TTC header is version two.</param>
    /// <param name="fragment">The face-selection fragment.</param>
    /// <param name="faceIndex">The selected face index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(".ttc", false, "", 0)]
    [Arguments(".ttc", true, "#", 0)]
    [Arguments(".ttc", false, "#0", 0)]
    [Arguments(".ttc", false, "#1", 1)]
    [Arguments(".ttc", true, "#001", 1)]
    [Arguments(".otf", true, "#1", 1)]
    public async Task CollectionFragmentSelectsFaceTables(string extension, bool version2, string fragment, int faceIndex)
    {
        const ushort polygonGlyph = 1;
        const ushort curveGlyph = 2;
        const double em = ControlledTrueTypeFont.UnitsPerEm;
        const double designScale = 1 / em;
        const int firstAdvanceWidth = 600;
        const int secondAdvanceWidth = 700;
        const int firstAdvanceHeight = 1000;
        const int secondAdvanceHeight = 1200;
        const int firstTopBearing = 100;
        const int secondTopBearing = 75;
        const int outlineLeft = 120;
        const int firstOutlineTop = -600;
        const int secondOutlineTop = -800;
        const int outlineWidth = 400;
        const int outlineHeight = 600;
        var fixture = CreateSource(version2, extension);
        var source = new Uri($"{fixture.Uri.AbsoluteUri}{fragment}");
        var face = new GlyphTypeface(source);
        var firstFace = faceIndex == 0;

        await Assert.That(ReferenceEquals(face.FontUri, source)).IsTrue();
        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(firstFace ? polygonGlyph : curveGlyph);
        await Assert.That(face.AdvanceWidths[polygonGlyph]).IsEqualTo((firstFace ? firstAdvanceWidth : secondAdvanceWidth) / em);
        await Assert.That(face.AdvanceHeights[polygonGlyph]).IsEqualTo((firstFace ? firstAdvanceHeight : secondAdvanceHeight) * designScale);
        await Assert.That(face.TopSideBearings[polygonGlyph]).IsEqualTo((firstFace ? firstTopBearing : secondTopBearing) * designScale);
        await Assert.That(face.FamilyNames![CultureInfo.GetCultureInfo("en-US")]).IsEqualTo($"RPF Controlled Outline{fixture.Identity}Face{faceIndex}");
        await Assert.That(face.GetGlyphOutline(polygonGlyph, em, em).Bounds)
            .IsEqualTo(new(outlineLeft, firstFace ? firstOutlineTop : secondOutlineTop, outlineWidth, outlineHeight));
    }

    /// <summary>Face selection leaves equality, hashing, and independent streams tied to the source URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DifferentFacesShareSourceIdentityAndWholeCollectionStreams()
    {
        var fixture = CreateSource();
        var first = new GlyphTypeface(fixture.Uri);
        var second = new GlyphTypeface(new Uri($"{fixture.Uri.AbsoluteUri}#1"));
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(second.GetHashCode()).IsEqualTo(first.GetHashCode());

        await using var firstStream = second.GetFontStream();
        await using var secondStream = second.GetFontStream();
        var bytes = new byte[fixture.Bytes.Length];
        await Assert.That(firstStream.Position).IsEqualTo(0L);
        await Assert.That(firstStream.Length).IsEqualTo((long)bytes.Length);
        await firstStream.ReadExactlyAsync(bytes);
        await Assert.That(bytes.AsSpan().SequenceEqual(fixture.Bytes)).IsTrue();
        await Assert.That(secondStream.Position).IsEqualTo(0L);
        await Assert.That(ReferenceEquals(firstStream, secondStream)).IsFalse();
    }

    /// <summary>Reports the unsigned requested index when it exceeds the collection's face count.</summary>
    /// <param name="fragment">The out-of-range face fragment.</param>
    /// <param name="faceIndex">The expected unsigned index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("#2", 2U)]
    [Arguments("#2147483647", 2_147_483_647U)]
    public async Task OutOfRangeCollectionIndexReportsRequestedFace(string fragment, uint faceIndex)
    {
        var fixture = CreateSource();
        var source = new Uri($"{fixture.Uri.AbsoluteUri}{fragment}");
        var error = await Assert.That(() => new GlyphTypeface(source)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("faceIndex");
        await Assert.That(error.ActualValue).IsEqualTo((object)faceIndex);
    }

    /// <summary>Initialization can select a valid face after an out-of-range face attempt.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndInitCanRetryWithValidCollectionIndex()
    {
        const ushort expectedGlyph = 2;
        var fixture = CreateSource();
        var face = new GlyphTypeface();
        var initialization = (ISupportInitialize)face;
        initialization.BeginInit();
        face.FontUri = new($"{fixture.Uri.AbsoluteUri}#2");
        await Assert.That(initialization.EndInit).ThrowsExactly<ArgumentOutOfRangeException>();

        var selectedSource = new Uri($"{fixture.Uri.AbsoluteUri}#001");
        face.FontUri = selectedSource;
        initialization.EndInit();
        await Assert.That(ReferenceEquals(face.FontUri, selectedSource)).IsTrue();
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(expectedGlyph);
    }

    /// <summary>Writes a collection with a unique path and face identity for the native cache.</summary>
    /// <param name="version2">Whether the TTC header is version two.</param>
    /// <param name="extension">The filename extension.</param>
    /// <returns>The collection source, bytes, and name identity.</returns>
    private static (Uri Uri, byte[] Bytes, string Identity) CreateSource(bool version2 = false, string extension = ".ttc")
    {
        var identity = Guid.NewGuid().ToString("N");
        var bytes = ControlledTrueTypeFont.CreateCollection(version2, identity);
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-glyph-collection-{identity}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"fixture{extension}");
        File.WriteAllBytes(path, bytes);
        FixtureFileLifetime.CreatedPaths.Add(path);
        return (new Uri(path), bytes, identity);
    }
}

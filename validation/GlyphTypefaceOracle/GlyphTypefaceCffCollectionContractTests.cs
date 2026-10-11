// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.IO;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks face selection in TTC files containing CFF1 outlines.</summary>
public sealed class GlyphTypefaceCffCollectionContractTests
{
    /// <summary>Reads the selected CFF face's metadata, Type 2 metrics and geometry.</summary>
    /// <param name="version2">Whether the collection header is version two.</param>
    /// <param name="fragment">The source URI fragment.</param>
    /// <param name="faceIndex">The expected face index.</param>
    /// <param name="mixed">Whether the first face uses TrueType outlines.</param>
    /// <param name="sharedCff">Whether both faces share the CFF table from the first face.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, "", 0, false, false)]
    [Arguments(false, "#1", 1, false, false)]
    [Arguments(true, "#0", 0, false, false)]
    [Arguments(true, "#001", 1, false, false)]
    [Arguments(false, "#1", 1, true, false)]
    [Arguments(true, "#1", 1, true, false)]
    [Arguments(false, "#1", 1, false, true)]
    [Arguments(true, "#1", 1, false, true)]
    public async Task CollectionFragmentSelectsCffFace(bool version2, string fragment, int faceIndex, bool mixed, bool sharedCff)
    {
        const double em = ControlledTrueTypeFont.UnitsPerEm;
        const int outlineWidth = 400;
        const ushort firstGlyph = 1;
        const ushort secondGlyph = 2;
        const int firstAdvance = 600;
        const int secondAdvance = 700;
        const int firstLeft = 50;
        const int secondLeft = 100;
        const int firstTop = -600;
        const int secondTop = -500;
        var fixture = CreateSource(version2, mixed, sharedCff);
        var source = new Uri($"{fixture.Uri.AbsoluteUri}{fragment}");
        var face = new GlyphTypeface(source);
        var firstOutline = faceIndex == 0 || sharedCff;
        var glyphIndex = firstOutline ? firstGlyph : secondGlyph;
        var advance = firstOutline ? firstAdvance : secondAdvance;
        var left = firstOutline ? firstLeft : secondLeft;
        var top = firstOutline ? firstTop : secondTop;

        await Assert.That(ReferenceEquals(face.FontUri, source)).IsTrue();
        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(glyphIndex);
        await Assert.That(face.AdvanceWidths[glyphIndex]).IsEqualTo(advance / em);
        await Assert.That(face.LeftSideBearings[glyphIndex]).IsEqualTo(left / em);
        await Assert.That(face.RightSideBearings[glyphIndex]).IsEqualTo((advance - left - outlineWidth) / em);
        await Assert.That(face.FamilyNames![CultureInfo.GetCultureInfo("en-US")]).IsEqualTo($"RPF Controlled Outline{fixture.Identity}Face{faceIndex}");

        var geometry = (await Assert.That(face.GetGlyphOutline(glyphIndex, em, em)).IsTypeOf<PathGeometry>())!;
        await Assert.That(geometry.Figures.Count).IsEqualTo(1);
        await Assert.That(geometry.Figures[0].StartPoint).IsEqualTo(new(left, 0));
        await Assert.That(geometry.Figures[0].IsClosed).IsTrue();
        await Assert.That(geometry.Bounds).IsEqualTo(new(left, top, outlineWidth, -top));

        await using var stream = face.GetFontStream();
        var bytes = new byte[fixture.Bytes.Length];
        await Assert.That(stream.Position).IsEqualTo(0L);
        await Assert.That(stream.Length).IsEqualTo((long)bytes.Length);
        await stream.ReadExactlyAsync(bytes);
        await Assert.That(bytes.AsSpan().SequenceEqual(fixture.Bytes)).IsTrue();
    }

    /// <summary>Uses TrueType metrics and outlines when the first face of a mixed collection is selected.</summary>
    /// <param name="version2">Whether the collection header is version two.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MixedCollectionKeepsTrueTypeFaceUsable(bool version2)
    {
        const ushort glyphIndex = 1;
        const double em = ControlledTrueTypeFont.UnitsPerEm;
        const int advance = 600;
        const int left = 120;
        const int top = -600;
        const int width = 400;
        var fixture = CreateSource(version2, mixed: true);
        var face = new GlyphTypeface(fixture.Uri);

        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(glyphIndex);
        await Assert.That(face.AdvanceWidths[glyphIndex]).IsEqualTo(advance / em);
        await Assert.That(face.LeftSideBearings[glyphIndex]).IsEqualTo(left / em);
        await Assert.That(face.GetGlyphOutline(glyphIndex, em, em).Bounds).IsEqualTo(new(left, top, width, -top));
    }

    /// <summary>Reports the requested unsigned index when it exceeds the collection's face count.</summary>
    /// <param name="version2">Whether the collection header is version two.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OutOfRangeCffCollectionIndexReportsRequestedFace(bool version2)
    {
        const uint faceIndex = 2;
        var fixture = CreateSource(version2);
        var source = new Uri($"{fixture.Uri.AbsoluteUri}#{faceIndex}");
        var error = await Assert.That(() => new GlyphTypeface(source)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("faceIndex");
        await Assert.That(error.ActualValue).IsEqualTo((object)faceIndex);
    }

    /// <summary>Writes a collection with a unique path and face identity for the native cache.</summary>
    /// <param name="version2">Whether the collection header is version two.</param>
    /// <param name="mixed">Whether the first face uses TrueType outlines.</param>
    /// <param name="sharedCff">Whether both CFF faces share their table bytes.</param>
    /// <param name="secondFaceTopDictionary">Additional metadata for the second face.</param>
    /// <returns>The collection source, bytes, and name identity.</returns>
    internal static (Uri Uri, byte[] Bytes, string Identity) CreateSource(bool version2, bool mixed = false, bool sharedCff = false, byte[]? secondFaceTopDictionary = null)
    {
        var identity = Guid.NewGuid().ToString("N");
        var bytes = ControlledTrueTypeFont.CreateCffCollection(version2, identity, mixed, sharedCff, secondFaceTopDictionary);
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-glyph-cff-collection-{identity}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "fixture.ttc");
        File.WriteAllBytes(path, bytes);
        FixtureFileLifetime.CreatedPaths.Add(path);
        return (new Uri(path), bytes, identity);
    }
}

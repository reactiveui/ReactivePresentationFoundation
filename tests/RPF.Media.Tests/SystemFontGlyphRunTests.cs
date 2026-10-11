// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks that glyph runs built from faces of installed fonts produce geometry and ink bounds.</summary>
[NotInParallel]
public sealed class SystemFontGlyphRunTests
{
    /// <summary>The rendering size of the runs in device-independent units.</summary>
    private const double EmSize = 12;

    /// <summary>The pixels per device-independent unit of the runs.</summary>
    private const float PixelsPerDip = 1;

    /// <summary>The character of the fixture glyph that has a contour in the TrueType fixtures.</summary>
    private const char TrueTypeCharacter = 'A';

    /// <summary>The character of the fixture glyph that has a contour in the CFF fixture.</summary>
    private const char CffCharacter = 'B';

    /// <summary>The program of the CFF glyph that the fixture leaves empty.</summary>
    private const byte EndChar = 14;

    /// <summary>A face of a family in the sample directory produces ink bounds and a geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InstalledFaceProducesGeometryAndInkBounds()
    {
        using var scope = SystemFontScope.CreateSample();
        var typeface = new Typeface(new(SystemFontScope.Sample), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();

        var run = CreateRun(face, TrueTypeCharacter);

        await Assert.That(run.ComputeInkBoundingBox().IsEmpty).IsFalse();
        await Assert.That(run.BuildGeometry().IsEmpty()).IsFalse();
    }

    /// <summary>A face from the second position of a collection file produces ink bounds and a geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionFaceProducesGeometryAndInkBounds()
    {
        using var scope = SystemFontScope.CreateSample();
        var typeface = new Typeface(new(SystemFontScope.Pair), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();

        var run = CreateRun(face, TrueTypeCharacter);

        await Assert.That(face.FontUri.Fragment).IsEqualTo("#1");
        await Assert.That(run.ComputeInkBoundingBox().IsEmpty).IsFalse();
        await Assert.That(run.BuildGeometry().IsEmpty()).IsFalse();
    }

    /// <summary>A CFF face within the supported profile produces ink bounds and a geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CffFaceProducesGeometryAndInkBounds()
    {
        using var scope = SystemFontScope.CreateEmpty();
        scope.Write("cff.otf", ControlledTrueTypeFont.CreateCff([EndChar]));
        scope.Activate();
        GlyphTypeface? face = null;
        foreach (var typeface in Fonts.SystemTypefaces)
        {
            if (typeface.TryGetGlyphTypeface(out var candidate) && candidate.FontUri.LocalPath.EndsWith("cff.otf", StringComparison.Ordinal))
            {
                face = candidate;
            }
        }

        await Assert.That(face).IsNotNull();
        var run = CreateRun(face!, CffCharacter);

        await Assert.That(run.ComputeInkBoundingBox().IsEmpty).IsFalse();
        await Assert.That(run.BuildGeometry().IsEmpty()).IsFalse();
    }

    /// <summary>A bold-simulated face keeps the outline and advance of its regular face, so its run measures the same.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoldSimulatedFaceKeepsTheRegularOutline()
    {
        using var scope = SystemFontScope.CreateSample();
        var regular = new Typeface(new(SystemFontScope.Alpha), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var bold = new Typeface(new(SystemFontScope.Alpha), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        await Assert.That(regular.TryGetGlyphTypeface(out var regularFace)).IsTrue();
        await Assert.That(bold.TryGetGlyphTypeface(out var boldFace)).IsTrue();

        var regularBounds = CreateRun(regularFace, TrueTypeCharacter).ComputeInkBoundingBox();
        var boldBounds = CreateRun(boldFace, TrueTypeCharacter).ComputeInkBoundingBox();

        await Assert.That(boldFace.StyleSimulations).IsEqualTo(StyleSimulations.BoldSimulation);
        await Assert.That(boldBounds).IsEqualTo(regularBounds);
    }

    /// <summary>Creates a run of one character.</summary>
    /// <param name="face">The glyph typeface.</param>
    /// <param name="character">The character.</param>
    /// <returns>The glyph run.</returns>
    private static GlyphRun CreateRun(GlyphTypeface face, char character)
    {
        var glyph = face.CharacterToGlyphMap[character];
        return new(face, 0, false, EmSize, PixelsPerDip, [glyph], default, [face.AdvanceWidths[glyph] * EmSize], null, null, null, null, null, null);
    }
}

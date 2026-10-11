// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the metrics of bold-simulated glyph typefaces against the values DirectWrite gives the same fixture (see <c>GlyphTypefaceNativeTests</c>).</summary>
public sealed class GlyphTypefaceBoldSimulationTests
{
    /// <summary>The glyph with the independently known metrics.</summary>
    private const ushort Glyph = 1;

    /// <summary>The advance of the glyph in em units.</summary>
    private const double Advance = 0.6;

    /// <summary>The advance of the bold-simulated glyph in em units.</summary>
    private const double BoldAdvance = 0.62;

    /// <summary>The left side bearing of the glyph in em units.</summary>
    private const double LeftBearing = 0.12;

    /// <summary>The right side bearing of the glyph in em units, which bold simulation does not change.</summary>
    private const double RightBearing = 0.08;

    /// <summary>Bold simulation widens the advance by 1/50 em and leaves the side bearings and the weight rules of the face alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoldSimulationWidensTheAdvanceOnly()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var regular = new GlyphTypeface(fixture.Uri);
        var bold = new GlyphTypeface(fixture.Uri, StyleSimulations.BoldSimulation);

        await Assert.That(regular.AdvanceWidths[Glyph]).IsEqualTo(Advance);
        await Assert.That(bold.AdvanceWidths[Glyph]).IsEqualTo(BoldAdvance);
        await Assert.That(bold.LeftSideBearings[Glyph]).IsEqualTo(LeftBearing);
        await Assert.That(bold.RightSideBearings[Glyph]).IsEqualTo(RightBearing);
        await Assert.That(bold.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(bold.Equals(regular)).IsFalse();
    }

    /// <summary>A bold italic simulation widens the advance in the same way.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoldItalicSimulationWidensTheAdvance()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var face = new GlyphTypeface(fixture.Uri, StyleSimulations.BoldItalicSimulation);

        await Assert.That(face.AdvanceWidths[Glyph]).IsEqualTo(BoldAdvance);
        await Assert.That(face.Style).IsEqualTo(FontStyles.Oblique);
    }
}

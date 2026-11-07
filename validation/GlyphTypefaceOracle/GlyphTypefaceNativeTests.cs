// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Records native behavior outside the first portable GlyphTypeface implementation slice.</summary>
public sealed class GlyphTypefaceNativeTests
{
    /// <summary>The normalized fixture left bearing.</summary>
    private const double NormalizedBearing = 0.12;

    /// <summary>Native decoding uses an empty outline and the table advance when transient storage is malformed.</summary>
    /// <param name="hex">A glyph with an invalid storage instruction before a visible contour.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("EFAB0C148B8BB3")] // put at index 32.
    [Arguments("EFFFFFFFFFFF0C148B8BB3")] // put at -1 tick.
    [Arguments("AB0C15B3")] // get at index 32.
    [Arguments("FFFFFFFFFF0C15B3")] // get at -1 tick.
    [Arguments("0C148B8BB3")] // put without operands.
    [Arguments("8B0C148B8BB3")] // put without an index.
    [Arguments("0C158BB3")] // get without an index.
    public async Task InvalidType2TransientStorageUsesNativeFallback(string hex)
    {
        const ushort glyph = 1;
        const double tableAdvance = 0.6;
        byte[] program = [.. Convert.FromHexString(hex), 21, 139, 239, 140, 139, 5, 14];
        var face = GlyphTypefaceCffContractTests.CreateFace(ControlledTrueTypeFont.CreateCff(program));

        await Assert.That(face.GetGlyphOutline(glyph, ControlledTrueTypeFont.UnitsPerEm, 0).Bounds.IsEmpty).IsTrue();
        await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(tableAdvance);
    }

    /// <summary>Native style simulations affect advances and trailing bearings differently.</summary>
    /// <param name="style">The native simulation flags.</param>
    /// <param name="advance">The observed glyph-one advance.</param>
    /// <param name="right">The observed glyph-one right bearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(StyleSimulations.None, 0.6, 0.08)]
    [Arguments(StyleSimulations.BoldSimulation, 0.62, 0.08)]
    [Arguments(StyleSimulations.ItalicSimulation, 0.6, -0.123)]
    [Arguments(StyleSimulations.BoldItalicSimulation, 0.62, -0.13)]
    public async Task SimulatedMetricsMatchNative(StyleSimulations style, double advance, double right)
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri, style);
        await Assert.That(face.AdvanceWidths[1]).IsEqualTo(advance);
        await Assert.That(face.LeftSideBearings[1]).IsEqualTo(NormalizedBearing);
        await Assert.That(face.RightSideBearings[1]).IsEqualTo(right);
    }

    /// <summary>Trailing bearings use the glyph black box and include empty-glyph advances.</summary>
    /// <param name="units">The independently encoded units per em.</param>
    /// <param name="bearing">The independently encoded left bearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16, -70)]
    [Arguments(1000, 120)]
    [Arguments(2048, 70)]
    [Arguments(16_384, -70)]
    public async Task TrailingBearingsMatchNative(int units, int bearing)
    {
        var bytes = ControlledTrueTypeFont.Create(unitsPerEm: units, bearing: bearing);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        const double advance = 600;
        const double blackBoxWidth = 400;
        const double emptyAdvance = 300;
        await Assert.That(face.RightSideBearings[1]).IsEqualTo((advance - bearing - blackBoxWidth) / units);
        await Assert.That(face.RightSideBearings[5]).IsEqualTo(emptyAdvance / units);
    }

    /// <summary>Simulation flags participate in native typeface equality.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SimulationChangesEquality()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var first = new GlyphTypeface(fixture.Uri);
        await Assert.That(first.Equals(new GlyphTypeface(fixture.Uri, StyleSimulations.BoldSimulation))).IsFalse();
    }

    /// <summary>Non-numeric and negative face fragments preserve WPF's URI parameter.</summary>
    /// <param name="fragment">The malformed font face fragment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("#-1")]
    [Arguments("#abc")]
    public async Task InvalidFaceFragmentsPreserveArgumentName(string fragment)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var error = await Assert.That(() => new GlyphTypeface(new Uri($"{fixture.Uri}{fragment}"))).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("fontUri");
    }

    /// <summary>A standalone font has only its first face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutOfRangeFaceIndexPreservesArgumentName()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var error = await Assert.That(() => new GlyphTypeface(new Uri($"{fixture.Uri}#1"))).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("faceIndex");
    }

    /// <summary>Trailing-bearing getters also require initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrailingBearingsRequireCompletedInitialization()
    {
        var error = await Assert.That(static () => new GlyphTypeface().RightSideBearings).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo("The operation fails because the object is not fully initialized.");
    }
}

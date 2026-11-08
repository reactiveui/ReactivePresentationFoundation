// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks glyph drawing bounds through retained resource containers.</summary>
public sealed class GlyphRunDrawingIntegrationTests
{
    /// <summary>The controlled rendering size and translation.</summary>
    private const double Extent = 10;

    /// <summary>Checks baseline translation preserves blank ink and sideways layout.</summary>
    /// <param name="sideways">Whether the glyph uses sideways metrics.</param>
    /// <param name="blank">Whether the fixture's blank glyph is selected.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task ContainersPreserveInkBoundsAndLiveResourceChanges(bool sideways, bool blank)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        run.GlyphTypeface = new(fixture.Uri);
        run.GlyphIndices = [blank ? (ushort)0 : (ushort)1];
        run.AdvanceWidths = [Extent];
        run.FontRenderingEmSize = Extent;
        run.BaselineOrigin = new(Extent, -Extent);
        run.IsSideways = sideways;
        init.EndInit();
        var expected = run.ComputeInkBoundingBox();
        await Assert.That(expected.IsEmpty).IsEqualTo(blank);
        if (!expected.IsEmpty)
        {
            expected.Offset(Extent, -Extent);
        }

        var drawing = new GlyphRunDrawing(Brushes.Transparent, run);
        DrawingGroup inner = new();
        inner.Children.Add(drawing);
        DrawingGroup outer = new() { Transform = new TranslateTransform(Extent, Extent) };
        outer.Children.Add(inner);
        var translated = expected;
        if (!translated.IsEmpty)
        {
            translated.Offset(Extent, Extent);
        }

        await Assert.That(drawing.Bounds).IsEqualTo(expected);
        await Assert.That(inner.Bounds).IsEqualTo(expected);
        await Assert.That(outer.Bounds).IsEqualTo(translated);
        DrawingImage image = new(outer);
        await Assert.That(image.Width).IsEqualTo(blank ? 0 : expected.Width);
        await Assert.That(image.Height).IsEqualTo(blank ? 0 : expected.Height);
        DrawingBrush brush = new(outer);
        var clone = brush.Clone();
        await Assert.That(ReferenceEquals(clone.Drawing, outer)).IsFalse();
        await Assert.That(clone.Drawing!.Bounds).IsEqualTo(translated);
        drawing.ForegroundBrush = null;
        await Assert.That(outer.Bounds.IsEmpty).IsTrue();
        await Assert.That(image.Width).IsEqualTo(0);
        await Assert.That(image.Height).IsEqualTo(0);
        await Assert.That(brush.Drawing!.Bounds.IsEmpty).IsTrue();
        await Assert.That(clone.Drawing.Bounds).IsEqualTo(translated);
        drawing.ForegroundBrush = Brushes.Transparent;
        await Assert.That(brush.Drawing.Bounds).IsEqualTo(translated);
        await Assert.That(image.Width).IsEqualTo(blank ? 0 : expected.Width);
        await Assert.That(image.Height).IsEqualTo(blank ? 0 : expected.Height);
        brush.Freeze();
        await Assert.That(outer.IsFrozen).IsTrue();
        await Assert.That(inner.IsFrozen).IsTrue();
        await Assert.That(drawing.IsFrozen).IsTrue();
    }
}

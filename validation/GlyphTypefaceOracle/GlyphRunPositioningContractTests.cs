// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks glyph-run positioning and alignment against native WPF.</summary>
public sealed class GlyphRunPositioningContractTests
{
    /// <summary>The nominal glyph-run em size.</summary>
    private const double EmSize = 10;

    /// <summary>The fixture's 1222-unit line height scaled from 1000 units per em.</summary>
    private const double LineHeight = 1.222 * EmSize;

    /// <summary>The fixture's 911-unit baseline scaled from 1000 units per em.</summary>
    private const double HorizontalTop = -0.911 * EmSize;

    /// <summary>The top edge for a run centered on the sideways baseline.</summary>
    private const double SidewaysTop = -LineHeight / 2;

    /// <summary>The second nominal glyph advance.</summary>
    private const double SecondAdvance = 2;

    /// <summary>The second glyph index in the fixture.</summary>
    private const ushort SecondGlyph = 2;

    /// <summary>The nondefault origin used to check baseline-relative bounds.</summary>
    private static readonly Point Baseline = new(31, -17);

    /// <summary>Positioning data is writable during initialization and readable after it completes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositioningPropertiesRequireTheCorrectInitializationState()
    {
        const int bidiLevel = -2;
        var run = new GlyphRun(1);
        var initialization = (ISupportInitialize)run;
        await AssertUnreadable(run);
        await AssertUnwritable(run);

        initialization.BeginInit();
        run.BaselineOrigin = Baseline;
        run.BidiLevel = bidiLevel;
        run.IsSideways = true;
        SetRequiredProperties(run, [1, SecondAdvance]);
        await AssertUnreadable(run);
        initialization.EndInit();

        await Assert.That(run.BaselineOrigin).IsEqualTo(Baseline);
        await Assert.That(run.BidiLevel).IsEqualTo(bidiLevel);
        await Assert.That(run.IsSideways).IsTrue();
        await AssertUnwritable(run);
    }

    /// <summary>Omitting the positioning properties uses the default origin and orientation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositioningPropertiesDefaultToHorizontalLeftToRightAtTheOrigin()
    {
        var run = new GlyphRun(1);
        var initialization = (ISupportInitialize)run;
        initialization.BeginInit();
        SetRequiredProperties(run, [1, SecondAdvance]);
        initialization.EndInit();

        await Assert.That(run.BaselineOrigin).IsEqualTo(default(Point));
        await Assert.That(run.BidiLevel).IsEqualTo(0);
        await Assert.That(run.IsSideways).IsFalse();
    }

    /// <summary>Odd levels with sideways text end the initialization attempt after basic validation.</summary>
    /// <param name="bidiLevel">The positive or negative odd level.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(-1)]
    public async Task EndInitRejectsSidewaysOddBidiAfterBasicValidation(int bidiLevel)
    {
        var run = new GlyphRun(1);
        var initialization = (ISupportInitialize)run;
        initialization.BeginInit();
        run.BaselineOrigin = Baseline;
        run.BidiLevel = bidiLevel;
        run.IsSideways = true;
        SetRequiredProperties(run, [1]);

        var lengthError = await Assert.That(initialization.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(lengthError!.ParamName).IsEqualTo("advanceWidths");
        run.AdvanceWidths = [1, SecondAdvance];
        var directionError = await Assert.That(initialization.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(directionError!.ParamName).IsNull();
        await AssertUnreadable(run);
        await AssertUnwritable(run);
        await Assert.That(initialization.EndInit).ThrowsExactly<InvalidOperationException>();

        initialization.BeginInit();
        run.IsSideways = false;
        initialization.EndInit();
        await Assert.That(run.BidiLevel).IsEqualTo(bidiLevel);
        await Assert.That(run.BaselineOrigin).IsEqualTo(Baseline);
        await Assert.That(run.IsSideways).IsFalse();
    }

    /// <summary>Alignment uses the total signed advance and scaled font metrics relative to the baseline.</summary>
    /// <param name="bidiLevel">The run's nesting level.</param>
    /// <param name="sideways">Whether the run is sideways.</param>
    /// <param name="first">The first advance.</param>
    /// <param name="second">The second advance.</param>
    /// <param name="x">The expected left edge.</param>
    /// <param name="y">The expected top edge.</param>
    /// <param name="width">The expected box width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false, 6, -2, 0, HorizontalTop, 4)]
    [Arguments(3, false, 6, -2, -4, HorizontalTop, 4)]
    [Arguments(-1, false, 6, -2, -4, HorizontalTop, 4)]
    [Arguments(2, false, -6, 2, -4, HorizontalTop, 4)]
    [Arguments(1, false, -6, 2, 0, HorizontalTop, 4)]
    [Arguments(-2, true, 6, -2, 0, SidewaysTop, 4)]
    [Arguments(0, true, -6, 2, -4, SidewaysTop, 4)]
    [Arguments(0, false, 4, -4, 0, HorizontalTop, 0)]
    [Arguments(0, false, 1.234, 2.004, 0, HorizontalTop, 3.23)]
    public async Task ComputeAlignmentBoxUsesSignedAdvanceAndFontMetrics(int bidiLevel, bool sideways, double first, double second, double x, double y, double width)
    {
        const float pixelsPerDip = 1.5F;
        var run = new GlyphRun(pixelsPerDip);
        var initialization = (ISupportInitialize)run;
        initialization.BeginInit();
        run.BaselineOrigin = Baseline;
        run.BidiLevel = bidiLevel;
        run.IsSideways = sideways;
        SetRequiredProperties(run, [first, second]);
        initialization.EndInit();

        await Assert.That(run.ComputeAlignmentBox()).IsEqualTo(new(x, y, width, LineHeight));
    }

    /// <summary>The current advance list determines each alignment box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComputeAlignmentBoxReflectsAdvanceEdits()
    {
        const double first = 4;
        const double second = 2;
        const double replacement = -6;
        var run = new GlyphRun(1);
        var initialization = (ISupportInitialize)run;
        initialization.BeginInit();
        SetRequiredProperties(run, [first, second]);
        initialization.EndInit();

        await Assert.That(run.ComputeAlignmentBox()).IsEqualTo(new(0, HorizontalTop, first + second, LineHeight));
        run.AdvanceWidths[0] = replacement;
        const double left = replacement + second;
        await Assert.That(run.ComputeAlignmentBox()).IsEqualTo(new(left, HorizontalTop, -left, LineHeight));
    }

    /// <summary>At zero width, the left edge retains the sign of the run direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComputeAlignmentBoxPreservesNegativeZeroLeftEdgeForRtl()
    {
        var run = new GlyphRun(1);
        var initialization = (ISupportInitialize)run;
        initialization.BeginInit();
        run.BidiLevel = 1;
        SetRequiredProperties(run, [1, -1]);
        initialization.EndInit();

        var box = run.ComputeAlignmentBox();
        await Assert.That(BitConverter.DoubleToInt64Bits(box.X)).IsEqualTo(long.MinValue);
        await Assert.That(BitConverter.DoubleToInt64Bits(box.Width)).IsEqualTo(0L);
    }

    /// <summary>Sets the common glyph data using the controlled test font.</summary>
    /// <param name="run">The run being initialized.</param>
    /// <param name="advances">The supplied glyph advances.</param>
    private static void SetRequiredProperties(GlyphRun run, IList<double> advances)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateLineMetrics());
        run.GlyphTypeface = new(fixture.Uri);
        run.GlyphIndices = [1, SecondGlyph];
        run.AdvanceWidths = advances;
        run.FontRenderingEmSize = EmSize;
    }

    /// <summary>Checks getters and alignment are gated by successful initialization.</summary>
    /// <param name="run">The incompletely initialized run.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertUnreadable(GlyphRun run)
    {
        await Assert.That(() => run.BaselineOrigin).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.BidiLevel).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.IsSideways).ThrowsExactly<InvalidOperationException>();
        await Assert.That(run.ComputeAlignmentBox).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Checks setters require an active initialization.</summary>
    /// <param name="run">The run outside an initialization attempt.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertUnwritable(GlyphRun run)
    {
        await Assert.That(() => run.BaselineOrigin = Baseline).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.BidiLevel = 1).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.IsSideways = true).ThrowsExactly<InvalidOperationException>();
    }
}

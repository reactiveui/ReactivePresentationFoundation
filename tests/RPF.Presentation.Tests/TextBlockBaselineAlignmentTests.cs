// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks natural line alignment against WPF TextStore's vertical offset equations.</summary>
[NotInParallel]
public sealed partial class TextBlockBaselineAlignmentTests
{
    /// <summary>The ordinary run's height and glyph advance.</summary>
    private const double FontSize = 12;

    /// <summary>The baseline anchor's height and glyph advance.</summary>
    private const double LargeFontSize = 24;

    /// <summary>The deterministic font ascent relative to its em size.</summary>
    private const double BaselineRatio = 0.75;

    /// <summary>The unconstrained layout extent.</summary>
    private const double Extent = 200;

    /// <summary>The two fragments in a mixed-size fixture.</summary>
    private const int MixedFragmentCount = 2;

    /// <summary>The previous process-wide text backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a deterministic backend without native font dependencies.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AlignmentMeasurer();
    }

    /// <summary>Restores the previous backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Uses all eight alignment points and recalculates ascent after shifting each run.</summary>
    /// <remarks>
    /// WPF 4726a1a94599e1c2aa090f5326e2ca930f016c7d TextStore.AdjustRunsVerticalOffset,
    /// lines 1941-2050: the baseline run establishes top=-18 and bottom=6; center=-6,
    /// sub=3 and super=-12. The 12-DIP run has ascent 9 and descent 3. Superscript
    /// therefore increases final ascent to 21, moving the baseline anchor down by 3.
    /// </remarks>
    /// <param name="alignment">The small run's alignment.</param>
    /// <param name="expectedY">The small run's top.</param>
    /// <param name="expectedAnchorY">The baseline anchor's top.</param>
    /// <param name="expectedHeight">The complete line height.</param>
    /// <param name="expectedBaseline">The final line ascent.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BaselineAlignment.Baseline, 9.0, 0.0, 24.0, 18.0)]
    [Arguments(BaselineAlignment.Top, 0.0, 0.0, 24.0, 18.0)]
    [Arguments(BaselineAlignment.Bottom, 12.0, 0.0, 24.0, 18.0)]
    [Arguments(BaselineAlignment.Center, 6.0, 0.0, 24.0, 18.0)]
    [Arguments(BaselineAlignment.Subscript, 12.0, 0.0, 24.0, 18.0)]
    [Arguments(BaselineAlignment.Superscript, 0.0, 3.0, 27.0, 21.0)]
    [Arguments(BaselineAlignment.TextTop, 0.0, 0.0, 24.0, 18.0)]
    [Arguments(BaselineAlignment.TextBottom, 12.0, 0.0, 24.0, 18.0)]
    public async Task MixedSizesUseCanonicalAlignmentPoints(BaselineAlignment alignment, double expectedY, double expectedAnchorY, double expectedHeight, double expectedBaseline)
    {
        var target = CreateMixedTarget(new Run("B") { BaselineAlignment = alignment });
        Layout(target);
        var commands = Draw(target);

        await Assert.That(commands.Count).IsEqualTo(MixedFragmentCount);
        await Assert.That(commands[0].Origin).IsEqualTo(new(0, expectedAnchorY));
        await Assert.That(commands[1].Origin).IsEqualTo(new(LargeFontSize, expectedY));
        await Assert.That(commands[1].Text.FontSize).IsEqualTo(FontSize);
        await Assert.That(target.DesiredSize).IsEqualTo(new(LargeFontSize + FontSize, expectedHeight));
        await Assert.That(target.BaselineOffset).IsEqualTo(expectedBaseline);
    }

    /// <summary>Uses zero text anchors when a line contains no Baseline-aligned run.</summary>
    /// <remarks>WPF accumulates text anchors from Baseline runs only, then recomputes final cell ascent and descent.</remarks>
    /// <param name="alignment">The lone run's alignment.</param>
    /// <param name="expectedBaseline">The line baseline after alignment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BaselineAlignment.Baseline, 9.0)]
    [Arguments(BaselineAlignment.Top, 0.0)]
    [Arguments(BaselineAlignment.Bottom, 12.0)]
    [Arguments(BaselineAlignment.Center, 6.0)]
    [Arguments(BaselineAlignment.Subscript, 9.0)]
    [Arguments(BaselineAlignment.Superscript, 9.0)]
    [Arguments(BaselineAlignment.TextTop, 0.0)]
    [Arguments(BaselineAlignment.TextBottom, 12.0)]
    public async Task LineWithoutBaselineRunsDoesNotInventHostFontAnchors(BaselineAlignment alignment, double expectedBaseline)
    {
        var target = new TextBlock(new Run("B") { BaselineAlignment = alignment }) { FontSize = FontSize };
        Layout(target);
        var commands = Draw(target);

        await Assert.That(commands.Count).IsEqualTo(1);
        await Assert.That(commands[0].Origin).IsEqualTo(new(0, 0));
        await Assert.That(target.DesiredSize).IsEqualTo(new(FontSize, FontSize));
        await Assert.That(target.BaselineOffset).IsEqualTo(expectedBaseline);
    }

    /// <summary>Includes Top runs in the bottom anchor before positioning Bottom runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TallTopRunExtendsTheBottomAlignmentPoint()
    {
        const double ExpectedBaseline = 9;
        const double ExpectedBottomY = 12;
        const int ExpectedFragments = 3;
        var target = new TextBlock(new Run("A")) { FontSize = FontSize };
        target.Inlines.Add(new Run("T") { FontSize = LargeFontSize, BaselineAlignment = BaselineAlignment.Top });
        target.Inlines.Add(new Run("B") { BaselineAlignment = BaselineAlignment.Bottom });
        Layout(target);
        var commands = Draw(target);

        await Assert.That(commands.Count).IsEqualTo(ExpectedFragments);
        await Assert.That(commands[0].Origin.Y).IsEqualTo(0.0);
        await Assert.That(commands[1].Origin.Y).IsEqualTo(0.0);
        await Assert.That(commands[2].Origin.Y).IsEqualTo(ExpectedBottomY);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(LargeFontSize);
        await Assert.That(target.BaselineOffset).IsEqualTo(ExpectedBaseline);
    }

    /// <summary>Resolves the nearest explicit alignment source while preserving non-inherited property values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedSpanAlignmentUsesNearestSourceAndExplicitBaselineResetsIt()
    {
        const double ExpectedHeight = 27;
        const double ExpectedBaseline = 21;
        const int ExpectedFragments = 6;
        var implicitChild = new Run("B");
        var explicitBaseline = new Run("C") { BaselineAlignment = BaselineAlignment.Baseline };
        var nestedChild = new Run("D");
        var resetChild = new Run("E");
        var overriddenChild = new Run("F") { BaselineAlignment = BaselineAlignment.Subscript };
        var span = new Span(implicitChild) { BaselineAlignment = BaselineAlignment.Superscript };
        span.Inlines.Add(explicitBaseline);
        span.Inlines.Add(new Span(nestedChild));
        span.Inlines.Add(new Span(resetChild) { BaselineAlignment = BaselineAlignment.Baseline });
        span.Inlines.Add(overriddenChild);
        var target = CreateMixedTarget(span);
        Layout(target);
        var commands = Draw(target);
        double[] expectedTops = [3, 0, 12, 0, 12, 15];

        await Assert.That(commands.Count).IsEqualTo(ExpectedFragments);
        for (var index = 0; index < expectedTops.Length; index++)
        {
            await Assert.That(commands[index].Origin.Y).IsEqualTo(expectedTops[index]);
        }

        await Assert.That(implicitChild.BaselineAlignment).IsEqualTo(BaselineAlignment.Baseline);
        await Assert.That(nestedChild.BaselineAlignment).IsEqualTo(BaselineAlignment.Baseline);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(ExpectedHeight);
        await Assert.That(target.BaselineOffset).IsEqualTo(ExpectedBaseline);
    }

    /// <summary>Truncates the odd ideal-unit descent when locating a subscript baseline.</summary>
    /// <remarks>9-DIP text has a 675-ideal-unit descent; WPF integer division gives sub=337, rather than 337.5.</remarks>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubscriptUsesIdealIntegerDivisionForAnOddDescent()
    {
        const double AnchorSize = 9;
        const double SmallSize = 4;
        const double IdealUnitsPerDip = 300;
        const double ExpectedTopIdeal = 1462;
        const double FloatingPointTolerance = 0.0000000001;
        var target = new TextBlock(new Run("A") { FontSize = AnchorSize }) { FontSize = FontSize };
        target.Inlines.Add(new Run("B") { FontSize = SmallSize, BaselineAlignment = BaselineAlignment.Subscript });
        Layout(target);
        var commands = Draw(target);

        await Assert.That(commands.Count).IsEqualTo(MixedFragmentCount);
        await Assert.That(Math.Abs(commands[1].Origin.Y - (ExpectedTopIdeal / IdealUnitsPerDip))).IsLessThan(FloatingPointTolerance);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(AnchorSize);
    }

    /// <summary>Creates a large baseline anchor followed by the tested content.</summary>
    /// <param name="inline">The content to align.</param>
    /// <returns>The block with deterministic base formatting.</returns>
    private static TextBlock CreateMixedTarget(Inline inline)
    {
        var target = new TextBlock(new Run("A") { FontSize = LargeFontSize }) { FontSize = FontSize };
        target.Inlines.Add(inline);
        return target;
    }

    /// <summary>Measures and arranges the block in a fixed viewport.</summary>
    /// <param name="target">The block to lay out.</param>
    /// <param name="width">The available wrapping width.</param>
    private static void Layout(TextBlock target, double width = Extent)
    {
        target.Measure(new(width, Extent));
        target.Arrange(new(0, 0, width, Extent));
    }

    /// <summary>Captures the current retained glyph commands.</summary>
    /// <param name="target">The arranged block.</param>
    /// <returns>The formatted glyph fragments.</returns>
    private static List<FormattedTextDrawCommand> Draw(TextBlock target)
    {
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        var commands = new List<FormattedTextDrawCommand>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                commands.Add(text);
            }
        }

        return commands;
    }

    /// <summary>Supplies exact em heights, advances and three-quarter-em baselines.</summary>
    private sealed class AlignmentMeasurer : IFormattedTextMeasurer, RPF.Media.ITextBaselineProvider
    {
        /// <summary>Gets or sets a callback consumed at the next measurement boundary.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return new(text.Length * fontSize, fontSize);
        }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize * BaselineRatio;
    }
}

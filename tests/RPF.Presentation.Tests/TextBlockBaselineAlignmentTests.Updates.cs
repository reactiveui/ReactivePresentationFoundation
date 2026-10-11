// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks line-local alignment and mutation boundaries around retained rendering.</summary>
public sealed partial class TextBlockBaselineAlignmentTests
{
    /// <summary>The first wrapped line's text offset.</summary>
    private const double FirstLineTextOffset = 3;

    /// <summary>The second wrapped line's top-aligned run offset.</summary>
    private const double SecondLineTopOffset = 33;

    /// <summary>The second wrapped line's superscript run offset.</summary>
    private const double SecondLineSuperscriptOffset = 27;

    /// <summary>Recomputes alignment from each wrapped line's own baseline runs.</summary>
    /// <remarks>The first line uses top=-18/super=-12; the second uses top=-9/super=-6.</remarks>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappingUsesEachLinesOwnAnchorsAndLastBaseline()
    {
        const double Width = 36;
        const double ExpectedHeight = 45;
        const double ExpectedBaseline = 42;
        const int ExpectedFragments = 4;
        var target = CreateMixedTarget(new Run("B") { BaselineAlignment = BaselineAlignment.Superscript });
        target.TextWrapping = TextWrapping.Wrap;
        target.Inlines.Add(new Run("C"));
        target.Inlines.Add(new Run("D") { BaselineAlignment = BaselineAlignment.Superscript });
        Layout(target, Width);
        var commands = Draw(target);
        Point[] expectedOrigins =
        [
            new(0, FirstLineTextOffset),
            new(LargeFontSize, 0),
            new(0, SecondLineTopOffset),
            new(FontSize, SecondLineSuperscriptOffset),
        ];

        await Assert.That(commands.Count).IsEqualTo(ExpectedFragments);
        for (var index = 0; index < expectedOrigins.Length; index++)
        {
            await Assert.That(commands[index].Origin).IsEqualTo(expectedOrigins[index]);
        }

        await Assert.That(target.DesiredSize).IsEqualTo(new(Width, ExpectedHeight));
        await Assert.That(target.BaselineOffset).IsEqualTo(ExpectedBaseline);
    }

    /// <summary>Invalidates retained coordinates when a live run's alignment changes or clears.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiveRunAlignmentAndClearValueReplaceRetainedCoordinates()
    {
        const double BaselineY = 9;
        const double SuperscriptHeight = 27;
        var run = new Run("B");
        var target = CreateMixedTarget(run);
        Layout(target);
        var original = Draw(target);
        await Assert.That(original[1].Origin.Y).IsEqualTo(BaselineY);

        run.BaselineAlignment = BaselineAlignment.Superscript;
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(0.0);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(SuperscriptHeight);
        await Assert.That(original[1].Origin.Y).IsEqualTo(BaselineY);

        run.ClearValue(Inline.BaselineAlignmentProperty);
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(BaselineY);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(LargeFontSize);
    }

    /// <summary>A same-default local value resets ancestor alignment while an equal current request remains a no-op.</summary>
    /// <param name="useCurrentValue">Whether to set a current value rather than a local value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitBaselineSourceResetsSpanAndClearingRestoresSpanAlignment(bool useCurrentValue)
    {
        const double BaselineY = 9;
        var child = new Run("B");
        var span = new Span(child) { BaselineAlignment = BaselineAlignment.Superscript };
        var target = CreateMixedTarget(span);
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(0.0);

        if (useCurrentValue)
        {
            child.SetCurrentValue(Inline.BaselineAlignmentProperty, BaselineAlignment.Baseline);
            await Assert.That(target.IsMeasureValid).IsTrue();
            await Assert.That(child.ReadLocalValue(Inline.BaselineAlignmentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
            await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(0.0);
            child.ClearValue(Inline.BaselineAlignmentProperty);
            await Assert.That(target.IsMeasureValid).IsTrue();
            await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(0.0);
            return;
        }

        child.BaselineAlignment = BaselineAlignment.Baseline;

        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(BaselineY);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(LargeFontSize);

        child.ClearValue(Inline.BaselineAlignmentProperty);
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(0.0);
        await Assert.That(child.BaselineAlignment).IsEqualTo(BaselineAlignment.Baseline);
    }

    /// <summary>Respects an equal-default style setter as an alignment source and releases it when removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyleBaselineSetterResetsSpanUntilStyleIsRemoved()
    {
        const double BaselineY = 9;
        var child = new Run("B");
        var target = CreateMixedTarget(new Span(child) { BaselineAlignment = BaselineAlignment.Superscript });
        Layout(target);
        var style = new Style(typeof(Run));
        style.Setters.Add(new Setter(Inline.BaselineAlignmentProperty, BaselineAlignment.Baseline));
        child.Style = style;
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(BaselineY);

        child.Style = null;
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(0.0);
    }

    /// <summary>Restarts layout when a measurement callback changes the captured alignment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MeasurementAlignmentMutationPublishesOnlyTheNewCoordinates()
    {
        const double ExpectedHeight = 27;
        const double ExpectedAnchorY = 3;
        var run = new Run("B");
        var target = CreateMixedTarget(run);
        TextServices.Measurer = new AlignmentMeasurer { Callback = () => run.BaselineAlignment = BaselineAlignment.Superscript };
        Layout(target);
        var commands = Draw(target);

        await Assert.That(commands.Count).IsEqualTo(MixedFragmentCount);
        await Assert.That(commands[0].Origin.Y).IsEqualTo(ExpectedAnchorY);
        await Assert.That(commands[1].Origin.Y).IsEqualTo(0.0);
        await Assert.That(target.DesiredSize.Height).IsEqualTo(ExpectedHeight);
    }

    /// <summary>Stops drawing captured fragments when a glyph callback changes their alignment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingAlignmentMutationStopsRemainingStaleGlyphs()
    {
        var run = new Run("B");
        var target = new AlignmentRenderProbe(new Run("A") { FontSize = LargeFontSize }) { FontSize = FontSize };
        target.Inlines.Add(run);
        Layout(target);
        using var drawing = new AlignmentMutationRecorder(() => run.BaselineAlignment = BaselineAlignment.Superscript);
        target.DrawDirect(drawing);

        await Assert.That(drawing.Commands.Count).IsEqualTo(1);
        await Assert.That(drawing.Commands[0]).IsTypeOf<FormattedTextDrawCommand>();
        await Assert.That(target.IsMeasureValid).IsFalse();
        Layout(target);
        await Assert.That(Draw(target)[1].Origin.Y).IsEqualTo(0.0);
    }

    /// <summary>Exposes the production render callback without retained drawing replay.</summary>
    /// <param name="inline">The initial inline.</param>
    private sealed class AlignmentRenderProbe(Inline inline) : TextBlock(inline)
    {
        /// <summary>Invokes the production render callback with an observing context.</summary>
        /// <param name="context">The observing drawing context.</param>
        internal void DrawDirect(DrawingContext context) => OnRender(context);
    }

    /// <summary>Changes alignment once at the first glyph publication boundary.</summary>
    /// <param name="callback">The formatting mutation.</param>
    private sealed class AlignmentMutationRecorder(Action callback) : DrawingRecorder
    {
        /// <summary>Prevents the callback from running again.</summary>
        private bool _invoked;

        /// <inheritdoc/>
        protected override void VerifyApiNonstructuralChange()
        {
            base.VerifyApiNonstructuralChange();
            if (_invoked)
            {
                return;
            }

            _invoked = true;
            callback();
        }
    }
}

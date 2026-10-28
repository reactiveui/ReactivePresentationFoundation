// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native inset relationships independently of platform font metrics.</summary>
[NotInParallel]
public sealed class TextBlockPaddingLayoutTests
{
    /// <summary>The deterministic glyph height and advance.</summary>
    private const double FontSize = 10;

    /// <summary>The isolated parent viewport width.</summary>
    private const double ViewportWidth = 50;

    /// <summary>The isolated parent viewport height.</summary>
    private const double ViewportHeight = 60;

    /// <summary>The native asymmetric content inset.</summary>
    private static readonly Thickness Insets = new(5, 7, 11, 13);

    /// <summary>The previous process-wide text backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic font metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new Measurer();
    }

    /// <summary>Restores the previous font backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Adds insets to desired size while keeping the reported baseline content-relative.</summary>
    /// <param name="text">The native content shape.</param>
    /// <returns>The asynchronous native assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments("AB")]
    public async Task DesiredInsetsPreserveUnpaddedBaseline(string text)
    {
        var target = new TextBlock { Text = text, FontSize = FontSize };
        target.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var original = target.DesiredSize;
        var baseline = target.BaselineOffset;
        target.Padding = Insets;
        target.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(target.DesiredSize).IsEqualTo(new(original.Width + Insets.Left + Insets.Right, original.Height + Insets.Top + Insets.Bottom));
        await Assert.That(target.BaselineOffset).IsEqualTo(baseline);
    }

    /// <summary>Uses the original full content constraint for an inline child rather than the remaining line width.</summary>
    /// <returns>The asynchronous native assertions.</returns>
    [Test]
    public async Task InlineChildReceivesFullReducedConstraintAndInsetOrigin()
    {
        var child = new MeasuredChild();
        var target = new TextBlock { FontSize = FontSize, Padding = Insets };
        target.Inlines.Add(new Run("A"));
        target.Inlines.Add(new InlineUIContainer(child));
        target.Inlines.Add(new Run("B"));
        Layout(target);
        await Assert.That(child.Constraint).IsEqualTo(new(ViewportWidth - Insets.Left - Insets.Right, ViewportHeight - Insets.Top - Insets.Bottom));
        await Assert.That(((ContainerVisual)child.VisualParent!).Offset).IsEqualTo(new(Insets.Left + FontSize, Insets.Top));
        await Assert.That(target.BaselineOffset).IsEqualTo(MeasuredChild.ChildHeight);
    }

    /// <summary>Applies padding before wrapping without adding the top inset to the last-line baseline.</summary>
    /// <returns>The asynchronous native assertions.</returns>
    [Test]
    public async Task WrappedContentUsesReducedWidthAndContentBaseline()
    {
        var target = new TextBlock { Text = "AB CD", FontSize = FontSize, TextWrapping = TextWrapping.Wrap, Padding = Insets };
        Layout(target);
        const double ExpectedWidth = 36;
        const double ExpectedHeight = 40;
        const double ExpectedBaseline = 17.5;
        await Assert.That(target.DesiredSize).IsEqualTo(new(ExpectedWidth, ExpectedHeight));
        await Assert.That(target.BaselineOffset).IsEqualTo(ExpectedBaseline);
    }

    /// <summary>Keeps the host fill at the outer origin while glyph and character backgrounds use content insets.</summary>
    /// <returns>The asynchronous native assertions.</returns>
    [Test]
    public async Task ContentInsetsDoNotInsetHostBackground()
    {
        var run = new Run("AB") { Background = Brushes.Blue };
        var target = new TextBlock(run) { FontSize = FontSize, Padding = Insets, Background = Brushes.Red };
        Layout(target);
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        var rectangles = new List<RectangleDrawCommand>();
        FormattedTextDrawCommand? glyph = null;
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand rectangle)
            {
                rectangles.Add(rectangle);
            }
            else if (command is FormattedTextDrawCommand text)
            {
                glyph = text;
            }
        }

        await Assert.That(rectangles[0].Rect).IsEqualTo(new(0, 0, target.RenderSize.Width, target.RenderSize.Height));
        await Assert.That(rectangles[1].Rect.Location).IsEqualTo(new(Insets.Left, Insets.Top));
        await Assert.That(glyph!.Origin).IsEqualTo(new(Insets.Left, Insets.Top));
    }

    /// <summary>Accepts automatic property values while retaining native failure kinds during layout.</summary>
    /// <param name="horizontal">The requested horizontal inset.</param>
    /// <param name="vertical">The requested vertical inset.</param>
    /// <param name="expected">The native layout failure kind.</param>
    /// <returns>The asynchronous native assertions.</returns>
    [Test]
    [Arguments(double.NaN, 0D, typeof(ArgumentOutOfRangeException))]
    [Arguments(0D, double.NaN, typeof(InvalidOperationException))]
    public async Task AutomaticInsetsRetainNativeLayoutFailureKind(double horizontal, double vertical, Type expected)
    {
        var padding = new Thickness(horizontal, vertical, 0, 0);
        var target = new TextBlock { Text = "A", FontSize = FontSize, Padding = padding };
        Type? failure = null;
        try
        {
            target.Measure(new(ViewportWidth, ViewportHeight));
        }
        catch (Exception exception)
        {
            failure = exception.GetType();
        }

        await Assert.That(failure).IsEqualTo(expected);
        await Assert.That(target.Padding).IsEqualTo(padding);
        await Assert.That(target.IsMeasureValid).IsFalse();
    }

    /// <summary>Measures and arranges the test viewport.</summary>
    /// <param name="target">The text block.</param>
    private static void Layout(TextBlock target)
    {
        target.Measure(new(ViewportWidth, ViewportHeight));
        target.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
    }

    /// <summary>Provides deterministic whole-string advances and baseline.</summary>
    private sealed class Measurer : IFormattedTextMeasurer, RPF.Media.ITextBaselineProvider
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface)
        {
            const double BaselineRatio = 0.75;
            return fontSize * BaselineRatio;
        }
    }

    /// <summary>Records the original full content constraint for the native inline-child comparison.</summary>
    private sealed class MeasuredChild : FrameworkElement
    {
        /// <summary>The native probe's child height.</summary>
        internal const double ChildHeight = 14;

        /// <summary>The native probe's child width.</summary>
        private const double ChildWidth = 18;

        /// <summary>Gets the most recent parent content constraint.</summary>
        internal Size Constraint { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Constraint = availableSize;
            return new(ChildWidth, ChildHeight);
        }
    }
}

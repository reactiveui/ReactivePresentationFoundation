// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the canonical automatic last-line baseline and attached object baseline.</summary>
[NotInParallel]
public sealed class TextBlockBaselineOffsetTests
{
    /// <summary>The deterministic font size.</summary>
    private const double FontSize = 10;

    /// <summary>The baseline distance used by the deterministic backend.</summary>
    private const double FontBaseline = 8;

    /// <summary>The layout extent.</summary>
    private const double Extent = 200;

    /// <summary>The embedded element's height.</summary>
    private const double ChildHeight = 14;

    /// <summary>The embedded element's width.</summary>
    private const double ChildWidth = 12;

    /// <summary>The first explicitly requested embedded baseline.</summary>
    private const double ChildBaseline = 4;

    /// <summary>The automatic baseline after the second line.</summary>
    private const double ExpectedAutomaticBaseline = FontSize + FontBaseline;

    /// <summary>The previously installed measurement backend.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs a backend with explicit baseline metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new BaselineMeasurer();
    }

    /// <summary>Restores the previous backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>Automatic values track the last line while explicit local values remain serializable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AutomaticBaselineTracksTheLastLineAndSerializationTracksLocalIntent()
    {
        var target = new TextBlock { Text = "first\nlast", FontSize = FontSize };
        target.Measure(new(Extent, Extent));
        const double expected = ExpectedAutomaticBaseline;
        await Assert.That(target.BaselineOffset).IsEqualTo(expected);
        await Assert.That(target.ShouldSerializeBaselineOffset()).IsFalse();

        target.BaselineOffset = double.NaN;
        await Assert.That(target.BaselineOffset).IsEqualTo(expected);
        await Assert.That(target.ShouldSerializeBaselineOffset()).IsFalse();
        target.BaselineOffset = FontBaseline;
        await Assert.That(target.BaselineOffset).IsEqualTo(FontBaseline);
        await Assert.That(target.ShouldSerializeBaselineOffset()).IsTrue();
        target.ClearValue(TextBlock.BaselineOffsetProperty);
        await Assert.That(target.BaselineOffset).IsEqualTo(expected);
        await Assert.That(target.ShouldSerializeBaselineOffset()).IsFalse();
    }

    /// <summary>The attached property accepts all doubles and defaults to NaN on ordinary embedded elements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedBaselinePreservesTheUnvalidatedWpfValueContract()
    {
        var child = new Border();
        await Assert.That(double.IsNaN(TextBlock.GetBaselineOffset(child))).IsTrue();
        TextBlock.SetBaselineOffset(child, double.NegativeInfinity);
        await Assert.That(TextBlock.GetBaselineOffset(child)).IsEqualTo(double.NegativeInfinity);
        await Assert.That(static () => TextBlock.GetBaselineOffset(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextBlock.SetBaselineOffset(null!, FontBaseline)).Throws<ArgumentNullException>();
    }

    /// <summary>An attached baseline positions the island and invalidates the actual text owner when changed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedBaselinePositionsTheIslandAndRefreshesItsTextOwner()
    {
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        TextBlock.SetBaselineOffset(child, ChildBaseline);
        var target = new TextBlock(new Run("x")) { FontSize = FontSize };
        target.Inlines.Add(new InlineUIContainer(child));
        target.Measure(new(Extent, Extent));
        target.Arrange(new(0, 0, target.DesiredSize.Width, target.DesiredSize.Height));

        var island = (ContainerVisual)VisualTreeHelper.GetParent(child)!;
        await Assert.That(target.DesiredSize.Height).IsEqualTo(FontBaseline + ChildHeight - ChildBaseline);
        await Assert.That(island.Offset.Y).IsEqualTo(FontBaseline - ChildBaseline);
        await Assert.That(target.IsMeasureValid).IsTrue();

        TextBlock.SetBaselineOffset(child, ChildHeight);
        await Assert.That(target.IsMeasureValid).IsFalse();
        target.Measure(new(Extent, Extent));
        target.Arrange(new(0, 0, target.DesiredSize.Width, target.DesiredSize.Height));
        await Assert.That(target.DesiredSize.Height).IsEqualTo(ChildHeight + FontSize - FontBaseline);
        await Assert.That(island.Offset.Y).IsEqualTo(0);
    }

    /// <summary>Reads measured font metrics without loading a native font library.</summary>
    private sealed class BaselineMeasurer : IFormattedTextMeasurer, RPF.Media.ITextBaselineProvider
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => FontBaseline;
    }
}

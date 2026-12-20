// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>
/// Guards the allocation of measuring and arranging an unchanged text block again, which keeps its formatted lines as WPF's text block
/// keeps its line metrics, and checks that a change of the text, an inline, a font or the width formats the lines again.
/// </summary>
[NotInParallel]
public sealed class TextBlockRemeasureTests
{
    /// <summary>The number of layouts that warm the paths up.</summary>
    private const int WarmUp = 20;

    /// <summary>The number of measured layouts of one round.</summary>
    private const int Layouts = 50;

    /// <summary>The number of interleaved measured rounds, of which the smallest counts.</summary>
    private const int Rounds = 5;

    /// <summary>The width the text wraps in.</summary>
    private const double Width = 120;

    /// <summary>The narrower width the text wraps in.</summary>
    private const double NarrowWidth = 60;

    /// <summary>The available height.</summary>
    private const double Height = 1000;

    /// <summary>The larger font size.</summary>
    private const double LargerFont = 20;

    /// <summary>
    /// The largest allocation of measuring and arranging an unchanged text block again beyond that of an empty border laid out alike, in bytes.
    /// Formatting its lines again allocated about 57 KB per layout for the wrapped text of the test.
    /// </summary>
    private const double BytesPerLayoutBound = 16;

    /// <summary>The wrapped text of the tests.</summary>
    private const string Wrapped = "Pumps one to four run normally while the reservoir level stays inside its limits";

    /// <summary>Measuring and arranging an unchanged text block again, at another position, formats nothing and allocates no more than an empty border.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemeasuringAnUnchangedTextBlockFormatsNothing()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        try
        {
            var block = new TextBlock { Text = Wrapped, TextWrapping = TextWrapping.Wrap };
            var empty = new Border();
            for (var index = 0; index < WarmUp; index++)
            {
                Relayout(block, index);
                Relayout(empty, index);
            }

            var smallestText = double.MaxValue;
            var smallestEmpty = double.MaxValue;
            for (var round = 0; round < Rounds; round++)
            {
                smallestText = Math.Min(smallestText, MeasureRelayouts(block));
                smallestEmpty = Math.Min(smallestEmpty, MeasureRelayouts(empty));
            }

            await TestContext.Current!.OutputWriter.WriteLineAsync($"Unchanged wrapped text block: {smallestText:F1} bytes per layout; empty border: {smallestEmpty:F1}");
            await Assert.That(smallestText - smallestEmpty).IsLessThanOrEqualTo(BytesPerLayoutBound);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>A text block measured again after a change of its text, an inline, its font size or its width is measured as a new one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AChangedTextBlockIsMeasuredAsANewOne()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        try
        {
            var run = new Run(Wrapped);
            var block = new TextBlock(run) { TextWrapping = TextWrapping.Wrap };
            Measure(block, Width);
            Measure(block, Width);
            await Assert.That(block.DesiredSize).IsEqualTo(MeasureNew(Wrapped, Width, block.FontSize));

            run.Text = "Short";
            Measure(block, Width);
            await Assert.That(block.DesiredSize).IsEqualTo(MeasureNew("Short", Width, block.FontSize));

            run.Text = Wrapped;
            Measure(block, NarrowWidth);
            await Assert.That(block.DesiredSize).IsEqualTo(MeasureNew(Wrapped, NarrowWidth, block.FontSize));

            block.FontSize = LargerFont;
            Measure(block, NarrowWidth);
            await Assert.That(block.DesiredSize).IsEqualTo(MeasureNew(Wrapped, NarrowWidth, LargerFont));

            block.Text = Wrapped + Wrapped;
            Measure(block, Width);
            await Assert.That(block.DesiredSize).IsEqualTo(MeasureNew(Wrapped + Wrapped, Width, LargerFont));
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Measures a text block at a width, measuring it again when it was valid.</summary>
    /// <param name="block">The text block.</param>
    /// <param name="width">The available width.</param>
    private static void Measure(TextBlock block, double width)
    {
        block.InvalidateMeasure();
        block.Measure(new(width, Height));
    }

    /// <summary>Measures a new text block.</summary>
    /// <param name="text">The text.</param>
    /// <param name="width">The available width.</param>
    /// <param name="fontSize">The font size.</param>
    /// <returns>The desired size.</returns>
    private static Size MeasureNew(string text, double width, double fontSize)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = fontSize };
        block.Measure(new(width, Height));
        return block.DesiredSize;
    }

    /// <summary>Measures the allocation of one round of layouts of an unchanged element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The bytes allocated per layout.</returns>
    private static double MeasureRelayouts(FrameworkElement element)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Layouts; index++)
        {
            Relayout(element, index);
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Layouts;
    }

    /// <summary>Measures an unchanged element again and arranges it at one of two positions.</summary>
    /// <param name="element">The element.</param>
    /// <param name="index">The index of the layout, whose parity chooses the position.</param>
    private static void Relayout(FrameworkElement element, int index)
    {
        element.InvalidateMeasure();
        element.Measure(new(Width, Height));
        element.Arrange(new(index & 1, 0, Width, element.DesiredSize.Height));
    }
}

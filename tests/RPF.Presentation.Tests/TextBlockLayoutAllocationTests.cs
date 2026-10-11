// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Guards the allocation per character of laying out the inline content of a text block again, and its paragraph breaks.</summary>
[NotInParallel]
public sealed class TextBlockLayoutAllocationTests
{
    /// <summary>The number of characters of the shorter text.</summary>
    private const int ShortText = 100;

    /// <summary>The number of characters of the longer text.</summary>
    private const int LongText = 500;

    /// <summary>The number of layouts that warm the paths up.</summary>
    private const int WarmUp = 10;

    /// <summary>The number of measured layouts.</summary>
    private const int Layouts = 50;

    /// <summary>The available height of the measured text block.</summary>
    private const double Height = 1000;

    /// <summary>The first of two alternating available widths of an unwrapped text block.</summary>
    private const double WideWidth = 100_000;

    /// <summary>The paragraphs of the broken text: one per line feed, carriage return or pair, and the empty one after the last break.</summary>
    private const double BrokenParagraphs = 6;

    /// <summary>
    /// The largest allocation per additional character of laying out an unwrapped text block, in bytes. Reading every text element as a new
    /// string to find the paragraph breaks allocated about 36 bytes per character; the copies of the text itself remain, about 12.
    /// </summary>
    private const double BytesPerCharacterBound = 16;

    /// <summary>Laying out an unwrapped text block again reads its paragraph breaks without a string per character.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayingOutUnwrappedTextReadsBreaksWithoutAStringPerCharacter()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        try
        {
            var shortBytes = MeasureLayout(ShortText);
            var longBytes = MeasureLayout(LongText);
            var bytesPerCharacter = (longBytes - shortBytes) / (LongText - ShortText);
            await TestContext.Current!.OutputWriter.WriteLineAsync($"Unwrapped text block: {bytesPerCharacter:F1} bytes per character");
            await Assert.That(bytesPerCharacter).IsLessThanOrEqualTo(BytesPerCharacterBound);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Line feeds, carriage returns and their pairs each end one paragraph, also next to combining marks and surrogate pairs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryKindOfLineBreakEndsOneParagraph()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        try
        {
            var single = new TextBlock { Text = "a\u0301\uD83D\uDE00" };
            var broken = new TextBlock { Text = "a\u0301\r\n\uD83D\uDE00\rb\nc\n\r" };
            single.Measure(new(WideWidth, Height));
            broken.Measure(new(WideWidth, Height));
            var lines = broken.DesiredSize.Height / single.DesiredSize.Height;
            await Assert.That(lines).IsEqualTo(BrokenParagraphs);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Measures the average allocation of laying out an unwrapped text block at alternating widths.</summary>
    /// <param name="characters">The number of characters of the text.</param>
    /// <returns>The average bytes per layout.</returns>
    private static double MeasureLayout(int characters)
    {
        var text = new TextBlock { Text = new('a', characters) };
        for (var index = 0; index < WarmUp; index++)
        {
            text.Measure(new(WideWidth + (index & 1), Height));
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Layouts; index++)
        {
            text.Measure(new(WideWidth + (index & 1), Height));
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Layouts;
    }
}

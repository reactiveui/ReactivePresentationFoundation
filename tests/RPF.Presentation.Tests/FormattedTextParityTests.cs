// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the FormattedText public surface added for WPF parity.</summary>
[NotInParallel]
public sealed class FormattedTextParityTests
{
    /// <summary>A narrow wrapping width.</summary>
    private const double NarrowWidth = 30;

    /// <summary>The font size used by the fixtures.</summary>
    private const double Size = 12;

    /// <summary>The number of characters in the ranged style fixture.</summary>
    private const int RangeLength = 3;

    /// <summary>The wrapping fixture text.</summary>
    private const string Sentence = "hello world again";

    /// <summary>The factor applied to the font size.</summary>
    private const double Factor = 2;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Wrapping at a narrow width produces a taller layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MaxTextWidthWrapsText()
    {
        var plain = Create(Sentence);
        var wrapped = Create(Sentence);
        wrapped.MaxTextWidth = NarrowWidth;

        await Assert.That(wrapped.Height).IsGreaterThan(plain.Height);
        await Assert.That(wrapped.MaxTextWidth).IsEqualTo(NarrowWidth);
    }

    /// <summary>MaxLineCount limits the number of laid out lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MaxLineCountLimitsHeight()
    {
        var text = Create(Sentence);
        text.MaxTextWidth = NarrowWidth;
        var full = text.Height;
        text.MaxLineCount = 1;

        await Assert.That(text.Height).IsLessThan(full);
    }

    /// <summary>Invalid values are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidValuesThrow()
    {
        var text = Create("abc");

        await Assert.That(() => text.MaxTextWidth = -1).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => text.MaxLineCount = 0).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => text.SetFontSize(Size, -1, 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => text.SetMaxTextWidths(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Ranged style setters and max-width arrays are accepted and round trip.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RangedStylesAndWidthsRoundTrip()
    {
        var text = Create("abcdef");
        text.SetFontWeight(FontWeights.Bold, 0, RangeLength);
        text.SetFontSize(Size * Factor, 0, RangeLength);
        text.SetMaxTextWidths([NarrowWidth, NarrowWidth]);

        await Assert.That(text.GetMaxTextWidths().Length).IsEqualTo((int)Factor);
        await Assert.That(text.Width).IsGreaterThan(0);
    }

    /// <summary>Highlight geometry is null for empty ranges and available otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HighlightGeometryCoversRange()
    {
        var text = Create("abcdef");

        await Assert.That(text.BuildHighlightGeometry(default, 0, 0)).IsNull();
        await Assert.That(text.BuildHighlightGeometry(default, 0, RangeLength)).IsNotNull();
    }

    /// <summary>Drawing styled text does not throw.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawingStyledTextWorks()
    {
        var text = Create("abc def");
        text.SetFontWeight(FontWeights.Bold, 0, RangeLength);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawText(text, default);
        }

        await Assert.That(text.Width).IsGreaterThan(0);
    }

    /// <summary>Creates a formatted text instance.</summary>
    /// <param name="value">The text.</param>
    /// <returns>The formatted text.</returns>
    private static FormattedText Create(string value) =>
        new(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Arial"), Size, Brushes.Black);
}

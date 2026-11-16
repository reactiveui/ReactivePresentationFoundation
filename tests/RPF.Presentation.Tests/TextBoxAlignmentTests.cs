// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks justification, right-to-left paragraphs and bidirectional lines of a text box that draws its own text.</summary>
[NotInParallel]
public sealed class TextBoxAlignmentTests
{
    /// <summary>The font size, which is also the advance of every character.</summary>
    private const double Advance = 10;

    /// <summary>Two characters.</summary>
    private const int Two = 2;

    /// <summary>Three characters.</summary>
    private const int Three = 3;

    /// <summary>Four characters.</summary>
    private const int Four = 4;

    /// <summary>Five characters.</summary>
    private const int Five = 5;

    /// <summary>Six characters.</summary>
    private const int Six = 6;

    /// <summary>The arranged width.</summary>
    private const double Width = 70;

    /// <summary>The arranged height.</summary>
    private const double Height = 100;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs fixed advances.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FixedAdvanceTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Justification widens the interior spaces of a wrapped line; its trailing space and the last line are not stretched.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JustifyWidensInteriorSpaces()
    {
        var box = Create("AA BB CC");
        box.TextAlignment = TextAlignment.Justify;
        box.TextWrapping = TextWrapping.Wrap;
        Layout(box);
        await Assert.That(box.GetRectFromCharacterIndex(Three).X).IsEqualTo(Width - (Two * Advance));
        await Assert.That(box.GetRectFromCharacterIndex(Six).X).IsEqualTo(0);
        await Assert.That(box.GetCharacterIndexFromPoint(new(Width - (Two * Advance) + 1, 1), true)).IsEqualTo(Three);
    }

    /// <summary>A right-to-left paragraph measures positions from its leading edge: a left-to-right run starts at its far end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftBoxMeasuresFromTheLeadingEdge()
    {
        var box = Create("AB");
        box.FlowDirection = FlowDirection.RightToLeft;
        Layout(box);
        await Assert.That(box.GetRectFromCharacterIndex(0).X).IsEqualTo(Two * Advance);
        await Assert.That(box.GetRectFromCharacterIndex(1).X).IsEqualTo(Advance);
        await Assert.That(box.GetRectFromCharacterIndex(Two).X).IsEqualTo(0);
        await Assert.That(box.GetCharacterIndexFromPoint(new((Two * Advance) - 1, 1), true)).IsEqualTo(0);
    }

    /// <summary>A Hebrew run in a left-to-right line has reversed carets and hit testing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HebrewRunHasReversedCarets()
    {
        var box = Create("ab אב");
        Layout(box);
        await Assert.That(box.GetRectFromCharacterIndex(Three).X).IsEqualTo(Five * Advance);
        await Assert.That(box.GetRectFromCharacterIndex(Four).X).IsEqualTo(Four * Advance);
        await Assert.That(box.GetCharacterIndexFromPoint(new((Four * Advance) - 1, 1), true)).IsEqualTo(Four);
    }

    /// <summary>Right alignment in a right-to-left box puts the line at the trailing edge, which is the left of the screen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightAlignmentIsTheTrailingEdgeOfARightToLeftBox()
    {
        var box = Create("AB");
        box.FlowDirection = FlowDirection.RightToLeft;
        box.TextAlignment = TextAlignment.Right;
        Layout(box);
        await Assert.That(box.GetRectFromCharacterIndex(Two).X).IsEqualTo(Width - (Two * Advance));
    }

    /// <summary>Creates a text box without border and padding.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text box.</returns>
    private static TextBox Create(string text) => new() { Text = text, FontSize = Advance, BorderThickness = default, Padding = default };

    /// <summary>Arranges a text box.</summary>
    /// <param name="box">The text box.</param>
    private static void Layout(TextBox box)
    {
        box.Measure(new(Width, Height));
        box.Arrange(new(0, 0, Width, Height));
    }
}

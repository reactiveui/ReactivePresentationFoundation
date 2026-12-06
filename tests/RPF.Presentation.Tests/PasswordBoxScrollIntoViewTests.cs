// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the text pattern of a password box scrolls the mask to a range independently of the caret, and leaves it alone when the range is in view.</summary>
[NotInParallel]
public sealed class PasswordBoxScrollIntoViewTests
{
    /// <summary>The number of characters of the password, which is far wider than the box.</summary>
    private const int PasswordLength = 40;

    /// <summary>The width of the box in device independent pixels.</summary>
    private const double BoxWidth = 60;

    /// <summary>The height of the box in device independent pixels.</summary>
    private const double BoxHeight = 30;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Scrolling to the last character moves the mask although the caret is at the start, and the first character brings it back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollIntoViewMovesTheMaskAwayFromTheCaret()
    {
        var (text, document) = CreateBox();
        var before = VisibleRange(text);

        LastCharacter(document).ScrollIntoView(false);
        var afterEnd = VisibleRange(text);
        FirstCharacter(document).ScrollIntoView(true);
        var afterStart = VisibleRange(text);

        await Assert.That(before.CompareEndpoints(TextPatternRangeEndpoint.Start, document, TextPatternRangeEndpoint.Start)).IsEqualTo(0);
        await Assert.That(afterEnd.CompareEndpoints(TextPatternRangeEndpoint.Start, document, TextPatternRangeEndpoint.Start)).IsGreaterThan(0);
        await Assert.That(afterEnd.CompareEndpoints(TextPatternRangeEndpoint.End, document, TextPatternRangeEndpoint.End)).IsEqualTo(0);
        await Assert.That(afterStart.CompareEndpoints(TextPatternRangeEndpoint.Start, document, TextPatternRangeEndpoint.Start)).IsEqualTo(0);
    }

    /// <summary>A range that is in view already does not move the mask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollIntoViewDoesNothingWhenTheRangeIsInView()
    {
        var (text, document) = CreateBox();
        LastCharacter(document).ScrollIntoView(false);
        var scrolled = VisibleRange(text);

        LastCharacter(document).ScrollIntoView(true);
        var again = VisibleRange(text);

        await Assert.That(again.CompareEndpoints(TextPatternRangeEndpoint.Start, scrolled, TextPatternRangeEndpoint.Start)).IsEqualTo(0);
        await Assert.That(again.CompareEndpoints(TextPatternRangeEndpoint.End, scrolled, TextPatternRangeEndpoint.End)).IsEqualTo(0);
    }

    /// <summary>Creates a laid out password box that is wider than its area, with the caret at the start, and its text pattern.</summary>
    /// <returns>The text pattern and the range of the whole text.</returns>
    private static (ITextProvider Text, ITextRangeProvider Document) CreateBox()
    {
        var box = new PasswordBox { Width = BoxWidth, Height = BoxHeight, Password = new('w', PasswordLength) };
        box.Measure(new(BoxWidth, BoxHeight));
        box.Arrange(new(0, 0, BoxWidth, BoxHeight));
        var peer = new PasswordBoxAutomationPeer(box);
        var text = (ITextProvider)peer.GetPattern(PatternInterface.Text)!;
        var document = text.DocumentRange;
        var start = document.Clone();
        start.MoveEndpointByRange(TextPatternRangeEndpoint.End, document, TextPatternRangeEndpoint.Start);
        start.Select();
        return (text, document);
    }

    /// <summary>Gets the range of the text that is in view.</summary>
    /// <param name="text">The text pattern.</param>
    /// <returns>The first visible range.</returns>
    private static ITextRangeProvider VisibleRange(ITextProvider text) => text.GetVisibleRanges()[0];

    /// <summary>Gets the range of the first character.</summary>
    /// <param name="document">The range of the whole text.</param>
    /// <returns>The range.</returns>
    private static ITextRangeProvider FirstCharacter(ITextRangeProvider document)
    {
        var range = document.Clone();
        range.MoveEndpointByRange(TextPatternRangeEndpoint.End, document, TextPatternRangeEndpoint.Start);
        _ = range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, 1);
        return range;
    }

    /// <summary>Gets the range of the last character.</summary>
    /// <param name="document">The range of the whole text.</param>
    /// <returns>The range.</returns>
    private static ITextRangeProvider LastCharacter(ITextRangeProvider document)
    {
        var range = document.Clone();
        range.MoveEndpointByRange(TextPatternRangeEndpoint.Start, document, TextPatternRangeEndpoint.End);
        _ = range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Character, -1);
        return range;
    }
}

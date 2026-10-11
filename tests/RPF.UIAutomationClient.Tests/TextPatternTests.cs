// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies the text pattern and its ranges over a local provider.</summary>
public sealed class TextPatternTests
{
    /// <summary>The length of the first word.</summary>
    private const int FirstWord = 5;

    /// <summary>A position inside the second word.</summary>
    private const double InsideSecondWord = 8;

    /// <summary>The number of characters the end moves back.</summary>
    private const int MoveBack = -6;

    /// <summary>A length no range can have.</summary>
    private const int InvalidLength = -2;

    /// <summary>Verifies the element reports the pattern and the document range reads the whole text.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReadsTheDocumentRange()
    {
        var element = AutomationElement.FromLocalProvider(new FakeTextProvider());
        var pattern = (TextPattern)element.GetCurrentPattern(TextPattern.Pattern);
        var document = pattern.DocumentRange;
        var result = UiaFind.Join(
            element.GetCurrentPropertyValue(AutomationElement.IsTextPatternAvailableProperty),
            element.Current.Name,
            document.GetText(-1),
            document.GetText(FirstWord),
            pattern.SupportedTextSelection,
            pattern.GetVisibleRanges().Length,
            document.TextPattern == pattern,
            document.GetEnclosingElement() == element);

        await Assert.That(result).IsEqualTo("True|Document|Hello wonderful world|Hello|Single|1|True|True");
    }

    /// <summary>Verifies finding, moving and expanding ranges, and selecting one.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FindsMovesAndSelectsRanges()
    {
        var element = AutomationElement.FromLocalProvider(new FakeTextProvider());
        var pattern = (TextPattern)element.GetCurrentPattern(TextPattern.Pattern);
        var found = pattern.DocumentRange.FindText("WONDERFUL", false, true);
        var copy = found.Clone();
        found.Select();
        var word = pattern.RangeFromPoint(new(InsideSecondWord, 0));
        word.ExpandToEnclosingUnit(TextUnit.Word);
        var shifted = pattern.DocumentRange.Clone();
        var moved = shifted.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, MoveBack);
        var result = UiaFind.Join(
            found.GetText(-1),
            found.Compare(copy),
            pattern.GetSelection()[0].GetText(-1),
            word.GetText(-1),
            moved,
            shifted.GetText(-1),
            pattern.DocumentRange.FindText("nothing", false, false) is null,
            found.CompareEndpoints(TextPatternRangeEndpoint.Start, pattern.DocumentRange, TextPatternRangeEndpoint.Start) > 0);

        await Assert.That(result).IsEqualTo("wonderful|True|wonderful|wonderful|-6|Hello wonderful|True|True");
    }

    /// <summary>Verifies attribute values, rectangles and the validation of arguments.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ConvertsAttributesAndRectangles()
    {
        var element = AutomationElement.FromLocalProvider(new FakeTextProvider());
        var range = ((TextPattern)element.GetCurrentPattern(TextPattern.Pattern)).DocumentRange;
        var rectangles = range.GetBoundingRectangles();
        var culture = (System.Globalization.CultureInfo)range.GetAttributeValue(TextPattern.CultureAttribute);
        var result = UiaFind.Join(
            culture.LCID,
            ReferenceEquals(range.GetAttributeValue(TextPattern.FontNameAttribute), AutomationElement.NotSupported),
            rectangles.Length,
            rectangles[1],
            range.GetChildren().Length);

        await Assert.That(result).IsEqualTo("1033|True|2|21,0,1,1|0");
        await Assert.That(() => range.GetText(InvalidLength)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => range.FindText(null!, false, false)).Throws<ArgumentNullException>();
        await Assert.That(() => range.Compare(null!)).Throws<ArgumentNullException>();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using RPF.Presentation.Automation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the UI Automation text pattern of a text box: the range, the selection, the units, the rectangles, the point lookup and the events.</summary>
[NotInParallel]
public sealed class TextBoxTextPatternTests
{
    /// <summary>The em size of the text, which is also the width of each character.</summary>
    private const double Em = 10;

    /// <summary>The width of the layout.</summary>
    private const double LayoutWidth = 200;

    /// <summary>The height of the layout.</summary>
    private const double LayoutHeight = 100;

    /// <summary>The number of values of one bounding rectangle.</summary>
    private const int NumbersPerRectangle = 4;

    /// <summary>A number of characters.</summary>
    private const int FiveCharacters = 5;

    /// <summary>A number of characters.</summary>
    private const int SixCharacters = 6;

    /// <summary>A number of words that reaches past the end of the text.</summary>
    private const int PastTheEnd = 5;

    /// <summary>The offset of the selection of the tests.</summary>
    private const int SelectionOffset = 2;

    /// <summary>The length of the selection of the tests.</summary>
    private const int SelectionLength = 3;

    /// <summary>A number of characters.</summary>
    private const int FourCharacters = 4;

    /// <summary>The number of lines of a wrapped text.</summary>
    private const int TwoRectangles = 2;

    /// <summary>The index of the third character.</summary>
    private const int ThirdCharacter = 2;

    /// <summary>A distance that puts a point inside a character.</summary>
    private const double Inset = 2;

    /// <summary>A font size in pixels.</summary>
    private const double LargeSize = 12;

    /// <summary>The font size in points.</summary>
    private const double LargeSizeInPoints = 9.0;

    /// <summary>The colour of red as UI Automation gives it.</summary>
    private const int RedColor = 0xFF0000;

    /// <summary>The text of the tests.</summary>
    private const string Sample = "Hello world";

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>The document range is the text of the box, and a text box supports one selection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheDocumentRangeIsTheTextOfTheBox()
    {
        var text = UiaTextTestSupport.TextOf(Create(Sample));

        await Assert.That(text.DocumentRange.GetText(-1)).IsEqualTo(Sample);
        await Assert.That(text.DocumentRange.GetText(FiveCharacters)).IsEqualTo("Hello");
        await Assert.That(text.SupportedTextSelection).IsEqualTo(SupportedTextSelection.Single);
    }

    /// <summary>The selection of the box is the selection range, and selecting a range selects it in the box.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheSelectionRangeFollowsTheBoxAndSelectsIt()
    {
        var box = Create(Sample);
        var text = UiaTextTestSupport.TextOf(box);
        box.Select(SelectionOffset, SelectionLength);
        var before = UiaTextTestSupport.SelectedText(text);
        text.DocumentRange.FindText("wor", false, false).Select();

        await Assert.That(before).IsEqualTo("llo");
        await Assert.That(box.SelectedText).IsEqualTo("wor");
        await Assert.That(box.SelectionStart).IsEqualTo(SixCharacters);
    }

    /// <summary>The words of a text range are those of the word breaker of the text editor: an apostrophe inside a word does not end it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WordsFollowTheWordBreakerOfTheTextEditor()
    {
        var text = UiaTextTestSupport.TextOf(Create("don't stop"));
        var range = text.DocumentRange.FindText("on't", false, false);

        range.ExpandToEnclosingUnit(TextUnit.Word);

        await Assert.That(range.GetText(-1)).IsEqualTo("don't ");
    }

    /// <summary>A range expands to a word and moves by words, and a move stops at the end of the text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RangesExpandAndMoveByWords()
    {
        var text = UiaTextTestSupport.TextOf(Create(Sample));
        var range = text.DocumentRange.FindText("orl", false, false);
        range.ExpandToEnclosingUnit(TextUnit.Word);
        var word = range.GetText(-1);
        var back = range.Move(TextUnit.Word, -1);
        var previous = range.GetText(-1);
        var forward = range.Move(TextUnit.Word, PastTheEnd);

        await Assert.That(word).IsEqualTo("world");
        await Assert.That(back).IsEqualTo(-1);
        await Assert.That(previous).IsEqualTo("Hello ");
        await Assert.That(forward).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo("world");
    }

    /// <summary>The end of a range moves by characters and the start follows when the range would turn around.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EndpointsMoveByCharactersAndRangesCompare()
    {
        var text = UiaTextTestSupport.TextOf(Create(Sample));
        var range = text.DocumentRange.Clone();
        var moved = range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, -SixCharacters);
        var copy = range.Clone();
        range.MoveEndpointByRange(TextPatternRangeEndpoint.Start, text.DocumentRange, TextPatternRangeEndpoint.End);

        await Assert.That(moved).IsEqualTo(-SixCharacters);
        await Assert.That(copy.GetText(-1)).IsEqualTo("Hello");
        await Assert.That(copy.Compare(copy.Clone())).IsTrue();
        await Assert.That(copy.CompareEndpoints(TextPatternRangeEndpoint.End, text.DocumentRange, TextPatternRangeEndpoint.End)).IsLessThan(0);
        await Assert.That(range.GetText(-1)).IsEqualTo(string.Empty);
    }

    /// <summary>A line of a wrapped text is a unit, and paragraphs end at a line break.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LinesAndParagraphsAreUnits()
    {
        var box = Create("AAAA BBBB");
        box.TextWrapping = TextWrapping.Wrap;
        UiaTextTestSupport.Layout(box, FiveCharacters * Em, LayoutHeight);
        var lines = UiaTextTestSupport.TextOf(box).DocumentRange.FindText("BB", false, false);
        lines.ExpandToEnclosingUnit(TextUnit.Line);
        var second = lines.GetText(-1);
        _ = lines.Move(TextUnit.Line, -1);
        var paragraphs = UiaTextTestSupport.TextOf(Create("ab\ncd")).DocumentRange.FindText("c", false, false);
        paragraphs.ExpandToEnclosingUnit(TextUnit.Paragraph);
        var last = paragraphs.GetText(-1);
        _ = paragraphs.Move(TextUnit.Paragraph, -1);

        await Assert.That(second).IsEqualTo("BBBB");
        await Assert.That(lines.GetText(-1)).IsEqualTo("AAAA ");
        await Assert.That(last).IsEqualTo("cd");
        await Assert.That(paragraphs.GetText(-1)).IsEqualTo("ab\n");
    }

    /// <summary>Text search finds the first or the last match, with or without the case.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FindTextSearchesForwardAndBackward()
    {
        var text = UiaTextTestSupport.TextOf(Create("abcabc ABC"));
        var first = text.DocumentRange.FindText("abc", false, false);
        var last = text.DocumentRange.FindText("abc", true, false);
        var folded = text.DocumentRange.FindText("ABC", true, true);

        await Assert.That(first.CompareEndpoints(TextPatternRangeEndpoint.Start, text.DocumentRange, TextPatternRangeEndpoint.Start)).IsEqualTo(0);
        await Assert.That(last.CompareEndpoints(TextPatternRangeEndpoint.Start, first, TextPatternRangeEndpoint.Start)).IsGreaterThan(0);
        await Assert.That(folded.CompareEndpoints(TextPatternRangeEndpoint.Start, last, TextPatternRangeEndpoint.Start)).IsGreaterThan(0);
        await Assert.That(text.DocumentRange.FindText("xyz", false, false)).IsNull();
        await Assert.That(() => text.DocumentRange.FindText(string.Empty, false, false)).Throws<ArgumentException>();
    }

    /// <summary>The rectangles of a range are the area of its characters; a wrapped range has one rectangle for each line.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BoundingRectanglesFollowTheLines()
    {
        var box = Create(Sample);
        var single = UiaTextTestSupport.TextOf(box).DocumentRange.FindText("ello", false, false).GetBoundingRectangles();
        var wrapped = Create("AAAA BBBB");
        wrapped.TextWrapping = TextWrapping.Wrap;
        UiaTextTestSupport.Layout(wrapped, FiveCharacters * Em, LayoutHeight);
        var both = UiaTextTestSupport.TextOf(wrapped).DocumentRange.GetBoundingRectangles();

        await Assert.That(single.Length).IsEqualTo(NumbersPerRectangle);
        await Assert.That(single[0]).IsEqualTo(Em);
        await Assert.That(single[2]).IsEqualTo(FourCharacters * Em);
        await Assert.That(both.Length).IsEqualTo(TwoRectangles * NumbersPerRectangle);
        await Assert.That(both[1]).IsLessThan(both[NumbersPerRectangle + 1]);
    }

    /// <summary>A point over the text gives the range at the nearest character.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RangeFromPointFindsTheCharacter()
    {
        var text = UiaTextTestSupport.TextOf(Create(Sample));
        var range = text.RangeFromPoint(new((ThirdCharacter * Em) + Inset, Inset));
        range.ExpandToEnclosingUnit(TextUnit.Character);

        await Assert.That(range.GetText(-1)).IsEqualTo("l");
    }

    /// <summary>A change of the text and a change of the selection raise the events of the text pattern.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextAndSelectionChangesRaiseTheEvents()
    {
        var box = Create(Sample);
        _ = UiaTextTestSupport.TextOf(box);
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);

        box.Text = "changed";
        var afterText = recorder.Events.Contains(AutomationEvents.TextPatternOnTextChanged);
        recorder.Events.Clear();
        box.Select(1, 1);

        await Assert.That(afterText).IsTrue();
        await Assert.That(recorder.Events).Contains(AutomationEvents.TextPatternOnTextSelectionChanged);
    }

    /// <summary>The text attributes of a box come from its font and brush properties.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AttributesComeFromTheBoxProperties()
    {
        var box = Create(Sample);
        box.FontSize = LargeSize;
        box.FontWeight = FontWeights.Bold;
        box.Foreground = Brushes.Red;
        box.IsReadOnly = true;
        var range = UiaTextTestSupport.TextOf(box).DocumentRange;

        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.FontSizeAttribute.Id)).IsEqualTo(LargeSizeInPoints);
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.FontWeightAttribute.Id)).IsEqualTo(FontWeights.Bold.ToOpenTypeWeight());
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.ForegroundColorAttribute.Id)).IsEqualTo(RedColor);
        await Assert.That((bool)range.GetAttributeValue(TextPatternIdentifiers.IsReadOnlyAttribute.Id)).IsTrue();
        await Assert.That(range.FindAttribute(TextPatternIdentifiers.FontWeightAttribute.Id, FontWeights.Bold.ToOpenTypeWeight(), false).Compare(range)).IsTrue();
        await Assert.That(range.FindAttribute(TextPatternIdentifiers.FontWeightAttribute.Id, FontWeights.Normal.ToOpenTypeWeight(), false)).IsNull();
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.TabsAttribute.Id)).IsEqualTo(AutomationElementIdentifiers.NotSupported);
    }

    /// <summary>The peer of the box lists the text pattern next to the value pattern.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePeerExposesTheTextAndValuePatterns()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(Create(Sample))!;

        await Assert.That(peer.GetPattern(PatternInterface.Text)).IsAssignableTo<ITextProvider>();
        await Assert.That(peer.GetPattern(PatternInterface.Value)).IsAssignableTo<IValueProvider>();
        await Assert.That(peer.GetPattern(PatternInterface.Text)).IsSameReferenceAs(peer.GetPattern(PatternInterface.Text));
    }

    /// <summary>Creates an arranged text box without border and padding.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text box.</returns>
    private static TextBox Create(string text)
    {
        var box = new TextBox { Text = text, FontSize = Em, BorderThickness = default, Padding = default };
        UiaTextTestSupport.Layout(box, LayoutWidth, LayoutHeight);
        return box;
    }
}
#endif

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Documents;
using RPF.Presentation.Automation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the UI Automation text pattern of a rich text box: text, paragraphs, selection, lines, rectangles, children and events.</summary>
[NotInParallel]
public sealed class RichTextBoxTextPatternTests
{
    /// <summary>The em size of the text, which is also the width of each character.</summary>
    private const double Em = 10;

    /// <summary>The width of the layout.</summary>
    private const double LayoutWidth = 300;

    /// <summary>The height of the layout.</summary>
    private const double LayoutHeight = 100;

    /// <summary>The width that wraps the first paragraph after its first word.</summary>
    private const double NarrowWidth = 60;

    /// <summary>The number of values of one bounding rectangle.</summary>
    private const int NumbersPerRectangle = 4;

    /// <summary>The number of characters before the second word of the first paragraph.</summary>
    private const int BeforeSecondWord = 6;

    /// <summary>The number of characters of the second word.</summary>
    private const int SecondWordLength = 5;

    /// <summary>The offset of a character inside the second word.</summary>
    private const int InsideSecondWord = 8;

    /// <summary>The second word of the first paragraph.</summary>
    private const string World = "world";

    /// <summary>The text of the link.</summary>
    private const string LinkText = "link";

    /// <summary>The text of the first paragraph without its line break.</summary>
    private const string FirstWords = "Hello world";

    /// <summary>The text of the first paragraph, with the line break that ends it.</summary>
    private const string FirstParagraph = "Hello world\r\n";

    /// <summary>The text of the second paragraph.</summary>
    private const string SecondParagraph = "Second line";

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

    /// <summary>The document range is the text of the document, and the peer exposes the pattern.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheDocumentRangeIsTheTextOfTheDocument()
    {
        var box = Create(LayoutWidth);
        var text = UiaTextTestSupport.TextOf(box);

        await Assert.That(text.DocumentRange.GetText(-1)).IsEqualTo(FirstParagraph + SecondParagraph);
        await Assert.That(text.SupportedTextSelection).IsEqualTo(SupportedTextSelection.Single);
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(box)!.GetPattern(PatternInterface.Text)).IsSameReferenceAs(text);
    }

    /// <summary>A range expands to a paragraph and moves by paragraphs.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RangesMoveByParagraphs()
    {
        var text = UiaTextTestSupport.TextOf(Create(LayoutWidth));
        var range = text.DocumentRange.FindText("Second", false, false);
        range.ExpandToEnclosingUnit(TextUnit.Paragraph);
        var last = range.GetText(-1);
        var moved = range.Move(TextUnit.Paragraph, -1);

        await Assert.That(last).IsEqualTo(SecondParagraph);
        await Assert.That(moved).IsEqualTo(-1);
        await Assert.That(range.GetText(-1)).IsEqualTo(FirstParagraph);
    }

    /// <summary>A range of the pattern selects text of the editor, and the selection of the editor is the selection range.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectionRoundTrips()
    {
        var box = Create(LayoutWidth);
        var text = UiaTextTestSupport.TextOf(box);
        text.DocumentRange.FindText(World, false, false).Select();
        var selected = box.Selection.Text;
        box.SelectAll();

        await Assert.That(selected).IsEqualTo(World);
        await Assert.That(UiaTextTestSupport.SelectedText(text)).IsEqualTo(FirstParagraph + SecondParagraph);
    }

    /// <summary>A line of a wrapped paragraph is a unit.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LinesFollowTheWrapping()
    {
        var text = UiaTextTestSupport.TextOf(Create(NarrowWidth));
        var range = text.DocumentRange.FindText("wor", false, false);
        range.ExpandToEnclosingUnit(TextUnit.Line);
        var second = range.GetText(-1);
        _ = range.Move(TextUnit.Line, -1);

        await Assert.That(second).StartsWith(World);
        await Assert.That(range.GetText(-1)).IsEqualTo("Hello ");
    }

    /// <summary>The rectangles of a range follow the characters, and the paragraphs are below each other.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BoundingRectanglesFollowTheCharacters()
    {
        var text = UiaTextTestSupport.TextOf(Create(LayoutWidth));
        var word = text.DocumentRange.FindText(World, false, false).GetBoundingRectangles();
        var second = text.DocumentRange.FindText("Second", false, false).GetBoundingRectangles();

        await Assert.That(word.Length).IsEqualTo(NumbersPerRectangle);
        await Assert.That(word[2]).IsEqualTo(SecondWordLength * Em);
        await Assert.That(word[3]).IsGreaterThan(0);
        await Assert.That(second[1]).IsGreaterThan(word[1]);
        await Assert.That(word[0]).IsEqualTo(second[0] + (BeforeSecondWord * Em));
    }

    /// <summary>A point over a character gives the range there.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RangeFromPointFindsTheWord()
    {
        var box = Create(LayoutWidth);
        var rectangle = box.GetCharacterRect(InsideSecondWord);
        var range = UiaTextTestSupport.TextOf(box).RangeFromPoint(new(rectangle.X + 1, rectangle.Y + 1));
        range.ExpandToEnclosingUnit(TextUnit.Word);

        await Assert.That(range.GetText(-1)).StartsWith(World);
    }

    /// <summary>The visible range of an editor that is large enough is the whole text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheVisibleRangeCoversTheText()
    {
        var ranges = UiaTextTestSupport.TextOf(Create(LayoutWidth)).GetVisibleRanges();

        await Assert.That(ranges.Length).IsEqualTo(1);
        await Assert.That(ranges[0].GetText(-1)).IsEqualTo(FirstParagraph + SecondParagraph);
    }

    /// <summary>An element of the text that has a peer is a child of the range, has a range, and encloses the text inside it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildrenAreTheElementsWithPeers()
    {
        var document = UiaTextTestSupport.Doc(UiaTextTestSupport.Para(new Run("see "), new Hyperlink(new Run(LinkText)) { NavigateUri = new("https://example.com/") }, new Run(" now")));
        var box = new RichTextBox(document) { FontSize = Em, BorderThickness = default, Padding = default };
        UiaTextTestSupport.Layout(box, LayoutWidth, LayoutHeight);
        var text = UiaTextTestSupport.TextOf(box);
        var children = text.DocumentRange.GetChildren();
        var linkRange = text.DocumentRange.FindText(LinkText, false, false);
        var enclosing = linkRange.GetEnclosingElement();
        var other = text.DocumentRange.FindText("see", false, false).GetEnclosingElement();

        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(text.RangeFromChild(children[0]).GetText(-1)).IsEqualTo(LinkText);
        await Assert.That(enclosing).IsSameReferenceAs(children[0]);
        await Assert.That(other).IsNotSameReferenceAs(children[0]);
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(box)!.GetChildren().Count).IsEqualTo(1);
    }

    /// <summary>A change of the text and of the selection raise the events of the text pattern.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextAndSelectionChangesRaiseTheEvents()
    {
        var box = Create(LayoutWidth);
        _ = UiaTextTestSupport.TextOf(box);
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);

        box.AppendText("!");
        var afterText = recorder.Events.Contains(AutomationEvents.TextPatternOnTextChanged);
        recorder.Events.Clear();
        box.SelectAll();

        await Assert.That(afterText).IsTrue();
        await Assert.That(recorder.Events).Contains(AutomationEvents.TextPatternOnTextSelectionChanged);
    }

    /// <summary>Creates an arranged editor of two paragraphs.</summary>
    /// <param name="width">The width of the layout.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox Create(double width)
    {
        var document = UiaTextTestSupport.Doc(UiaTextTestSupport.Para(new Run(FirstWords)), UiaTextTestSupport.Para(new Run(SecondParagraph)));
        var box = new RichTextBox(document) { FontSize = Em, BorderThickness = default, Padding = default };
        UiaTextTestSupport.Layout(box, width, LayoutHeight);
        return box;
    }
}
#endif

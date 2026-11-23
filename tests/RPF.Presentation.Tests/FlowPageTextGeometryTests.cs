// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the geometry of the UI Automation text pattern for the pages of flow document viewers and for the mask of a password box.</summary>
[NotInParallel]
public sealed class FlowPageTextGeometryTests
{
    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The width of the layout.</summary>
    private const double LayoutWidth = 400;

    /// <summary>The height of the layout.</summary>
    private const double LayoutHeight = 300;

    /// <summary>The height of a layout that holds a few lines.</summary>
    private const double ShortHeight = 80;

    /// <summary>The number of values of one bounding rectangle.</summary>
    private const int NumbersPerRectangle = 4;

    /// <summary>The inset of the mask of a password box.</summary>
    private const double MaskInset = 4;

    /// <summary>The largest difference of two sizes that count as equal.</summary>
    private const double Tolerance = 0.001;

    /// <summary>The width of a page that holds a few lines.</summary>
    private const double PageWidth = 300;

    /// <summary>The height of a page that holds a few lines.</summary>
    private const double PageHeight = 100;

    /// <summary>The number of characters before the second word.</summary>
    private const int SixCharacters = 6;

    /// <summary>The length of the second word.</summary>
    private const int FiveCharacters = 5;

    /// <summary>The number of words of the long text.</summary>
    private const int LongWords = 400;

    /// <summary>The number of characters of a long password.</summary>
    private const int LongPassword = 40;

    /// <summary>The number of characters before the point in the mask.</summary>
    private const int ThreeCharacters = 3;

    /// <summary>The number of characters of a range of the mask.</summary>
    private const int TwoCharacters = 2;

    /// <summary>The place of a point in the mask, in characters: nearer to the edge after the third character.</summary>
    private const double PointInCharacters = 3.2;

    /// <summary>The width of a password box that shows twelve characters.</summary>
    private const double NarrowWidth = 120;

    /// <summary>The factor from a size to its half.</summary>
    private const double Half = 0.5;

    /// <summary>The second word of the text.</summary>
    private const string World = "world";

    /// <summary>The text of the document.</summary>
    private const string Sample = "Hello world";

    /// <summary>The password of the password box.</summary>
    private const string Secret = "secret";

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

    /// <summary>A word on the page of a page viewer has the rectangle of its characters.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AWordOnAPageHasARectangle()
    {
        var viewer = Page(Sample);
        var text = UiaTextTestSupport.TextOf(viewer);
        var hello = text.DocumentRange.FindText("Hello", false, false).GetBoundingRectangles();
        var world = text.DocumentRange.FindText(World, false, false).GetBoundingRectangles();

        await Assert.That(world.Length).IsEqualTo(NumbersPerRectangle);
        await Assert.That(world[3]).IsGreaterThan(0);
        await Assert.That(Math.Abs((world[2] * SixCharacters) - ((world[0] - hello[0]) * FiveCharacters))).IsLessThan(Tolerance);
        await Assert.That(world[1]).IsEqualTo(hello[1]);
    }

    /// <summary>A point over a word gives a range in that word, and a point outside the text of the page is rejected.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APointOnAPageGivesARange()
    {
        var viewer = Page(Sample);
        var text = UiaTextTestSupport.TextOf(viewer);
        var world = text.DocumentRange.FindText(World, false, false).GetBoundingRectangles();
        var inside = new Point(world[0] + (world[2] * Half), world[1] + (world[3] * Half));
        var atPoint = text.RangeFromPoint(inside);
        atPoint.ExpandToEnclosingUnit(TextUnit.Word);

        await Assert.That(atPoint.GetText(-1).Trim()).IsEqualTo(World);
        await Assert.That(() => text.RangeFromPoint(new(-LayoutWidth, -LayoutHeight))).Throws<ArgumentException>();
    }

    /// <summary>The visible range of a page viewer is the text of the page that is shown.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheVisibleRangeIsThePageThatIsShown()
    {
        var viewer = Page(Sample);
        var first = (ITextProvider)UIElementAutomationPeer.CreatePeerForElement(viewer)!.GetPattern(PatternInterface.Text)!;
        var visible = first.GetVisibleRanges();
        var longViewer = Page(LongText(), ShortHeight);
        var longVisible = UiaTextTestSupport.TextOf(longViewer).GetVisibleRanges();
        var all = UiaTextTestSupport.TextOf(longViewer).DocumentRange.GetText(-1);

        await Assert.That(visible.Length).IsEqualTo(1);
        await Assert.That(visible[0].GetText(-1)).IsEqualTo(Sample);
        await Assert.That(longVisible.Length).IsEqualTo(1);
        await Assert.That(longVisible[0].GetText(-1).Length).IsLessThan(all.Length);
        await Assert.That(all.StartsWith(longVisible[0].GetText(-1), StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>The line unit of a page is a visual line, so text of a long paragraph is cut into several lines.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheLineUnitIsAVisualLineOfThePage()
    {
        var viewer = Page(LongText(), ShortHeight);
        var text = UiaTextTestSupport.TextOf(viewer);
        var first = text.DocumentRange.Clone();
        first.MoveEndpointByRange(TextPatternRangeEndpoint.End, first, TextPatternRangeEndpoint.Start);
        first.ExpandToEnclosingUnit(TextUnit.Line);
        var lineText = first.GetText(-1);
        var rectangles = first.GetBoundingRectangles();
        var next = first.Clone();
        _ = next.Move(TextUnit.Line, 1);

        await Assert.That(lineText.Length).IsGreaterThan(0);
        await Assert.That(lineText.Length).IsLessThan(text.DocumentRange.GetText(-1).Length);
        await Assert.That(rectangles.Length).IsEqualTo(NumbersPerRectangle);
        await Assert.That(next.GetBoundingRectangles()[1]).IsGreaterThan(rectangles[1]);
    }

    /// <summary>A range on a page that is not shown has no rectangles, and scrolling it into view goes to its page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ScrollingARangeIntoViewGoesToItsPage()
    {
        var viewer = Page(LongText(), ShortHeight);
        var text = UiaTextTestSupport.TextOf(viewer);
        var last = text.DocumentRange.Clone();
        last.MoveEndpointByRange(TextPatternRangeEndpoint.Start, last, TextPatternRangeEndpoint.End);
        _ = last.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Word, -1);
        var before = last.GetBoundingRectangles().Length;
        var pageBefore = viewer.MasterPageNumber;
        last.ScrollIntoView(true);

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(pageBefore).IsEqualTo(1);
        await Assert.That(viewer.MasterPageNumber).IsGreaterThan(1);
        await Assert.That(last.GetBoundingRectangles().Length).IsGreaterThan(0);
    }

    /// <summary>A reader that shows pages has the geometry of the page that is shown.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APageOfAReaderHasGeometry()
    {
        var reader = new FlowDocumentReader { Document = Document(Sample), ViewingMode = FlowDocumentReaderViewingMode.Page };
        UiaTextTestSupport.Layout(reader, LayoutWidth, LayoutHeight);
        var text = FindText(UIElementAutomationPeer.CreatePeerForElement(reader)!)!;
        var world = text.DocumentRange.FindText(World, false, false).GetBoundingRectangles();

        await Assert.That(world.Length).IsEqualTo(NumbersPerRectangle);
        await Assert.That(world[2]).IsGreaterThan(0);
        await Assert.That(text.GetVisibleRanges()[0].GetText(-1)).IsEqualTo(Sample);
    }

    /// <summary>The characters of a password box have the rectangles of their mask, and the rectangles follow the characters.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePasswordMaskHasRectangles()
    {
        var box = PasswordBoxOf(Secret);
        var text = UiaTextTestSupport.TextOf(box);
        var range = text.DocumentRange.Clone();
        range.MoveEndpointByRange(TextPatternRangeEndpoint.End, range, TextPatternRangeEndpoint.Start);
        _ = range.Move(TextUnit.Character, 1);
        _ = range.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, 1);
        var rectangles = range.GetBoundingRectangles();

        await Assert.That(rectangles.Length).IsEqualTo(NumbersPerRectangle);
        await Assert.That(rectangles[0]).IsEqualTo(MaskInset + box.Padding.Left + Em);
        await Assert.That(rectangles[2]).IsEqualTo(TwoCharacters * Em);
        await Assert.That(text.DocumentRange.GetBoundingRectangles()[2]).IsEqualTo(Secret.Length * Em);
    }

    /// <summary>A point over the mask gives the offset of the nearest character edge, and no point of the password box reveals the password.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APointOverTheMaskGivesAnOffset()
    {
        var box = PasswordBoxOf(Secret);
        var text = UiaTextTestSupport.TextOf(box);
        var atPoint = text.RangeFromPoint(new(MaskInset + box.Padding.Left + (PointInCharacters * Em), MaskInset + box.Padding.Top + 1));
        atPoint.Select();
        var before = text.DocumentRange.Clone();
        before.MoveEndpointByRange(TextPatternRangeEndpoint.End, text.GetSelection()[0], TextPatternRangeEndpoint.Start);

        await Assert.That(before.GetText(-1).Length).IsEqualTo(ThreeCharacters);
        await Assert.That(text.GetSelection()[0].GetText(-1)).IsEqualTo(string.Empty);
        await Assert.That(atPoint.GetText(-1)).IsEqualTo(string.Empty);
    }

    /// <summary>The visible range of a password box that is too narrow for its mask is the part of the mask in view.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheVisibleRangeOfAMaskIsThePartInView()
    {
        FrameworkElementFactory host = new(typeof(ScrollViewer)) { Name = "PART_ContentHost" };
        var box = new PasswordBox { Password = new('x', LongPassword), FontSize = Em, Template = new(typeof(PasswordBox)) { VisualTree = host } };
        _ = box.ApplyTemplate();
        UiaTextTestSupport.Layout(box, NarrowWidth, LayoutHeight);
        var visible = UiaTextTestSupport.TextOf(box).GetVisibleRanges();

        await Assert.That(visible.Length).IsEqualTo(1);
        await Assert.That(visible[0].GetText(-1).Length).IsGreaterThan(0);
        await Assert.That(visible[0].GetText(-1).Length).IsLessThan(LongPassword);
    }

    /// <summary>A text block raises the text changed event when its text changes, and a flow document that a page viewer shows does too.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContentChangesRaiseTheTextChangedEvent()
    {
        var block = new TextBlock { Text = Sample, FontSize = Em };
        UiaTextTestSupport.Layout(block, LayoutWidth, LayoutHeight);
        _ = UiaTextTestSupport.TextOf(block);
        var run = new Run(Sample);
        var document = UiaTextTestSupport.Doc(UiaTextTestSupport.Para(run));
        document.FontSize = Em;
        FlowDocumentPageViewer viewer = new() { Document = document };
        UiaTextTestSupport.Layout(viewer, LayoutWidth, LayoutHeight);
        _ = UiaTextTestSupport.TextOf(viewer);
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = RPF.Presentation.Automation.AutomationPeerObservers.Register(recorder);

        block.Text = "changed";
        var afterBlock = Count(recorder);
        recorder.Events.Clear();
        run.Text = "changed too";
        var afterDocument = Count(recorder);

        await Assert.That(afterBlock).IsGreaterThan(0);
        await Assert.That(afterDocument).IsGreaterThan(0);
    }

    /// <summary>Finds the text pattern that a peer or one of the peers below it offers.</summary>
    /// <param name="peer">The peer.</param>
    /// <returns>The pattern, or null when no peer offers one.</returns>
    private static ITextProvider? FindText(AutomationPeer peer)
    {
        if (peer.GetPattern(PatternInterface.Text) is ITextProvider text)
        {
            return text;
        }

        foreach (var child in peer.GetChildren())
        {
            if (FindText(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Counts the text changed events that were recorded.</summary>
    /// <param name="recorder">The recorder.</param>
    /// <returns>The number of events.</returns>
    private static int Count(UiaTextTestSupport.EventRecorder recorder)
    {
        var count = 0;
        foreach (var raised in recorder.Events)
        {
            if (raised == AutomationEvents.TextPatternOnTextChanged)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Creates a text that fills several lines of a page.</summary>
    /// <returns>The text.</returns>
    private static string LongText() => string.Join(' ', Enumerable.Repeat("word", LongWords));

    /// <summary>Creates a document of one paragraph.</summary>
    /// <param name="content">The text of the paragraph.</param>
    /// <returns>The document.</returns>
    private static FlowDocument Document(string content)
    {
        var document = UiaTextTestSupport.Doc(UiaTextTestSupport.Para(new Run(content)));
        document.FontSize = Em;
        return document;
    }

    /// <summary>Lays out a page viewer that shows a document.</summary>
    /// <param name="content">The text of the document.</param>
    /// <param name="height">The height of the layout.</param>
    /// <returns>The viewer.</returns>
    private static FlowDocumentPageViewer Page(string content, double height = LayoutHeight)
    {
        var document = Document(content);
        if (height < LayoutHeight)
        {
            document.PageWidth = PageWidth;
            document.PageHeight = PageHeight;
        }

        FlowDocumentPageViewer viewer = new() { Document = document };
        UiaTextTestSupport.Layout(viewer, LayoutWidth, height);
        return viewer;
    }

    /// <summary>Lays out a password box.</summary>
    /// <param name="password">The password.</param>
    /// <returns>The box.</returns>
    private static PasswordBox PasswordBoxOf(string password)
    {
        var box = new PasswordBox { Password = password, FontSize = Em };
        UiaTextTestSupport.Layout(box, LayoutWidth, LayoutHeight);
        return box;
    }
}
#endif

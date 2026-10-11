// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that content elements that a text host shows, such as the hyperlinks of a text block, a rich text box and the flow document
/// viewers, are stops of the tab order and of the directional navigation, as in WPF.
/// </summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class KeyboardNavigationContentTests
{
    /// <summary>The font size, which is the advance of one character and the height of a line.</summary>
    private const double Em = 10;

    /// <summary>The width of the text host.</summary>
    private const double HostWidth = 300;

    /// <summary>The height of a box that shows a few lines.</summary>
    private const double BoxHeight = 40;

    /// <summary>The width and height of the hosted viewers.</summary>
    private const double ViewerExtent = 400;

    /// <summary>The number of paragraphs that fill more than a box.</summary>
    private const int ManyParagraphs = 30;

    /// <summary>The number of tab stops that are visited to find the links of a viewer.</summary>
    private const int ProbedStops = 10;

    /// <summary>The tab index that puts a link first.</summary>
    private const int FirstIndex = 1;

    /// <summary>The tab index that puts a link second.</summary>
    private const int SecondIndex = 2;

    /// <summary>The address the test links navigate to.</summary>
    private const string LinkAddress = "https://example.com/";

    /// <summary>The address the test links navigate to, as a URI.</summary>
    private static readonly Uri LinkUri = new(LinkAddress);

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics and clears focus.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
        _ = Keyboard.Focus(null);
    }

    /// <summary>Restores the text metrics and clears focus.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previous;
    }

    /// <summary>Hyperlink of WPF: a hyperlink can take focus by default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HyperlinkIsFocusableByDefault() => await Assert.That(new Hyperlink().Focusable).IsTrue();

    /// <summary>GetNextTab of WPF: Tab moves through the hyperlinks of a text block in the order of the text, between the stops around it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabMovesThroughTheLinksOfATextBlock()
    {
        var (panel, _, first, second) = CreateTextBlockPanel();
        var before = (Button)panel.Children[0];
        var after = (Button)panel.Children[^1];
        _ = before.Focus();

        _ = Press(Key.Tab);
        var onFirst = Keyboard.FocusedElement;
        _ = Press(Key.Tab);
        var onSecond = Keyboard.FocusedElement;
        _ = Press(Key.Tab);
        var onAfter = Keyboard.FocusedElement;

        await Assert.That(onFirst).IsSameReferenceAs(first);
        await Assert.That(onSecond).IsSameReferenceAs(second);
        await Assert.That(onAfter).IsSameReferenceAs(after);
    }

    /// <summary>GetPrevTab of WPF: Shift+Tab moves back through the hyperlinks, and the key is marked handled when focus moved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftTabMovesBackThroughTheLinksOfATextBlock()
    {
        var (panel, _, first, second) = CreateTextBlockPanel();
        var after = (Button)panel.Children[^1];
        _ = after.Focus();

        _ = Press(Key.Tab, ModifierKeys.Shift);
        var onSecond = Keyboard.FocusedElement;
        var key = Press(Key.Tab, ModifierKeys.Shift);
        var onFirst = Keyboard.FocusedElement;

        await Assert.That(onSecond).IsSameReferenceAs(second);
        await Assert.That(onFirst).IsSameReferenceAs(first);
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>GetNextTab of WPF: the tab index of a content element orders it among the other stops.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabIndexOrdersTheLinksOfATextBlock()
    {
        var (panel, _, first, second) = CreateTextBlockPanel();
        var after = (Button)panel.Children[^1];
        KeyboardNavigation.SetTabIndex(first, SecondIndex);
        KeyboardNavigation.SetTabIndex(second, FirstIndex);
        _ = after.Focus();

        _ = Press(Key.Tab);
        var onSecond = Keyboard.FocusedElement;
        _ = Press(Key.Tab);
        var onFirst = Keyboard.FocusedElement;

        await Assert.That(onSecond).IsSameReferenceAs(second);
        await Assert.That(onFirst).IsSameReferenceAs(first);
    }

    /// <summary>IsTabStop of WPF: a content element that is disabled, not focusable or not a tab stop is skipped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinksThatAreNotTabStopsAreSkipped()
    {
        var (panel, _, first, second) = CreateTextBlockPanel();
        var before = (Button)panel.Children[0];
        var after = (Button)panel.Children[^1];
        first.IsEnabled = false;
        KeyboardNavigation.SetIsTabStop(second, false);
        _ = before.Focus();

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(after);

        second.Focusable = false;
        KeyboardNavigation.SetIsTabStop(second, true);
        _ = before.Focus();
        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(after);
    }

    /// <summary>GetNextInDirection of WPF: an arrow key moves between the links of a line of text by the rectangles the host gives them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrowKeysMoveBetweenTheLinksOfALineOfText()
    {
        var (_, _, first, second) = CreateTextBlockPanel();
        _ = Keyboard.Focus(first);

        var right = Press(first, Key.Right);
        var onSecond = Keyboard.FocusedElement;
        var left = Press(second, Key.Left);
        var onFirst = Keyboard.FocusedElement;

        await Assert.That(right.Handled).IsTrue();
        await Assert.That(onSecond).IsSameReferenceAs(second);
        await Assert.That(left.Handled).IsTrue();
        await Assert.That(onFirst).IsSameReferenceAs(first);
    }

    /// <summary>PredictFocus of WPF: a content element predicts the next element in a direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PredictFocusOfALinkFindsTheLinkOnItsRight()
    {
        var (_, _, first, second) = CreateTextBlockPanel();

        await Assert.That(first.PredictFocus(FocusNavigationDirection.Right)).IsSameReferenceAs(second);
    }

    /// <summary>GetNextTab of WPF: the links of a read-only rich text box that enables its document are stops after the box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinksOfAReadOnlyRichTextBoxWithItsDocumentEnabledAreTabStops()
    {
        var (box, link) = CreateRichTextBox(isDocumentEnabled: true);
        _ = box.Focus();

        _ = Press(Key.Tab);
        var onLink = Keyboard.FocusedElement;
        _ = Press(Key.Tab, ModifierKeys.Shift);
        var onBox = Keyboard.FocusedElement;

        await Assert.That(onLink).IsSameReferenceAs(link);
        await Assert.That(onBox).IsSameReferenceAs(box);
    }

    /// <summary>IsTabStop of WPF: the document of a rich text box that does not enable it is disabled, so its links are no stops.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinksOfARichTextBoxWithoutItsDocumentEnabledAreNoTabStops()
    {
        var (box, link) = CreateRichTextBox(isDocumentEnabled: false);
        _ = box.Focus();

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsNotSameReferenceAs(link);
    }

    /// <summary>The style of WPF: a text box has no tab navigation inside it, so the links of its document are no stops until the box allows it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinksOfARichTextBoxThatDoesNotTabIntoItsDocumentAreNoTabStops()
    {
        var (box, link) = CreateRichTextBox(isDocumentEnabled: true, tabIntoDocument: false);
        _ = box.Focus();

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsNotSameReferenceAs(link);
    }

    /// <summary>BringIntoView of WPF: moving focus to a link that is scrolled out of the view of a rich text box scrolls it into view.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabToALinkOutOfViewScrollsTheBox()
    {
        var document = new FlowDocument { FontSize = Em, PagePadding = new(0) };
        for (var index = 0; index < ManyParagraphs; index++)
        {
            document.Blocks.Add(new Paragraph(new Run("text")) { Margin = new(0) });
        }

        var link = new Hyperlink(new Run("link")) { NavigateUri = new(LinkAddress) };
        document.Blocks.Add(new Paragraph(link) { Margin = new(0) });
        var box = new RichTextBox(document) { IsDocumentEnabled = true, IsReadOnly = true, Width = HostWidth, Height = BoxHeight };
        KeyboardNavigation.SetTabNavigation(box, KeyboardNavigationMode.Continue);
        _ = Aero2ButtonThemeTests.Host(box);
        box.UpdateLayout();
        _ = box.Focus();
        var before = box.VerticalOffset;

        _ = Press(Key.Tab);
        box.UpdateLayout();

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(link);
        await Assert.That(before).IsEqualTo(0);
        await Assert.That(box.VerticalOffset).IsGreaterThan(0);
    }

    /// <summary>GetNextTab of WPF: the links of the document of a flow document scroll viewer are stops after the viewer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinksOfAFlowDocumentScrollViewerAreTabStops()
    {
        var viewer = HostViewer(new FlowDocumentScrollViewer { Document = CreateFlowDocument() });
        _ = viewer.Focus();

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsTypeOf<Hyperlink>();
        await Assert.That(((Hyperlink)Keyboard.FocusedElement!).NavigateUri).IsEqualTo(LinkUri);
    }

    /// <summary>GetNextTab of WPF: the links on the page of a flow document page viewer are stops, and the text box of the page is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinksOfAFlowDocumentPageViewerAreTabStopsAndItsPageTextBoxIsNot()
    {
        var viewer = HostViewer(new FlowDocumentPageViewer { Document = CreateFlowDocument() });
        _ = viewer.Focus();
        var stops = new List<IInputElement>();

        for (var index = 0; index < ProbedStops; index++)
        {
            _ = Press(Key.Tab);
            stops.Add(Keyboard.FocusedElement!);
        }

        await Assert.That(stops.Exists(static stop => stop is Hyperlink)).IsTrue();
        await Assert.That(stops.Exists(static stop => stop is RichTextBox)).IsFalse();
    }

    /// <summary>Creates a panel with a stop before and after a text block that has plain text and two links.</summary>
    /// <returns>The panel, the text block and the two links.</returns>
    private static (StackPanel Panel, TextBlock Block, Hyperlink First, Hyperlink Second) CreateTextBlockPanel()
    {
        var first = new Hyperlink(new Run("one")) { NavigateUri = new(LinkAddress) };
        var second = new Hyperlink(new Run("two")) { NavigateUri = new(LinkAddress) };
        var block = new TextBlock { FontSize = Em, Width = HostWidth };
        block.Inlines.Add(new Run("ab"));
        block.Inlines.Add(first);
        block.Inlines.Add(new Run("cd"));
        block.Inlines.Add(second);
        var panel = new StackPanel { Background = Brushes.Transparent };
        _ = Stack(panel);
        _ = panel.Children.Add(block);
        _ = Stack(panel);
        panel.Measure(new(Surface, Surface));
        panel.Arrange(new(0, 0, Surface, Surface));
        return (panel, block, first, second);
    }

    /// <summary>Creates a hosted read-only rich text box that shows a document with one link.</summary>
    /// <param name="isDocumentEnabled">Whether the box enables its document.</param>
    /// <param name="tabIntoDocument">Whether the box lets Tab enter its document, which the style of a text box does not as in WPF.</param>
    /// <returns>The box and the link.</returns>
    private static (RichTextBox Box, Hyperlink Link) CreateRichTextBox(bool isDocumentEnabled, bool tabIntoDocument = true)
    {
        var link = new Hyperlink(new Run("link")) { NavigateUri = new(LinkAddress) };
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("ab"));
        paragraph.Inlines.Add(link);
        var box = new RichTextBox(new FlowDocument(paragraph) { FontSize = Em }) { IsDocumentEnabled = isDocumentEnabled, IsReadOnly = true, Width = HostWidth, Height = BoxHeight };
        KeyboardNavigation.SetTabNavigation(box, tabIntoDocument ? KeyboardNavigationMode.Continue : KeyboardNavigationMode.None);
        _ = Aero2ButtonThemeTests.Host(box);
        box.UpdateLayout();
        return (box, link);
    }

    /// <summary>Creates a flow document with a lead and a link.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument CreateFlowDocument()
    {
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("ab"));
        paragraph.Inlines.Add(new Hyperlink(new Run("link")) { NavigateUri = new(LinkAddress) });
        return new(paragraph) { FontSize = Em, PagePadding = new(0) };
    }

    /// <summary>Hosts a viewer in a sized grid and lays it out.</summary>
    /// <typeparam name="T">The type of the viewer.</typeparam>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The viewer in its host.</returns>
    private static T HostViewer<T>(T viewer)
        where T : Control
    {
        var host = new Grid { Width = ViewerExtent, Height = ViewerExtent };
        _ = host.Children.Add(viewer);
        _ = viewer.ApplyTemplate();
        host.Measure(new(ViewerExtent, ViewerExtent));
        host.Arrange(new(0, 0, ViewerExtent, ViewerExtent));
        host.UpdateLayout();
        host.InvalidateMeasure();
        host.UpdateLayout();
        return viewer;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a pointer over text reaches the content elements of a text block: hit testing, hover state, enter and leave, routed events, click and cursor.</summary>
[NotInParallel]
public sealed class ContentPointerInputTests
{
    /// <summary>The font size, which is the advance of one character and the height of a line.</summary>
    private const double Em = 10;

    /// <summary>The size of the layout area of the test elements.</summary>
    private const double Extent = 200;

    /// <summary>The height of the rich text box.</summary>
    private const double BoxHeight = 40;

    /// <summary>The address the test links navigate to.</summary>
    private const string LinkAddress = "https://example.com/";

    /// <summary>A point over the plain text, the first two characters.</summary>
    private static readonly Point OverPlain = new(5, 5);

    /// <summary>A point over the text of the link, the characters after the plain text.</summary>
    private static readonly Point OverLink = new(25, 5);

    /// <summary>A point inside the text block that no character covers.</summary>
    private static readonly Point OverNothing = new(150, 5);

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

    /// <summary>The input hit test of the text block and of its parent finds the inline under the point and the text block elsewhere.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputHitTestReturnsTheInlineUnderThePoint()
    {
        var (panel, block, plain, link) = Create();
        await Assert.That(block.InputHitTest(OverPlain)).IsSameReferenceAs(plain);
        await Assert.That(ContainingLink(block.InputHitTest(OverLink))).IsSameReferenceAs(link);
        await Assert.That(ContainingLink(panel.InputHitTest(OverLink))).IsSameReferenceAs(link);
        await Assert.That(block.InputHitTest(OverNothing)).IsSameReferenceAs(block);
    }

    /// <summary>A disabled text block is not asked for its content, so the hit test finds the text block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisabledHostIsNotAskedForItsContent()
    {
        var (_, block, _, _) = Create();
        block.IsEnabled = false;
        await Assert.That(block.InputHitTest(OverLink)).IsSameReferenceAs(block);
    }

    /// <summary>The mouse device reports the content element under the pointer as the element it is directly over.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectlyOverIsTheContentUnderThePointer()
    {
        var (_, block, plain, link) = Create();
        block.DispatchPointerMoved(OverPlain);
        await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(plain);
        block.DispatchPointerMoved(OverLink);
        await Assert.That(ContainingLink(Mouse.DirectlyOver)).IsSameReferenceAs(link);
        block.DispatchPointerMoved(OverNothing);
        await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(block);
    }

    /// <summary>The mouse over states of the content and of its chain follow the pointer, and the position is relative to the host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HoverStateFollowsTheContentChain()
    {
        var (_, block, plain, link) = Create();
        block.DispatchPointerMoved(OverLink);
        var over = (ContentElement)Mouse.DirectlyOver!;
        await Assert.That(over.IsMouseDirectlyOver).IsTrue();
        await Assert.That(link.IsMouseOver).IsTrue();
        await Assert.That(link.IsMouseDirectlyOver).IsFalse();
        await Assert.That(block.IsMouseOver).IsTrue();
        await Assert.That(block.IsMouseDirectlyOver).IsFalse();
        await Assert.That(plain.IsMouseOver).IsFalse();
        await Assert.That(Mouse.GetPosition(block)).IsEqualTo(OverLink);
        block.DispatchPointerMoved(OverPlain);
        await Assert.That(link.IsMouseOver).IsFalse();
        await Assert.That(over.IsMouseDirectlyOver).IsFalse();
        await Assert.That(plain.IsMouseDirectlyOver).IsTrue();
        await Assert.That(plain.IsMouseOver).IsTrue();
        await Assert.That(block.IsMouseOver).IsTrue();
    }

    /// <summary>Leave is raised on the elements the pointer left deepest first, and enter on the elements it entered outermost first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterAndLeaveAreRaisedInOrder()
    {
        var (_, block, plain, link) = Create();
        var events = new List<string>();
        block.MouseEnter += (_, _) => events.Add("block enter");
        block.MouseLeave += (_, _) => events.Add("block leave");
        plain.MouseEnter += (_, _) => events.Add("plain enter");
        plain.MouseLeave += (_, _) => events.Add("plain leave");
        link.MouseEnter += (_, _) => events.Add("link enter");
        link.MouseLeave += (_, _) => events.Add("link leave");
        var run = (ContentElement)link.Inlines.FirstInline!;
        run.MouseEnter += (_, _) => events.Add("run enter");
        run.MouseLeave += (_, _) => events.Add("run leave");
        block.DispatchPointerMoved(OverPlain);
        await Assert.That(string.Join(",", events)).IsEqualTo("block enter,plain enter");
        events.Clear();
        block.DispatchPointerMoved(OverLink);
        await Assert.That(string.Join(",", events)).IsEqualTo("plain leave,link enter,run enter");
        events.Clear();
        block.DispatchPointerMoved(OverNothing);
        await Assert.That(string.Join(",", events)).IsEqualTo("run leave,link leave");
    }

    /// <summary>The theme style shows the link red while the pointer is over it and in its normal color after it left.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkIsRedUnderThePointerInATextBlock()
    {
        var (_, block, _, link) = Create();
        await Assert.That(link.Foreground).IsSameReferenceAs(SystemColors.HotTrackBrush);
        block.DispatchPointerMoved(OverLink);
        await Assert.That(link.Foreground).IsSameReferenceAs(Brushes.Red);
        block.DispatchPointerMoved(OverPlain);
        await Assert.That(link.Foreground).IsSameReferenceAs(SystemColors.HotTrackBrush);
    }

    /// <summary>The link of a rich text box is blue under the pointer, as its document style says, and in its normal color after the pointer left.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkIsBlueUnderThePointerInARichTextBox()
    {
        var link = new Hyperlink(new Run("link")) { NavigateUri = new(LinkAddress) };
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("ab"));
        paragraph.Inlines.Add(link);
        var box = new RichTextBox(new FlowDocument(paragraph)) { IsDocumentEnabled = true, IsReadOnly = true, Width = Extent, Height = BoxHeight };
        _ = Aero2ButtonThemeTests.Host(box);
        box.UpdateLayout();
        var normal = link.Foreground;
        var rectangle = box.GetCharacterRect("ab".Length);
        box.DispatchPointerMoved(new(rectangle.X + 1, rectangle.Y + 1));
        await Assert.That(link.IsMouseOver).IsTrue();
        await Assert.That(link.Foreground).IsSameReferenceAs(Brushes.Blue);
        box.DispatchPointerMoved(new(rectangle.X - Em, rectangle.Y + 1));
        await Assert.That(link.IsMouseOver).IsFalse();
        await Assert.That(link.Foreground).IsSameReferenceAs(normal);
    }

    /// <summary>A press on the link of a read-only rich text box goes to the link through the routed events: it starts no selection, and the release over the link requests navigation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressOnTheLinkOfARichTextBoxClicksItWithoutSelecting()
    {
        var link = new Hyperlink(new Run("link")) { NavigateUri = new(LinkAddress) };
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("ab"));
        paragraph.Inlines.Add(link);
        var box = new RichTextBox(new FlowDocument(paragraph)) { IsDocumentEnabled = true, IsReadOnly = true, Width = Extent, Height = BoxHeight };
        _ = Aero2ButtonThemeTests.Host(box);
        box.UpdateLayout();
        Uri? requested = null;
        box.AddHandler(Hyperlink.RequestNavigateEvent, (System.Windows.Navigation.RequestNavigateEventHandler)((_, e) =>
        {
            requested = e.Uri;
            e.Handled = true;
        }));
        var rectangle = box.GetCharacterRect("ab".Length);
        var over = new Point(rectangle.X + 1, rectangle.Y + 1);
        box.DispatchPointerMoved(over);
        box.DispatchPointerPressed(over);
        await Assert.That(box.Selection.IsEmpty).IsTrue();
        box.DispatchPointerMoved(new(rectangle.X + Em + Em, rectangle.Y + 1));
        box.DispatchPointerReleased(over);
        await Assert.That(box.Selection.IsEmpty).IsTrue();
        await Assert.That(requested).IsEqualTo(new(LinkAddress));
    }

    /// <summary>Removing the content under the pointer raises leave on it and ends its mouse over state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovingTheContentUnderThePointerLeaves()
    {
        var (_, block, _, link) = Create();
        var left = 0;
        link.MouseLeave += (_, _) => left++;
        block.DispatchPointerMoved(OverLink);
        await Assert.That(link.IsMouseOver).IsTrue();
        _ = block.Inlines.Remove(link);
        await Assert.That(link.IsMouseOver).IsFalse();
        await Assert.That(left).IsEqualTo(1);
        await Assert.That(block.IsMouseOver).IsTrue();
        await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(block);
    }

    /// <summary>Removing the text host from the visual tree leaves the content and the host, and the pointer is then over what is found again at its position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovingTheHostLeavesTheContentAndTheHost()
    {
        var (panel, block, _, link) = Create();
        var events = new List<string>();
        link.MouseLeave += (_, _) => events.Add("link");
        block.MouseLeave += (_, _) => events.Add("block");
        panel.MouseLeave += (_, _) => events.Add("panel");
        block.DispatchPointerMoved(OverLink);
        panel.Children.Remove(block);
        await Assert.That(string.Join(",", events)).IsEqualTo("link,block");
        await Assert.That((link.IsMouseOver, block.IsMouseOver, panel.IsMouseOver)).IsEqualTo((false, false, true));
        await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(panel);
    }

    /// <summary>A wheel turn over text is raised with the content under the pointer as its source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WheelOverTextHasTheContentAsSource()
    {
        var (panel, block, _, link) = Create();
        object? source = null;
        panel.MouseWheel += (_, e) => source = e.OriginalSource;
        block.DispatchMouseWheel(OverLink, 1);
        await Assert.That(ContainingLink(source)).IsSameReferenceAs(link);
    }

    /// <summary>The link of a document in a flow document scroll viewer is under the pointer, which reaches it through the rich text box of the viewer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkInAFlowDocumentScrollViewerIsUnderThePointer()
    {
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("ab"));
        paragraph.Inlines.Add(new Hyperlink(new Run("link")) { NavigateUri = new(LinkAddress) });
        var viewer = new FlowDocumentScrollViewer { Document = new(paragraph), Width = Extent, Height = BoxHeight };
        _ = Aero2ButtonThemeTests.Host(viewer);
        viewer.UpdateLayout();
        var host = FindBox(viewer)!;
        var rectangle = host.GetCharacterRect("ab".Length);
        var point = host.TranslatePoint(new(rectangle.X + 1, rectangle.Y + 1), viewer);
        viewer.DispatchPointerMoved(point);
        var link = ContainingLink(Mouse.DirectlyOver);
        await Assert.That(link).IsNotNull();
        await Assert.That(link!.IsMouseOver).IsTrue();
        await Assert.That(viewer.IsMouseOver).IsTrue();
    }

    /// <summary>Mouse events over text have the content element as their source and route up through the text block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MouseEventsHaveTheContentAsSourceAndReachTheHost()
    {
        var (panel, block, _, link) = Create();
        object? linkSource = null;
        object? blockSource = null;
        object? panelSource = null;
        var order = new List<string>();
        link.MouseMove += (_, e) =>
        {
            linkSource = e.OriginalSource;
            order.Add("link");
        };
        block.MouseMove += (_, e) =>
        {
            blockSource = e.OriginalSource;
            order.Add("block");
        };
        panel.MouseMove += (_, e) =>
        {
            panelSource = e.OriginalSource;
            order.Add("panel");
        };
        block.DispatchPointerMoved(OverLink);
        await Assert.That(ContainingLink(linkSource)).IsSameReferenceAs(link);
        await Assert.That(blockSource).IsSameReferenceAs(linkSource);
        await Assert.That(panelSource).IsSameReferenceAs(linkSource);
        await Assert.That(string.Join(",", order)).IsEqualTo("link,block,panel");
    }

    /// <summary>A press and release over a link raise its click and request navigation, and the link holds the capture in between.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClickOnALinkRaisesClickAndNavigation()
    {
        var (_, block, _, link) = Create();
        link.NavigateUri = new(LinkAddress);
        Uri expected = new(LinkAddress);
        var clicks = 0;
        Uri? requested = null;
        link.Click += (_, _) => clicks++;
        link.RequestNavigate += (_, e) =>
        {
            requested = e.Uri;
            e.Handled = true;
        };
        block.DispatchPointerMoved(OverLink);
        block.DispatchPointerPressed(OverLink);
        await Assert.That(Mouse.Captured).IsSameReferenceAs(link);
        await Assert.That(clicks).IsEqualTo(0);
        block.DispatchPointerReleased(OverLink);
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(requested).IsEqualTo(expected);
    }

    /// <summary>Releasing the button away from the link does not click it; the captured link stays under the pointer until the capture ends, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReleasingAwayFromTheLinkDoesNotClick()
    {
        var (_, block, _, link) = Create();
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        block.DispatchPointerMoved(OverLink);
        block.DispatchPointerPressed(OverLink);
        block.DispatchPointerMoved(OverNothing);
        await Assert.That(link.IsMouseOver).IsTrue();
        block.DispatchPointerReleased(OverNothing);
        await Assert.That(link.IsMouseOver).IsFalse();
        await Assert.That(clicks).IsEqualTo(0);
        await Assert.That(link.IsMouseCaptured).IsFalse();
    }

    /// <summary>Ending a capture asks the elements under the pointer again, so that the content under it takes the mouse over state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReleasingTheCaptureUpdatesTheHoverState()
    {
        var (_, block, plain, link) = Create();
        block.DispatchPointerMoved(OverNothing);
        _ = Mouse.Capture(plain);
        block.DispatchPointerMoved(OverLink);
        await Assert.That(plain.IsMouseCaptured).IsTrue();
        await Assert.That(link.IsMouseOver).IsFalse();
        _ = Mouse.Capture(null);
        await Assert.That(link.IsMouseOver).IsTrue();
        await Assert.That(plain.IsMouseCaptured).IsFalse();
    }

    /// <summary>The window shows the hand cursor of the theme style over an enabled link and the arrow elsewhere.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowShowsTheHandCursorOverALink()
    {
        var shown = await CursorHostScenario.Run(static host =>
        {
            var (panel, block, _, link) = Create();
            var window = new Window { Width = Extent, Height = Extent, Content = panel };
            window.Show();
            block.DispatchPointerMoved(OverPlain);
            var plain = host.Last;
            block.DispatchPointerMoved(OverLink);
            var over = host.Last;
            link.IsEnabled = false;
            var disabled = host.Last;
            link.IsEnabled = true;
            block.DispatchPointerMoved(OverNothing);
            var away = host.Last;
            window.Close();
            return (plain, over, disabled, away);
        });
        await Assert.That(shown.plain).IsEqualTo(CursorType.Arrow);
        await Assert.That(shown.over).IsEqualTo(CursorType.Hand);
        await Assert.That(shown.disabled).IsEqualTo(CursorType.Arrow);
        await Assert.That(shown.away).IsEqualTo(CursorType.Arrow);
    }

    /// <summary>The cursor and forced cursor of a framework content element are honoured: the cursor of the content wins, and a parent forces its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentCursorAndForcedCursorAreHonoured()
    {
        var shown = await CursorHostScenario.Run(static host =>
        {
            var (panel, block, plain, _) = Create();
            var window = new Window { Width = Extent, Height = Extent, Content = panel };
            window.Show();
            plain.Cursor = Cursors.IBeam;
            block.DispatchPointerMoved(OverPlain);
            var content = host.Last;
            block.Cursor = Cursors.Wait;
            block.DispatchPointerMoved(OverNothing);
            var parent = host.Last;
            block.ForceCursor = true;
            block.DispatchPointerMoved(OverPlain);
            var forced = host.Last;
            window.Close();
            return (content, parent, forced);
        });
        await Assert.That(shown.content).IsEqualTo(CursorType.IBeam);
        await Assert.That(shown.parent).IsEqualTo(CursorType.Wait);
        await Assert.That(shown.forced).IsEqualTo(CursorType.Wait);
    }

    /// <summary>Finds the rich text box that shows the document inside a visual tree.</summary>
    /// <param name="parent">The root of the search.</param>
    /// <returns>The rich text box, or null when the tree has none.</returns>
    private static RichTextBox? FindBox(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is RichTextBox box)
            {
                return box;
            }

            if (FindBox(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Finds the hyperlink that contains a content element.</summary>
    /// <param name="element">The element, or null.</param>
    /// <returns>The hyperlink, or null when the element is in none.</returns>
    private static Hyperlink? ContainingLink(object? element)
    {
        for (var current = element as DependencyObject; current is not null; current = LogicalTreeHelper.GetParent(current))
        {
            if (current is Hyperlink link)
            {
                return link;
            }
        }

        return null;
    }

    /// <summary>Creates a panel with a text block with the plain text and the link, and lays it out.</summary>
    /// <returns>The panel, the text block, the plain run and the link.</returns>
    private static (StackPanel Panel, TextBlock Block, Run Plain, Hyperlink Link) Create()
    {
        var plain = new Run("ab");
        var link = new Hyperlink(new Run("link"));
        var block = new TextBlock { FontSize = Em, Width = Extent };
        block.Inlines.Add(plain);
        block.Inlines.Add(link);

        // A panel takes the pointer only where it draws a background, as in WPF.
        var panel = new StackPanel { Background = Brushes.Transparent };
        _ = panel.Children.Add(block);
        panel.Measure(new(Extent, Extent));
        panel.Arrange(new(0, 0, Extent, Extent));
        return (panel, block, plain, link);
    }
}
#endif

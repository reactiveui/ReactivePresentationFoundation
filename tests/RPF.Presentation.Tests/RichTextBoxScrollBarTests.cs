// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the scroll viewer of the template of a rich text box shows the scroll bars and scrolls the document.</summary>
[NotInParallel]
public sealed class RichTextBoxScrollBarTests
{
    /// <summary>The editor width.</summary>
    private const double EditorWidth = 100;

    /// <summary>The editor height.</summary>
    private const double EditorHeight = 60;

    /// <summary>The width of an overflowing embedded visual.</summary>
    private const double WideChildWidth = 240;

    /// <summary>The height of a single-line embedded visual.</summary>
    private const double ShortChildHeight = 20;

    /// <summary>The height of a vertically overflowing embedded visual.</summary>
    private const double TallChildHeight = 180;

    /// <summary>The expanded editor width.</summary>
    private const double ExpandedWidth = 400;

    /// <summary>The expanded editor height.</summary>
    private const double ExpandedHeight = 300;

    /// <summary>The width that overflows only after the vertical scroll bar took its room.</summary>
    private const double CrossAxisChildWidth = 90;

    /// <summary>The number that splits a width in half.</summary>
    private const double Halves = 2;

    /// <summary>The text of a document that does not overflow.</summary>
    private const string ShortText = "short";

    /// <summary>The name of the vertical scroll bar of the scroll viewer.</summary>
    private const string VerticalBarName = "PART_VerticalScrollBar";

    /// <summary>The document used for vertical overflow.</summary>
    private const string OverflowText = "one\r\ntwo\r\nthree\r\nfour\r\nfive\r\nsix\r\nseven\r\neight";

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurements.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new ScrollTextMeasurer();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The automatic vertical scroll bar appears only when the document overflows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoVisibilityShowsTheScrollBarOnlyForOverflow()
    {
        var shortEditor = Create(ShortText, ScrollBarVisibility.Auto, ScrollBarVisibility.Hidden);
        var longEditor = Create(OverflowText, ScrollBarVisibility.Auto, ScrollBarVisibility.Hidden);
        var shortHost = Host(shortEditor);
        var longHost = Host(longEditor);
        await Assert.That(shortHost.ComputedVerticalScrollBarVisibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(longHost.ComputedVerticalScrollBarVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(longHost.ViewportWidth).IsLessThan(shortHost.ViewportWidth);
        await Assert.That(longHost.ExtentHeight).IsGreaterThan(longHost.ViewportHeight);
    }

    /// <summary>Visible scroll bars show on both axes even for a short document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisibleVisibilityShowsBothBarsWithoutOverflow()
    {
        var editor = Create(ShortText, ScrollBarVisibility.Visible, ScrollBarVisibility.Visible);
        var host = Host(editor);
        var hidden = Host(Create(ShortText, ScrollBarVisibility.Hidden, ScrollBarVisibility.Hidden));
        await Assert.That(host.ComputedVerticalScrollBarVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(host.ComputedHorizontalScrollBarVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(host.ViewportWidth).IsLessThan(hidden.ViewportWidth);
        await Assert.That(host.ViewportHeight).IsLessThan(hidden.ViewportHeight);
    }

    /// <summary>Hidden and disabled axes show no scroll bar and leave the full viewport to the document.</summary>
    /// <param name="visibility">The scrollbar visibility.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ScrollBarVisibility.Hidden)]
    [Arguments(ScrollBarVisibility.Disabled)]
    public async Task NonVisibleAxesShowNoScrollBars(ScrollBarVisibility visibility)
    {
        var editor = Create(OverflowText, visibility, visibility);
        var host = Host(editor);
        var origin = RichTextBoxTestViews.Origin(editor);
        await Assert.That(host.ComputedVerticalScrollBarVisibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(host.ComputedHorizontalScrollBarVisibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(host.ViewportWidth).IsEqualTo(EditorWidth - origin.X - origin.X);
        await Assert.That(host.ViewportHeight).IsEqualTo(EditorHeight - origin.Y - origin.Y);
        editor.ScrollToVerticalOffset(double.MaxValue);
        if (visibility == ScrollBarVisibility.Disabled)
        {
            await Assert.That(editor.VerticalOffset).IsEqualTo(0);
        }
        else
        {
            await Assert.That(editor.VerticalOffset).IsGreaterThan(0);
        }
    }

    /// <summary>The scroll bars are not part of the document, so they have no document position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollBarsHaveNoDocumentPosition()
    {
        var editor = Create(OverflowText, ScrollBarVisibility.Visible, ScrollBarVisibility.Visible);
        var view = RichTextBoxTestViews.View(editor);
        var bar = (UIElement)Host(editor).Template!.FindName(VerticalBarName, Host(editor))!;
        var onBar = bar.TranslatePoint(new(bar.RenderSize.Width / Halves, 1), editor);
        var onText = view.TranslatePoint(new(1, 1), editor);
        await Assert.That(editor.GetPositionFromPoint(onBar, false)).IsNull();
        await Assert.That(editor.GetPositionFromPoint(onText, false)).IsNotNull();
    }

    /// <summary>Paging the scroll viewer changes the scroll position while preserving the document selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerticalPagingPreservesSelection()
    {
        var editor = Create(OverflowText, ScrollBarVisibility.Visible, ScrollBarVisibility.Hidden);
        editor.SelectAll();
        var selected = editor.Selection.Text;
        var caret = editor.CaretPosition;
        editor.ScrollToVerticalOffset(0);
        var host = Host(editor);
        host.PageDown();
        editor.UpdateLayout();
        var paged = editor.VerticalOffset;
        host.PageUp();
        editor.UpdateLayout();
        await Assert.That(paged).IsEqualTo(host.ViewportHeight);
        await Assert.That(editor.VerticalOffset).IsEqualTo(0);
        await Assert.That(editor.Selection.Text).IsEqualTo(selected);
        await Assert.That(editor.CaretPosition.CompareTo(caret)).IsEqualTo(0);
    }

    /// <summary>Pressing the track of the vertical scroll bar pages the document without changing the selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressingTheTrackPagesTheDocument()
    {
        var editor = Create(OverflowText, ScrollBarVisibility.Visible, ScrollBarVisibility.Hidden);
        editor.SelectAll();
        var selected = editor.Selection.Text;
        var host = Host(editor);
        var bar = (ScrollBar)host.Template!.FindName(VerticalBarName, host)!;
        bar.Track!.IncreaseRepeatButton!.DispatchPointerPressed(new(1, 1));
        bar.Track.IncreaseRepeatButton.DispatchPointerReleased(new(1, 1));
        editor.UpdateLayout();
        await Assert.That(editor.VerticalOffset).IsGreaterThan(0);
        await Assert.That(host.VerticalOffset).IsEqualTo(editor.VerticalOffset);
        await Assert.That(editor.Selection.Text).IsEqualTo(selected);
    }

    /// <summary>Scrolling beyond the document clamps the offset, and paging along the other axis works the same way.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollingClampsAtBothEnds()
    {
        var editor = CreateInline(new(WideChildWidth, ShortChildHeight), ScrollBarVisibility.Hidden, ScrollBarVisibility.Visible);
        editor.SelectAll();
        var selected = editor.Selection.Text;
        var host = Host(editor);
        editor.ScrollToHorizontalOffset(double.MaxValue);
        var maximum = editor.HorizontalOffset;
        host.PageLeft();
        editor.UpdateLayout();
        var back = editor.HorizontalOffset;
        host.ScrollToHorizontalOffset(-WideChildWidth);
        editor.UpdateLayout();
        await Assert.That(maximum).IsEqualTo(editor.ExtentWidth - editor.ViewportWidth);
        await Assert.That(back).IsEqualTo(maximum - host.ViewportWidth);
        await Assert.That(editor.HorizontalOffset).IsEqualTo(0);
        await Assert.That(editor.Selection.Text).IsEqualTo(selected);
    }

    /// <summary>Document shrink, viewport growth, and disabling axes remove obsolete offsets.</summary>
    /// <param name="change">The change that removes overflow.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("document")]
    [Arguments("resize")]
    [Arguments("policy")]
    public async Task RemovingOverflowClampsBothOffsets(string change)
    {
        var editor = CreateInline(new(WideChildWidth, TallChildHeight), ScrollBarVisibility.Visible, ScrollBarVisibility.Visible);
        editor.ScrollToHorizontalOffset(double.MaxValue);
        editor.ScrollToVerticalOffset(double.MaxValue);
        await Assert.That(editor.HorizontalOffset).IsGreaterThan(0);
        await Assert.That(editor.VerticalOffset).IsGreaterThan(0);
        var size = new Size(EditorWidth, EditorHeight);
        if (change == "document")
        {
            editor.Document = new(new Paragraph(new Run("a")));
        }
        else if (change == "resize")
        {
            size = new(ExpandedWidth, ExpandedHeight);
        }
        else if (change == "policy")
        {
            editor.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            editor.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        }

        editor.Measure(size);
        editor.Arrange(new(0, 0, size.Width, size.Height));
        editor.UpdateLayout();
        await Assert.That(editor.HorizontalOffset).IsEqualTo(0);
        await Assert.That(editor.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>The scroll bars of a disabled editor are disabled.</summary>
    /// <param name="vertical">Whether to look at the vertical scroll bar.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DisabledEditorDisablesTheScrollBars(bool vertical)
    {
        var editor = CreateInline(new(WideChildWidth, TallChildHeight), ScrollBarVisibility.Visible, ScrollBarVisibility.Visible);
        var host = Host(editor);
        var bar = (UIElement)host.Template!.FindName(vertical ? VerticalBarName : "PART_HorizontalScrollBar", host)!;
        var enabled = bar.IsEnabled;
        editor.IsEnabled = false;
        await Assert.That(enabled).IsTrue();
        await Assert.That(bar.IsEnabled).IsFalse();
    }

    /// <summary>Vertical overflow creates horizontal overflow after the vertical scroll bar took its room.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoVisibilityResolvesCrossAxisOverflow()
    {
        var editor = CreateInline(new(CrossAxisChildWidth, EditorHeight), ScrollBarVisibility.Auto, ScrollBarVisibility.Auto);
        ((Paragraph)editor.Document.Blocks.FirstBlock).Inlines.Add(new Run("a"));
        editor.UpdateLayout();
        var host = Host(editor);
        await Assert.That(host.ComputedVerticalScrollBarVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(host.ComputedHorizontalScrollBarVisibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>Gets the scroll viewer that hosts the document.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The scroll viewer.</returns>
    private static ScrollViewer Host(RichTextBox editor)
    {
        editor.UpdateLayout();
        return (ScrollViewer)editor.Template!.FindName(RichTextBoxTestViews.ContentHostName, editor)!;
    }

    /// <summary>Creates an editor containing an inline visual with fixed desired dimensions.</summary>
    /// <param name="size">The visual dimensions.</param>
    /// <param name="vertical">The vertical visibility.</param>
    /// <param name="horizontal">The horizontal visibility.</param>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox CreateInline(Size size, ScrollBarVisibility vertical, ScrollBarVisibility horizontal) =>
        Arrange(new(new FlowDocument(new Paragraph(new InlineUIContainer(new FixedSizeChild(size))))), vertical, horizontal);

    /// <summary>Creates an arranged editor with explicit axis visibility.</summary>
    /// <param name="text">The document text.</param>
    /// <param name="vertical">The vertical visibility.</param>
    /// <param name="horizontal">The horizontal visibility.</param>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox Create(string text, ScrollBarVisibility vertical, ScrollBarVisibility horizontal) =>
        Arrange(new(new FlowDocument(new Paragraph(new Run(text)))), vertical, horizontal);

    /// <summary>Sets the axis visibility of an editor and lays it out.</summary>
    /// <param name="editor">The editor.</param>
    /// <param name="vertical">The vertical visibility.</param>
    /// <param name="horizontal">The horizontal visibility.</param>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox Arrange(RichTextBox editor, ScrollBarVisibility vertical, ScrollBarVisibility horizontal)
    {
        editor.VerticalScrollBarVisibility = vertical;
        editor.HorizontalScrollBarVisibility = horizontal;
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        return editor;
    }

    /// <summary>Measures each character independently of installed fonts.</summary>
    private sealed class ScrollTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Provides fixed embedded visual dimensions independently of available width.</summary>
    /// <param name="size">The desired dimensions.</param>
    private sealed class FixedSizeChild(Size size) : UIElement
    {
        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => size;
    }
}

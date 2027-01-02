// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;
using static RPF.Presentation.Tests.FlowRandomDocuments;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the pages of documents that hold a user interface element inside their text: the page shows the element at the size it reports, and a repagination keeps
/// the layout of the blocks whose elements report the size they had, the way it does for block containers.
/// </summary>
[NotInParallel]
public sealed class FlowInlineContainerPaginationTests
{
    /// <summary>The number of paragraphs of the long document.</summary>
    private const int Paragraphs = 30;

    /// <summary>The number of lines of a paragraph of the long document.</summary>
    private const int ParagraphLines = 2;

    /// <summary>The number of letters that the first lines of the long document use.</summary>
    private const int LettersInUse = 20;

    /// <summary>The index of a paragraph near the end of the long document, counted after the paragraph with the element.</summary>
    private const int NearTheEnd = 28;

    /// <summary>The index of a paragraph in the middle of the long document.</summary>
    private const int Middle = 12;

    /// <summary>The width of the element.</summary>
    private const double ElementWidth = 30;

    /// <summary>The height of the element.</summary>
    private const double ElementHeight = 20;

    /// <summary>The factor by which an element grows.</summary>
    private const int Taller = 2;

    /// <summary>The text that an edit puts in the first run of a paragraph.</summary>
    private const string Replacement = "zzzzzzzzzzzzzzzzzzzz";

    /// <summary>The character that stands for an element in the text of a document.</summary>
    private const char ObjectCharacter = '\uFFFC';

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A page shows the element of an inline container at the size it reports, at the place of its character.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APageShowsAnInlineElementAtItsSize()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var paragraph = TextParagraph("ab");
        paragraph.Inlines.Add(new InlineUIContainer(element));
        paragraph.Inlines.Add(new Run("cd"));
        var paginator = Paginate(Document(paragraph), HundredWide, FourLinePage);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);
        var rect = host.GetCharacterRect(FlowInternals.GetPlainText(host.Document).IndexOf(ObjectCharacter, StringComparison.Ordinal));

        await Assert.That(rect.Width).IsEqualTo(ElementWidth);
        await Assert.That(VisualTreeHelper.GetParent(element)).IsNotNull();
        var expected = new Size(ElementWidth, ElementHeight);
        await Assert.That(element.RenderSize).IsEqualTo(expected);
    }

    /// <summary>Two pages that show the same element settle: the page that was laid out last keeps it, and the other page does not take it back.</summary>
    /// <param name="inline">Whether the element lies in the text instead of a block container.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TwoPagesThatShowTheSameElementSettle(bool inline)
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        Block block = inline ? new Paragraph(new InlineUIContainer(element)) : new BlockUIContainer(element);
        var document = Document(block);
        using var first = Paginate(document, HundredWide, FourLinePage).GetPage(0);
        var firstView = (UIElement)VisualTreeHelper.GetParent(element)!;
        using var second = Paginate(document, HundredWide, FourLinePage).GetPage(0);
        var secondView = (UIElement)VisualTreeHelper.GetParent(element)!;
        element.UpdateLayout();

        await Assert.That(ReferenceEquals(firstView, secondView)).IsFalse();
        await Assert.That(VisualTreeHelper.GetParent(element)).IsSameReferenceAs(secondView);
        await Assert.That(firstView.IsMeasureValid).IsTrue();
        await Assert.That(secondView.IsMeasureValid).IsTrue();
    }

    /// <summary>A transfer inside a detach callback leaves the original view measured.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedPageElementTransfersKeepTheOriginalViewMeasured()
    {
        var first = new DetachCallbackChild { Height = ElementHeight * Taller };
        var second = new SizedChild(new(ElementWidth, ElementHeight * Taller));
        var document = Document(new BlockUIContainer(first), new BlockUIContainer(second));
        using var original = Paginate(document, HundredWide, FourLinePage * Taller).GetPage(0);
        var originalView = (UIElement)VisualTreeHelper.GetParent(first)!;
        originalView.UpdateLayout();
        await Assert.That(VisualTreeHelper.GetParent(second)).IsSameReferenceAs(originalView);
        await Assert.That(originalView.IsMeasureValid).IsTrue();

        var nestedPaginator = Fresh(document);
        var nestedPages = new List<DocumentPage>();
        first.Detached = () => nestedPages.Add(nestedPaginator.GetPage(1));
        try
        {
            using var next = Fresh(document).GetPage(0);
            await Assert.That(nestedPages.Count).IsEqualTo(1);
            await Assert.That(VisualTreeHelper.GetParent(second)).IsNotNull();
            await Assert.That(ReferenceEquals(VisualTreeHelper.GetParent(second), originalView)).IsFalse();
            await Assert.That(originalView.IsMeasureValid).IsTrue();
        }
        finally
        {
            first.Detached = null;
            foreach (var page in nestedPages)
            {
                page.Dispose();
            }
        }
    }

    /// <summary>A throwing parent callback leaves the released element out of the old view's arrangement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AThrowingPageElementTransferStopsArrangingTheReleasedElement()
    {
        var element = new DetachCallbackChild { Height = ElementHeight };
        var document = Document(new BlockUIContainer(element));
        var paginator = Paginate(document, HundredWide, FourLinePage);
        using var original = paginator.GetPage(0);
        var originalView = (UIElement)VisualTreeHelper.GetParent(element)!;
        originalView.UpdateLayout();
        element.Detached = static () => throw new InvalidOperationException("Detach callback");

        await Assert.That(() =>
        {
            using var page = paginator.GetPage(0);
        }).Throws<InvalidOperationException>();
        await Assert.That(VisualTreeHelper.GetParent(element)).IsNull();
        await Assert.That(originalView.IsMeasureValid).IsTrue();

        element.InvalidateArrange();
        originalView.Arrange(new(originalView.RenderSize));
        await Assert.That(element.IsArrangeValid).IsFalse();
    }

    /// <summary>An edit after a paragraph with an inline element keeps the editor and lays out only the edited block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditAfterAnInlineElementLaysOutOnlyTheEditedBlock()
    {
        var document = Long(new SizedChild(new(ElementWidth, ElementHeight)));
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, NearTheEnd, Replacement);
        var hosts = FlowInternals.DocumentHostCount;
        var blocks = FlowInternals.LaidOutBlockCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.DocumentHostCount - hosts).IsEqualTo(0);
        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsEqualTo(NearTheEnd);
        await Assert.That(FlowInternals.LaidOutBlockCount - blocks).IsEqualTo(1);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document)));
    }

    /// <summary>An edit before a paragraph with an inline element takes that paragraph after the edit at its new place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditBeforeAnInlineElementTakesTheBlocksAfterIt()
    {
        var document = Long(null);
        ParagraphAt(document, Middle + 1).Inlines.Add(new InlineUIContainer(new SizedChild(new(ElementWidth, ElementHeight))));
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, Middle, Replacement);
        var blocks = FlowInternals.LaidOutBlockCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.LaidOutBlockCount - blocks).IsEqualTo(1);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document)));
    }

    /// <summary>An inline element that reports another size without a change of the document is measured again, so the pages are those of a full pagination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnInlineElementThatChangedItsSizeIsLaidOutAgain()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var document = Long(element);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        element.Resize(new(ElementWidth, ElementHeight * Taller));
        SetText(document, NearTheEnd, Replacement);

        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document)));
    }

    /// <summary>An inline element after an edit that reports another size is not taken over at its new place, so the pages are those of a full pagination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnInlineElementAfterTheEditThatChangedItsSizeIsLaidOutAgain()
    {
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        var document = Long(null);
        ParagraphAt(document, Middle + 1).Inlines.Add(new InlineUIContainer(element));
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        element.Resize(new(ElementWidth, ElementHeight * Taller));
        SetText(document, Middle, Replacement);

        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document)));
    }

    /// <summary>Gets the paginator of a document that is paginated from scratch.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The paginator.</returns>
    private static DocumentPaginator Fresh(FlowDocument document)
    {
        var paginator = FlowInternals.CreateFreshPaginator(document);
        paginator.PageSize = new(HundredWide, FourLinePage);
        return paginator;
    }

    /// <summary>Creates a document of paragraphs of two lines each, with a paragraph that holds an element at the second place.</summary>
    /// <param name="element">The element, or null for no paragraph with an element.</param>
    /// <returns>The document.</returns>
    private static FlowDocument Long(UIElement? element)
    {
        var document = Document();
        for (var index = 0; index < Paragraphs; index++)
        {
            document.Blocks.Add(LinesParagraph(ParagraphLines, (char)('a' + (index % LettersInUse))));
        }

        if (element is not null)
        {
            var holder = TextParagraph("ab");
            holder.Inlines.Add(new InlineUIContainer(element));
            holder.Inlines.Add(new Run("cd"));
            document.Blocks.InsertBefore(BlockAt(document, 1), holder);
        }

        return document;
    }

    /// <summary>Invokes a test callback after detaching from its visual parent.</summary>
    private sealed class DetachCallbackChild : FrameworkElement
    {
        /// <summary>Gets or sets the one-shot callback to invoke on detach.</summary>
        internal Action? Detached { get; set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            base.OnVisualParentChanged(oldParent);
            if (oldParent is not null && VisualTreeHelper.GetParent(this) is null)
            {
                var callback = Detached;
                Detached = null;
                callback?.Invoke();
            }
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks structural effects of replacing text inside a paragraph.</summary>
public sealed class TextRangeStructuralReplacementTests
{
    /// <summary>Text in the unrelated paragraph.</summary>
    private const string AfterText = "after";

    /// <summary>Tolerance for font size comparisons.</summary>
    private const double FontSizeTolerance = 0.001;

    /// <summary>Multiline replacement keeps the original nested owners and unrelated siblings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultilineReplacementPreservesNestedBlocksAndSiblings()
    {
        const int ExpectedInnerBlockCount = 4;
        var result = await OnSta(static () =>
        {
            var before = new Paragraph(new Run("before"));
            var target = new Paragraph(new Run("original"));
            var after = new Paragraph(new Run(AfterText));
            var inner = new Section(before);
            inner.Blocks.Add(target);
            inner.Blocks.Add(after);
            var outer = new Section(inner);
            var outside = new Paragraph(new Run("outside"));
            var document = new FlowDocument(outer);
            document.Blocks.Add(outside);
            var range = new TextRange(target.ContentStart, target.ContentEnd);
            range.Text = "first\nsecond";
            var inserted = target.NextBlock as Paragraph;
            bool owners = ReferenceEquals(document.Blocks.FirstBlock, outer)
                && ReferenceEquals(outer.Blocks.FirstBlock, inner)
                && ReferenceEquals(inner.Parent, outer)
                && ReferenceEquals(target.Parent, inner);
            bool siblings = ReferenceEquals(inner.Blocks.FirstBlock, before)
                && ReferenceEquals(before.NextBlock, target)
                && inserted is not null
                && ReferenceEquals(inserted.NextBlock, after)
                && ReferenceEquals(after.Parent, inner)
                && ReferenceEquals(document.Blocks.LastBlock, outside)
                && ReferenceEquals(outside.Parent, document);
            int blockCount = inner.Blocks.Count;
            string text = range.Text;
            string firstText = new TextRange(target.ContentStart, target.ContentEnd).Text;
            string secondText = inserted is null ? string.Empty : new TextRange(inserted.ContentStart, inserted.ContentEnd).Text;
            GC.KeepAlive(document);
            return (owners, siblings, blockCount, text, firstText, secondText);
        });
        await Assert.That(result.owners).IsTrue();
        await Assert.That(result.siblings).IsTrue();
        await Assert.That(result.blockCount).IsEqualTo(ExpectedInnerBlockCount);
        await Assert.That(result.text).IsEqualTo("first\r\nsecond");
        await Assert.That(result.firstText).IsEqualTo("first");
        await Assert.That(result.secondText).IsEqualTo("second");
    }

    /// <summary>Single-line replacement changes only the selected text in the same paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingleLineReplacementRetainsParagraphAndUnrelatedBlocks()
    {
        const int StartOffset = 2;
        const int EndOffset = 4;
        var result = await OnSta(static () =>
        {
            var run = new Run("abcdef");
            var target = new Paragraph(run);
            var sibling = new Paragraph(new Run("sibling"));
            var section = new Section(target);
            section.Blocks.Add(sibling);
            var document = new FlowDocument(section);
            var range = new TextRange(run.ContentStart.GetPositionAtOffset(StartOffset)!, run.ContentStart.GetPositionAtOffset(EndOffset)!);
            range.Text = "XY";
            bool owners = ReferenceEquals(document.Blocks.FirstBlock, section)
                && ReferenceEquals(section.Blocks.FirstBlock, target)
                && ReferenceEquals(target.Parent, section)
                && ReferenceEquals(section.Blocks.LastBlock, sibling)
                && ReferenceEquals(sibling.Parent, section);
            string paragraphText = new TextRange(target.ContentStart, target.ContentEnd).Text;
            string selectedText = range.Text;
            string siblingText = new TextRange(sibling.ContentStart, sibling.ContentEnd).Text;
            GC.KeepAlive(document);
            return (owners, paragraphText, selectedText, siblingText);
        });
        await Assert.That(result.owners).IsTrue();
        await Assert.That(result.paragraphText).IsEqualTo("abXYef");
        await Assert.That(result.selectedText).IsEqualTo("XY");
        await Assert.That(result.siblingText).IsEqualTo("sibling");
    }

    /// <summary>Verifies selected or collapsed text inside a nested run.</summary>
    /// <param name="collapsed">Whether the selection is collapsed.</param>
    /// <param name="multiline">Whether the replacement contains a paragraph break.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task InteriorRunReplacementPreservesStructure(bool collapsed, bool multiline)
    {
        const int CollapsedOffset = 2;
        const int SelectedEndOffset = 3;
        const double ParagraphFontSize = 23;
        var result = await OnSta(() =>
        {
            var first = new Run("ab") { Foreground = Brushes.Red };
            var middle = new Run("CDEF") { FontWeight = FontWeights.Bold };
            var span = new Span(middle) { FontStyle = FontStyles.Italic };
            var last = new Run("gh") { Foreground = Brushes.Blue };
            var paragraph = new Paragraph(first) { FontSize = ParagraphFontSize };
            paragraph.Inlines.Add(span);
            paragraph.Inlines.Add(last);
            var section = new Section(paragraph);
            var sibling = new Paragraph(new Run(AfterText));
            section.Blocks.Add(sibling);
            var document = new FlowDocument(section);
            var start = middle.ContentStart.GetPositionAtOffset(collapsed ? CollapsedOffset : 1)!;
            var end = middle.ContentStart.GetPositionAtOffset(collapsed ? CollapsedOffset : SelectedEndOffset)!;
            var range = new TextRange(start, end);
            range.Text = multiline ? "X\nY" : "XY";
            bool original = ReferenceEquals(document.Blocks.FirstBlock, section)
                && ReferenceEquals(section.Blocks.FirstBlock, paragraph)
                && ReferenceEquals(paragraph.Inlines.FirstInline, first)
                && ReferenceEquals(first.NextInline, span)
                && ReferenceEquals(span.Inlines.FirstInline, middle)
                && ReferenceEquals(middle.Parent, span)
                && ReferenceEquals(section.Blocks.LastBlock, sibling);
            bool endpoint = ReferenceEquals(range.Start.Parent, middle)
                && range.Start.LogicalDirection == LogicalDirection.Backward
                && range.End.LogicalDirection == LogicalDirection.Forward;
            string rangeText = range.Text;
            string firstText = middle.Text;
            bool trailing = CheckInteriorTrailing(multiline, collapsed, paragraph, last, sibling, range);

            GC.KeepAlive(document);
            return (original, endpoint, rangeText, firstText, trailing);
        });
        await Assert.That(result.original).IsTrue();
        await Assert.That(result.endpoint).IsTrue();
        await Assert.That(result.rangeText).IsEqualTo(multiline ? "X\r\nY" : "XY");
        string expectedText = collapsed ? "CDXYEF" : "CXYF";
        if (multiline)
        {
            expectedText = collapsed ? "CDX" : "CX";
        }

        await Assert.That(result.firstText).IsEqualTo(expectedText);
        await Assert.That(result.trailing).IsTrue();
    }

    /// <summary>Verifies replacement keeps the final run in a multi-inline paragraph.</summary>
    /// <param name="multiline">Whether the replacement contains a paragraph break.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FullParagraphReplacementKeepsFinalRun(bool multiline)
    {
        const double ParagraphFontSize = 23;
        var result = await OnSta(() =>
        {
            var first = new Run("ab") { Foreground = Brushes.Red };
            var middle = new Run("CDEF") { FontWeight = FontWeights.Bold };
            var span = new Span(middle) { FontStyle = FontStyles.Italic };
            var last = new Run("gh") { Foreground = Brushes.Blue };
            var paragraph = new Paragraph(first) { FontSize = ParagraphFontSize };
            paragraph.Inlines.Add(span);
            paragraph.Inlines.Add(last);
            var section = new Section(paragraph);
            var sibling = new Paragraph(new Run(AfterText));
            section.Blocks.Add(sibling);
            var document = new FlowDocument(section);
            var range = new TextRange(paragraph.ContentStart, paragraph.ContentEnd);
            range.Text = multiline ? "X\nY" : "XY";
            bool original = ReferenceEquals(document.Blocks.FirstBlock, section)
                && ReferenceEquals(section.Blocks.FirstBlock, paragraph)
                && ReferenceEquals(paragraph.Inlines.FirstInline, last)
                && ReferenceEquals(last.Parent, paragraph)
                && first.Parent is null && span.Parent is null
                && ReferenceEquals(middle.Parent, span)
                && ReferenceEquals(last.Foreground, Brushes.Blue) && Math.Abs(paragraph.FontSize - ParagraphFontSize) < FontSizeTolerance;
            bool endpoint = ReferenceEquals(range.Start.Parent, last)
                && range.Start.LogicalDirection == LogicalDirection.Backward
                && range.End.LogicalDirection == LogicalDirection.Forward;
            string rangeText = range.Text;
            string firstText = last.Text;
            bool trailing;
            if (multiline)
            {
                var second = paragraph.NextBlock as Paragraph;
                var cloneRun = second?.Inlines.FirstInline as Run;
                trailing = second is not null && cloneRun is not null && !ReferenceEquals(second, paragraph)
                    && !ReferenceEquals(cloneRun, last) && cloneRun.Text == "Y"
                    && ReferenceEquals(cloneRun.Foreground, Brushes.Blue) && Math.Abs(second.FontSize - ParagraphFontSize) < FontSizeTolerance
                    && ReferenceEquals(second.NextBlock, sibling) && ReferenceEquals(range.End.Parent, cloneRun);
            }
            else
            {
                trailing = ReferenceEquals(paragraph.NextBlock, sibling) && ReferenceEquals(range.End.Parent, last);
            }

            GC.KeepAlive(document);
            return (original, endpoint, rangeText, firstText, trailing);
        });
        await Assert.That(result.original).IsTrue();
        await Assert.That(result.endpoint).IsTrue();
        await Assert.That(result.rangeText).IsEqualTo(multiline ? "X\r\nY" : "XY");
        await Assert.That(result.firstText).IsEqualTo(multiline ? "X" : "XY");
        await Assert.That(result.trailing).IsTrue();
    }

    /// <summary>Checks the trailing structure after an interior replacement.</summary>
    /// <param name="multiline">Whether the replacement split the paragraph.</param>
    /// <param name="collapsed">Whether the selection was collapsed.</param>
    /// <param name="paragraph">The original paragraph.</param>
    /// <param name="last">The original trailing run.</param>
    /// <param name="sibling">The following paragraph.</param>
    /// <param name="range">The edited range.</param>
    /// <returns>Whether the trailing structure matches WPF.</returns>
    private static bool CheckInteriorTrailing(
        bool multiline,
        bool collapsed,
        Paragraph paragraph,
        Run last,
        Paragraph sibling,
        TextRange range)
    {
        var middle = (Run)range.Start.Parent!;
        var span = (Span)middle.Parent!;
        if (!multiline)
        {
            return ReferenceEquals(span.NextInline, last)
                && ReferenceEquals(paragraph.NextBlock, sibling) && ReferenceEquals(range.End.Parent, middle);
        }

        var second = paragraph.NextBlock as Paragraph;
        var cloneSpan = second?.Inlines.FirstInline as Span;
        var cloneRun = cloneSpan?.Inlines.FirstInline as Run;
        if (second is null || cloneSpan is null || cloneRun is null)
        {
            return false;
        }

        return CheckSplitIdentities(paragraph, second, cloneSpan, cloneRun, last, sibling, range)
            && CheckSplitFormatting(collapsed, second, cloneSpan, cloneRun);
    }

    /// <summary>Checks preserved trailing objects and new split objects.</summary>
    /// <param name="original">The original paragraph.</param>
    /// <param name="second">The inserted paragraph.</param>
    /// <param name="cloneSpan">The inserted span.</param>
    /// <param name="cloneRun">The inserted run.</param>
    /// <param name="last">The original trailing run.</param>
    /// <param name="sibling">The following paragraph.</param>
    /// <param name="range">The edited range.</param>
    /// <returns>Whether object identities match WPF.</returns>
    private static bool CheckSplitIdentities(
        Paragraph original,
        Paragraph second,
        Span cloneSpan,
        Run cloneRun,
        Run last,
        Paragraph sibling,
        TextRange range)
    {
        var middle = (Run)range.Start.Parent;
        return !ReferenceEquals(second, original) && !ReferenceEquals(cloneSpan, middle.Parent)
            && !ReferenceEquals(cloneRun, middle) && ReferenceEquals(cloneSpan.NextInline, last)
            && ReferenceEquals(last.Parent, second) && ReferenceEquals(second.NextBlock, sibling)
            && ReferenceEquals(range.End.Parent, cloneRun);
    }

    /// <summary>Checks the split paragraph's copied formatting and text.</summary>
    /// <param name="collapsed">Whether the selection was collapsed.</param>
    /// <param name="second">The inserted paragraph.</param>
    /// <param name="span">The inserted span.</param>
    /// <param name="run">The inserted run.</param>
    /// <returns>Whether formatting matches WPF.</returns>
    private static bool CheckSplitFormatting(bool collapsed, Paragraph second, Span span, Run run)
    {
        const double ParagraphFontSize = 23;
        return run.Text == (collapsed ? "YEF" : "YF")
            && run.FontWeight == FontWeights.Bold && span.FontStyle == FontStyles.Italic
            && Math.Abs(second.FontSize - ParagraphFontSize) < FontSizeTolerance;
    }

    /// <summary>Executes document operations on an STA thread when available.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The scenario to execute.</param>
    /// <returns>A task representing the scenario.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Provides callback observations without asserting asynchronously inside synchronous publications.</summary>
public sealed partial class TextBlockAtomicInlineEditingTests
{
    /// <summary>The first explicit formatting value used by split shells.</summary>
    private const double FirstFontSize = 19;

    /// <summary>The tolerance used for inherited and copied formatting comparisons.</summary>
    private const double FormattingTolerance = 0.001;

    /// <summary>The character boundary used for interior splits.</summary>
    private const int SplitOffset = 2;

    /// <summary>The block count after a successful paragraph split.</summary>
    private const int SplitParagraphCount = 2;

    /// <summary>The child count in each nested split shell.</summary>
    private const int SplitShellInlineCount = 2;

    /// <summary>The block count after a second paragraph split.</summary>
    private const int LaterParagraphCount = 3;

    /// <summary>The change count after the later text insertion.</summary>
    private const int TextEditChangeCount = 2;

    /// <summary>The change count after the later paragraph insertion.</summary>
    private const int LaterSplitChangeCount = 3;

    /// <summary>Captures character positions before the first structural mutation.</summary>
    /// <param name="tails">The original run identities.</param>
    /// <returns>One saved character position per original run.</returns>
    private static TextPointer[] CaptureAnchors(CallbackRun[] tails)
    {
        var anchors = new TextPointer[tails.Length];
        for (var index = 0; index < tails.Length; index++)
        {
            anchors[index] = tails[index].ContentStart.GetPositionAtOffset(1)!;
        }

        return anchors;
    }

    /// <summary>Checks inherited context for every original trailing run.</summary>
    /// <param name="tails">The original run identities.</param>
    /// <param name="context">The inherited document context.</param>
    /// <returns>Whether every original run still inherits the document context.</returns>
    private static bool HaveContext(CallbackRun[] tails, object context)
    {
        var valid = true;
        foreach (var tail in tails)
        {
            valid &= ReferenceEquals(tail.DataContext, context);
        }

        return valid;
    }

    /// <summary>Asserts the final nested shell identities and formatting after all ancestor splits.</summary>
    /// <param name="second">The new paragraph.</param>
    /// <param name="owners">The original inner-to-outer formatting spans.</param>
    /// <param name="tails">The original trailing children of each span.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertNestedShells(Paragraph second, Span[] owners, CallbackRun[] tails)
    {
        Inline child = second.Inlines[0];
        for (var index = owners.Length - 1; index >= 0; index--)
        {
            var shell = (Span)child;
            await Assert.That(shell.GetType()).IsEqualTo(owners[index].GetType());
            await Assert.That(shell.FontSize).IsEqualTo(owners[index].FontSize);
            await Assert.That(shell.Inlines.Count).IsEqualTo(SplitShellInlineCount);
            await Assert.That(shell.Inlines[1]).IsSameReferenceAs(tails[index]);
            await Assert.That(owners[index].Inlines.Count).IsEqualTo(1);
            child = shell.Inlines[0];
        }

        await Assert.That(((Run)child).Text).IsEqualTo("cd");
    }

    /// <summary>Asserts observations captured synchronously during parent publication.</summary>
    /// <param name="observations">The snapshots captured inside callbacks.</param>
    /// <param name="count">The expected callback count.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertObservations(List<MoveObservation> observations, int count)
    {
        await Assert.That(observations.Count).IsEqualTo(count);
        foreach (var observation in observations)
        {
            await Assert.That(observation.CompleteGraph).IsTrue();
            await Assert.That(observation.CompleteMove).IsTrue();
            await Assert.That(observation.ContextRetained).IsTrue();
            await Assert.That(observation.AnchorsRetained).IsTrue();
        }
    }

    /// <summary>Reads saved anchors before fresh positions so detached reads cannot be hidden by later resolution.</summary>
    /// <param name="document">The owning document.</param>
    /// <param name="tails">The original trailing runs.</param>
    /// <param name="anchors">The positions captured before splitting.</param>
    /// <returns>Whether every saved anchor still identifies its original character.</returns>
    private static bool HaveLiveAnchors(FlowDocument document, CallbackRun[] tails, TextPointer[] anchors)
    {
        var valid = true;
        for (var index = 0; index < tails.Length; index++)
        {
            var actualOffset = document.ContentStart.GetOffsetToPosition(anchors[index]);
            var actualText = anchors[index].GetTextInRun(LogicalDirection.Forward);
            var fresh = tails[index].ContentStart.GetPositionAtOffset(1)!;
            valid &= actualOffset == document.ContentStart.GetOffsetToPosition(fresh)
                && actualText == tails[index].Text[1..]
                && anchors[index].IsInSameDocument(document.ContentEnd);
        }

        return valid;
    }

    /// <summary>Checks every visible inline list and confirms original characters occur once in the attached tree.</summary>
    /// <param name="document">The owning document.</param>
    /// <param name="first">The retained original run.</param>
    /// <param name="tails">The moved original runs.</param>
    /// <returns>Whether the complete reachable graph has consistent ownership.</returns>
    private static bool HasCompleteGraph(FlowDocument document, Run first, CallbackRun[] tails)
    {
        HashSet<Inline> seen = [];
        var valid = true;
        foreach (var block in document.Blocks)
        {
            valid &= ReferenceEquals(block.Parent, document) && VisitBlock(block, seen);
        }

        foreach (var tail in tails)
        {
            valid &= seen.Contains(tail);
        }

        return valid && seen.Contains(first);
    }

    /// <summary>Visits block containers without flattening away their owners.</summary>
    /// <param name="block">The block to inspect.</param>
    /// <param name="seen">The original inline identities encountered.</param>
    /// <returns>Whether the subtree is consistent.</returns>
    private static bool VisitBlock(Block block, HashSet<Inline> seen)
    {
        if (block is Paragraph paragraph)
        {
            return VisitInlines(paragraph.Inlines, paragraph, seen);
        }

        if (block is not Section section)
        {
            return false;
        }

        var valid = true;
        foreach (var child in section.Blocks)
        {
            valid &= ReferenceEquals(child.Parent, section) && VisitBlock(child, seen);
        }

        return valid;
    }

    /// <summary>Checks ownership and uniqueness recursively for each inline collection.</summary>
    /// <param name="inlines">The committed inline list.</param>
    /// <param name="owner">The expected owner.</param>
    /// <param name="seen">The visited inline identities.</param>
    /// <returns>Whether every child has exactly its collection owner.</returns>
    private static bool VisitInlines(InlineCollection inlines, TextElement owner, HashSet<Inline> seen)
    {
        var valid = true;
        foreach (var inline in inlines)
        {
            valid &= ReferenceEquals(inline.Parent, owner) && seen.Add(inline);
            if (inline is Span span)
            {
                valid &= VisitInlines(span.Inlines, span, seen);
            }
        }

        return valid;
    }

    /// <summary>Checks the completed individual split before later ancestor splits run.</summary>
    /// <param name="tail">The child whose callback is executing.</param>
    /// <param name="previousOwner">The original span or paragraph.</param>
    /// <returns>Whether the retained prefix and attached populated shell are complete.</returns>
    private static bool HasCompleteShellMove(CallbackRun tail, TextElement previousOwner)
    {
        var spanMove = previousOwner is Span previousSpan && tail.Parent is Span shell && HasCompleteSpanMove(tail, previousSpan, shell);
        var paragraphMove = previousOwner is Paragraph previousParagraph && tail.Parent is Paragraph second
            && !ReferenceEquals(previousParagraph, second)
            && previousParagraph.Inlines.Count == 1
            && second.Inlines.Count == 2
            && ReferenceEquals(second.Inlines[1], tail);
        return spanMove || paragraphMove;
    }

    /// <summary>Checks one completed span transfer independently of paragraph transfers.</summary>
    /// <param name="tail">The moved original child.</param>
    /// <param name="previous">The retained original span.</param>
    /// <param name="shell">The attached populated split span.</param>
    /// <returns>Whether both span collections and formatting are committed.</returns>
    private static bool HasCompleteSpanMove(CallbackRun tail, Span previous, Span shell) =>
        !ReferenceEquals(previous, shell)
        && shell.GetType() == previous.GetType()
        && previous.Inlines.Count == 1
        && shell.Inlines.Count == 2
        && ReferenceEquals(shell.Inlines[1], tail)
        && Math.Abs(shell.FontSize - previous.FontSize) < FormattingTolerance;

    /// <summary>Captures callback-visible invariants at one ownership publication.</summary>
    /// <param name="CompleteGraph">Whether every original run is attached exactly once.</param>
    /// <param name="CompleteMove">Whether the complete trailing range is in its populated shell.</param>
    /// <param name="ContextRetained">Whether inherited context is available.</param>
    /// <param name="AnchorsRetained">Whether reads preserve the original characters.</param>
    private readonly record struct MoveObservation(bool CompleteGraph, bool CompleteMove, bool ContextRetained, bool AnchorsRetained);

    /// <summary>Observes public extensibility callbacks only after the initial tree is built.</summary>
    /// <param name="text">The original run content.</param>
    private sealed class CallbackRun(string text) : Run(text)
    {
        /// <summary>Initializes a new instance of the <see cref="CallbackRun"/> class for native editing splits.</summary>
        public CallbackRun()
            : this(string.Empty)
        {
        }

        /// <summary>Gets or sets the callback armed by a test after construction.</summary>
        internal Action? ParentChanged { get; set; }

        /// <inheritdoc/>
        protected override void OnParentChanged()
        {
            base.OnParentChanged();
            ParentChanged?.Invoke();
        }
    }
}

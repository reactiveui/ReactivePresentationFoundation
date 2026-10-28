// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies split publications preserve connected inline ownership and live text anchors.</summary>
public sealed partial class TextBlockAtomicInlineEditingTests
{
    /// <summary>Publishes every paragraph child only after the complete trailing range is attached.</summary>
    /// <param name="offset">The split position in the original run.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(2)]
    [Arguments(4)]
    public async Task ParagraphSplitPublishesCompleteRangeAtEveryRunBoundary(int offset)
    {
        var fixture = new DirectSplitFixture(offset);
        List<MoveObservation> observations = [];
        foreach (var tail in fixture.Tails)
        {
            tail.ParentChanged = () => observations.Add(fixture.Observe());
        }

        var result = fixture.Position.InsertParagraphBreak();
        await AssertObservations(observations, fixture.Tails.Length);
        await Assert.That(fixture.Observe().CompleteMove).IsTrue();
        await Assert.That(result.Paragraph).IsSameReferenceAs(fixture.Document.Blocks[1]);

        // At the leading edge WPF retains the original run in the trailing
        // paragraph and creates an empty copied run in the prefix.
        await Assert.That(fixture.First.Text).IsEqualTo(offset == 0 ? "abcd" : "abcd"[..offset]);
        if (offset == 0)
        {
            await Assert.That(((Paragraph)fixture.Document.Blocks[1]).Inlines[0]).IsSameReferenceAs(fixture.First);
            await Assert.That(((Run)fixture.Paragraph.Inlines[0]).Text).IsEqualTo(string.Empty);
        }
        else
        {
            await Assert.That(fixture.Paragraph.Inlines[0]).IsSameReferenceAs(fixture.First);
        }

        await Assert.That(fixture.Anchors[0].Paragraph).IsSameReferenceAs(result.Paragraph);
        await Assert.That(fixture.Anchors[1].Paragraph).IsSameReferenceAs(result.Paragraph);
    }

    /// <summary>Retains identity, formatting and anchor authority through every supported formatting shell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedFormattingSplitsPublishConnectedCompleteShells()
    {
        var first = new Run("abcd");
        Span[] owners = [new Underline(first), new Italic(), new Bold(), new Span()];
        CallbackRun[] tails = [new("tail0"), new("tail1"), new("tail2"), new("tail3"), new("tail4")];
        for (var index = 0; index < owners.Length; index++)
        {
            owners[index].FontSize = FirstFontSize + index;
            if (index != 0)
            {
                owners[index].Inlines.Add(owners[index - 1]);
            }

            owners[index].Inlines.Add(tails[index]);
        }

        var paragraph = new Paragraph(owners[^1]) { TextAlignment = TextAlignment.Right };
        paragraph.Inlines.Add(tails[^1]);
        var section = new Section(paragraph);
        var context = new object();
        var document = new FlowDocument(section) { DataContext = context };
        var anchors = CaptureAnchors(tails);
        List<MoveObservation> observations = [];
        for (var index = 0; index < tails.Length; index++)
        {
            var tail = tails[index];
            TextElement previousOwner = paragraph;
            if (index < owners.Length)
            {
                previousOwner = owners[index];
            }

            tail.ParentChanged = () => observations.Add(new(
                HasCompleteGraph(document, first, tails),
                HasCompleteShellMove(tail, previousOwner),
                HaveContext(tails, context),
                HaveLiveAnchors(document, tails, anchors)));
        }

        var result = first.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertParagraphBreak();
        await AssertObservations(observations, tails.Length);
        await Assert.That(section.Blocks.Count).IsEqualTo(SplitParagraphCount);
        var second = (Paragraph)section.Blocks[1];
        await Assert.That(result.Paragraph).IsSameReferenceAs(second);
        await Assert.That(second.TextAlignment).IsEqualTo(TextAlignment.Right);
        await Assert.That(second.Inlines[1]).IsSameReferenceAs(tails[^1]);
        await AssertNestedShells(second, owners, tails);
        await Assert.That(first.Text).IsEqualTo("ab");
        await Assert.That(HaveLiveAnchors(document, tails, anchors)).IsTrue();
        foreach (var anchor in anchors)
        {
            await Assert.That(anchor.Paragraph).IsSameReferenceAs(second);
        }
    }

    /// <summary>Attempts every committed publication, preserves the first failure, and permits subsequent edits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingParentPublicationsLeaveCommittedGraphAndUsableDocument()
    {
        var fixture = new DirectSplitFixture(SplitOffset);
        var firstFailure = new InvalidOperationException("first parent publication");
        var secondFailure = new InvalidOperationException("second parent publication");
        var changes = 0;
        fixture.Document.Changed += (_, _) => changes++;
        EventHandler throwingChanged = static (_, _) => throw new InvalidOperationException("document publication");
        fixture.Document.Changed += throwingChanged;
        List<MoveObservation> observations = [];
        fixture.Tails[0].ParentChanged = () =>
        {
            observations.Add(fixture.Observe());
            throw firstFailure;
        };
        fixture.Tails[1].ParentChanged = () =>
        {
            observations.Add(fixture.Observe());
            throw secondFailure;
        };

        var failure = await Assert.That(() => fixture.Position.InsertParagraphBreak()).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(firstFailure);
        await AssertObservations(observations, fixture.Tails.Length);
        await Assert.That(fixture.Observe().CompleteMove).IsTrue();
        await Assert.That(changes).IsEqualTo(1);
        fixture.Document.Changed -= throwingChanged;
        foreach (var tail in fixture.Tails)
        {
            tail.ParentChanged = null;
        }

        fixture.Anchors[0].InsertTextInRun("X");
        await Assert.That(fixture.Tails[0].Text).IsEqualTo("tXail0");
        await Assert.That(changes).IsEqualTo(TextEditChangeCount);
        await Assert.That(fixture.Anchors[1].GetTextInRun(LogicalDirection.Forward)).IsEqualTo("ail1");
        var result = fixture.Tails[1].ContentStart.GetPositionAtOffset(SplitOffset)!.InsertParagraphBreak();
        await Assert.That(fixture.Document.Blocks.Count).IsEqualTo(LaterParagraphCount);
        await Assert.That(result.Paragraph).IsSameReferenceAs(fixture.Document.Blocks[2]);
        await Assert.That(fixture.Tails[1].Text).IsEqualTo("ta");
        await Assert.That(((Run)result.Paragraph!.Inlines[0]).Text).IsEqualTo("il1");
        await Assert.That(changes).IsEqualTo(LaterSplitChangeCount);
    }

    /// <summary>Finishes a failing inner span publication without detaching its later trailing siblings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingNestedPublicationPreservesCommittedInnerSplitAndRemainingCallbacks()
    {
        var first = new Run("abcd");
        CallbackRun[] tails = [new("tail0"), new("tail1")];
        var original = new Underline(first) { FontSize = FirstFontSize };
        foreach (var tail in tails)
        {
            original.Inlines.Add(tail);
        }

        var outer = new Bold(original);
        var paragraph = new Paragraph(outer);
        var context = new object();
        var document = new FlowDocument(paragraph) { DataContext = context };
        var anchors = CaptureAnchors(tails);
        var firstFailure = new InvalidOperationException("nested first publication");
        List<MoveObservation> observations = [];
        foreach (var tail in tails)
        {
            tail.ParentChanged = () =>
            {
                var complete = outer.Inlines.Count == 2
                    && ReferenceEquals(outer.Inlines[0], original)
                    && original.Inlines.Count == 1
                    && outer.Inlines[1] is Underline shell
                    && shell.Inlines.Count == 3
                    && Math.Abs(shell.FontSize - FirstFontSize) < FormattingTolerance
                    && ReferenceEquals(shell.Inlines[1], tails[0])
                    && ReferenceEquals(shell.Inlines[2], tails[1]);
                observations.Add(new(
                    HasCompleteGraph(document, first, tails),
                    complete,
                    HaveContext(tails, context),
                    HaveLiveAnchors(document, tails, anchors)));
                if (!ReferenceEquals(tail, tails[0]))
                {
                    return;
                }

                throw firstFailure;
            };
        }

        var failure = await Assert.That(() => first.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertParagraphBreak()).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(firstFailure);
        await AssertObservations(observations, tails.Length);
        await Assert.That(document.Blocks.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines[0]).IsSameReferenceAs(outer);
        await Assert.That(HaveLiveAnchors(document, tails, anchors)).IsTrue();
        anchors[1].InsertTextInRun("X");
        await Assert.That(tails[1].Text).IsEqualTo("tXail1");
    }
}

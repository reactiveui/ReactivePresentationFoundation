// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native detached text container identity and pointer lifetime.</summary>
[NotInParallel]
public sealed class DetachedTextContainerParityTests
{
    /// <summary>Detached content has its own rooted symbol topology and live text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachedRunAndParagraphExposeBoundaries()
    {
        const int MiddleOffset = 2;
        var observed = await OnSta(static () =>
        {
            var run = new Run("abcd");
            var start = run.ContentStart;
            var end = run.ContentEnd;
            var mid = start.GetPositionAtOffset(MiddleOffset)!;
            var range = new TextRange(start, end);
            var before = (
                Length: start.GetOffsetToPosition(end),
                Forward: start.GetTextInRun(LogicalDirection.Forward),
                StartNull: run.ElementStart.Parent is null,
                EndNull: run.ElementEnd.Parent is null,
                range.Text);
            run.Text = "XYabcd";
            var moved = run.ElementStart.GetOffsetToPosition(mid);
            var after = range.Text;
            var child = new Run("z");
            var paragraph = new Paragraph(child);
            return (before, moved, after, Gap: paragraph.ContentStart.GetOffsetToPosition(child.ContentStart), new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text);
        });
        await Assert.That(observed.before.Length).IsEqualTo("abcd".Length);
        await Assert.That(observed.before.Forward).IsEqualTo("abcd");
        await Assert.That(observed.before.StartNull).IsTrue();
        await Assert.That(observed.before.EndNull).IsTrue();
        await Assert.That(observed.before.Text).IsEqualTo("abcd");
        await Assert.That(observed.moved).IsEqualTo(1);
        await Assert.That(observed.after).IsEqualTo("XYabcd");
        await Assert.That(observed.Gap).IsEqualTo(1);
        await Assert.That(observed.Text).IsEqualTo("z");
    }

    /// <summary>Detached insertion and deletion retain native live-pointer gravity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachedRunEditingRetainsLivePointers()
    {
        const int MiddleOffset = 2;
        var observed = await OnSta(static () =>
        {
            var run = new Run("abcd");
            var backward = run.ContentStart.GetPositionAtOffset(MiddleOffset, LogicalDirection.Backward)!;
            var forward = run.ContentStart.GetPositionAtOffset(MiddleOffset, LogicalDirection.Forward)!;
            var range = new TextRange(run.ContentStart, run.ContentEnd);
            forward.InsertTextInRun("XY");
            var inserted = (run.Text, Backward: run.ContentStart.GetOffsetToPosition(backward), Forward: run.ContentStart.GetOffsetToPosition(forward), Range: range.Text);
            var count = forward.DeleteTextInRun(-1);
            return (inserted, count, run.Text, Backward: run.ContentStart.GetOffsetToPosition(backward), Forward: run.ContentStart.GetOffsetToPosition(forward), Range: range.Text);
        });
        await Assert.That(observed.inserted.Text).IsEqualTo("abXYcd");
        await Assert.That(observed.inserted.Backward).IsEqualTo(MiddleOffset);
        await Assert.That(observed.inserted.Forward).IsEqualTo("abXY".Length);
        await Assert.That(observed.inserted.Range).IsEqualTo("abXYcd");
        await Assert.That(observed.count).IsEqualTo(-1);
        await Assert.That(observed.Text).IsEqualTo("abXcd");
        await Assert.That(observed.Backward).IsEqualTo(MiddleOffset);
        await Assert.That(observed.Forward).IsEqualTo("abX".Length);
        await Assert.That(observed.Range).IsEqualTo("abXcd");
    }

    /// <summary>Checks native pointer and range normalization at every detached root boundary.</summary>
    /// <param name="layout">The detached root type.</param>
    /// <param name="offsets">The native forward, backward, collapsed, start and end offset rows.</param>
    /// <param name="texts">The native suffix and prefix text rows.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("run", "1,1,2,3,5,5;0,0,2,3,4,4;1,1,2,3,5,5;1,1,2,3,5,5;1,1,2,3,4,4", "abc|abc|bc|c||~||a|ab|abc|abc")]
    [Arguments("span", "2,2,2,3,4,7,7,7;0,0,0,3,4,5,5,5;2,2,2,3,4,7,7,7;2,2,2,3,4,7,7,7;2,2,2,3,4,5,5,5", "abc|abc|abc|bc|c|||~|||a|ab|abc|abc|abc")]
    [Arguments("paragraph", "0,2,2,3,4,5,5,7;0,2,2,3,4,5,5,7;0,2,2,3,4,5,5,7;0,2,2,3,4,5,5,7;0,2,2,3,4,5,5,7", "abc\r\n|abc\r\n|abc\r\n|bc\r\n|c\r\n|\r\n|\r\n|~|||a|ab|abc|abc|abc\r\n")]
    public async Task DetachedBoundaryNormalizationMatchesNative(string layout, string offsets, string texts)
    {
        var rows = await OnSta(() => CaptureDetachedBoundaries(layout));
        var groups = offsets.Split(';');
        var expectedForward = Array.ConvertAll(groups[0].Split(','), int.Parse);
        var expectedBackward = Array.ConvertAll(groups[1].Split(','), int.Parse);
        var expectedCollapsed = Array.ConvertAll(groups[2].Split(','), int.Parse);
        var expectedStart = Array.ConvertAll(groups[3].Split(','), int.Parse);
        var expectedEnd = Array.ConvertAll(groups[4].Split(','), int.Parse);
        var textGroups = texts.Split('~');
        var expectedSuffix = textGroups[0].Split('|');
        var expectedPrefix = textGroups[1].Split('|');
        await Assert.That(rows.Count).IsEqualTo(expectedForward.Length);
        for (var index = 0; index < rows.Count; index++)
        {
            await Assert.That(rows[index].Forward).IsEqualTo(expectedForward[index]);
            await Assert.That(rows[index].Backward).IsEqualTo(expectedBackward[index]);
            await Assert.That(rows[index].Collapsed).IsEqualTo(expectedCollapsed[index]);
            await Assert.That(rows[index].Start).IsEqualTo(expectedStart[index]);
            await Assert.That(rows[index].End).IsEqualTo(expectedEnd[index]);
            await Assert.That(rows[index].Suffix).IsEqualTo(expectedSuffix[index]);
            await Assert.That(rows[index].Prefix).IsEqualTo(expectedPrefix[index]);
        }
    }

    /// <summary>Attaching moves content to the destination while old pointers remain in their original empty container.</summary>
    /// <param name="materializeDestination">Whether the destination span already has a pointer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DetachedSpanTransferKeepsContainerIdentity(bool materializeDestination)
    {
        var observed = await OnSta(() =>
        {
            var run = new Run("abc");
            var old = run.ContentStart;
            var oldRange = new TextRange(run.ContentStart, run.ContentEnd);
            var span = new Span();
            var spanBefore = materializeDestination ? span.ContentStart : null;
            span.Inlines.Add(run);
            var current = run.ContentStart;
            var afterAdd = (
                Extent: old.DocumentStart.GetOffsetToPosition(old.DocumentEnd),
                ParentNull: old.Parent is null,
                Same: old.IsInSameDocument(current),
                oldRange.Text,
                DestinationSame: spanBefore?.IsInSameDocument(current),
                SpanSame: span.ContentStart.IsInSameDocument(current));
            _ = span.Inlines.Remove(run);
            var detached = run.ContentStart;
            return (
                afterAdd,
                OldParentIsSpan: current.Parent is Span,
                SameAfterRemoval: current.IsInSameDocument(detached),
                OldExtent: current.DocumentStart.GetOffsetToPosition(current.DocumentEnd),
                NewExtent: detached.DocumentStart.GetOffsetToPosition(detached.DocumentEnd),
                new TextRange(detached, run.ContentEnd).Text);
        });
        const int EmptySpanSymbols = 2;
        const int RunSymbols = 5;
        await Assert.That(observed.afterAdd.Extent).IsEqualTo(0);
        await Assert.That(observed.afterAdd.ParentNull).IsTrue();
        await Assert.That(observed.afterAdd.Same).IsFalse();
        await Assert.That(observed.afterAdd.Text).IsEqualTo(string.Empty);
        await Assert.That(observed.afterAdd.DestinationSame).IsEqualTo(materializeDestination ? true : null);
        await Assert.That(observed.afterAdd.SpanSame).IsTrue();
        await Assert.That(observed.OldParentIsSpan).IsTrue();
        await Assert.That(observed.SameAfterRemoval).IsFalse();
        await Assert.That(observed.OldExtent).IsEqualTo(EmptySpanSymbols);
        await Assert.That(observed.NewExtent).IsEqualTo(RunSymbols);
        await Assert.That(observed.Text).IsEqualTo("abc");
    }

    /// <summary>Removing a run leaves attached pointers in the original document and creates a fresh orphan container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentRemovalCollapsesExistingAnchors()
    {
        const int CollapsedOffset = 9;
        var observed = await OnSta(static () =>
        {
            var run = new Run("abc");
            var paragraph = new Paragraph(new Run("before"));
            var document = new FlowDocument(paragraph);
            paragraph.Inlines.Add(run);
            var saved = run.ContentStart.GetPositionAtOffset(1)!;
            _ = paragraph.Inlines.Remove(run);
            var fresh = run.ContentStart;
            return (
                Parent: ReferenceEquals(saved.Parent, paragraph),
                SameDocument: saved.IsInSameDocument(document.ContentStart),
                SameOrphan: saved.IsInSameDocument(fresh),
                new TextRange(fresh, run.ContentEnd).Text,
                Offset: document.ContentStart.GetOffsetToPosition(saved),
                After: saved.GetTextInRun(LogicalDirection.Forward));
        });
        await Assert.That(observed.Parent).IsTrue();
        await Assert.That(observed.SameDocument).IsTrue();
        await Assert.That(observed.SameOrphan).IsFalse();
        await Assert.That(observed.Text).IsEqualTo("abc");
        await Assert.That(observed.Offset).IsEqualTo(CollapsedOffset);
        await Assert.That(observed.After).IsEqualTo(string.Empty);
    }

    /// <summary>Removed pointers collapse before the same run can be reinserted into its former container.</summary>
    /// <param name="attached">Whether the span belongs to a flow document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RemovedRunPointersDoNotFollowReinsertion(bool attached)
    {
        const int CollapsedOffset = 3;
        const int FreshOffset = 8;
        var observed = await OnSta(() =>
        {
            var run = new Run("bc");
            var span = new Span(new Run("a"));
            span.Inlines.Add(run);
            span.Inlines.Add(new Run("d"));
            if (attached)
            {
                _ = new FlowDocument(new Paragraph(span));
            }

            var backward = run.ContentStart.GetPositionAtOffset(1, LogicalDirection.Backward)!;
            var forward = run.ContentStart.GetPositionAtOffset(1, LogicalDirection.Forward)!;
            _ = span.Inlines.Remove(run);
            span.Inlines.Add(run);
            var root = span.ContentStart;
            return (
                Backward: root.GetOffsetToPosition(backward),
                BackwardParent: ReferenceEquals(backward.Parent, span),
                Forward: root.GetOffsetToPosition(forward),
                ForwardParent: ReferenceEquals(forward.Parent, span),
                Fresh: root.GetOffsetToPosition(run.ContentStart.GetPositionAtOffset(1)!),
                new TextRange(span.ContentStart, span.ContentEnd).Text);
        });
        await Assert.That(observed.Backward).IsEqualTo(CollapsedOffset);
        await Assert.That(observed.BackwardParent).IsTrue();
        await Assert.That(observed.Forward).IsEqualTo(CollapsedOffset);
        await Assert.That(observed.ForwardParent).IsTrue();
        await Assert.That(observed.Fresh).IsEqualTo(FreshOffset);
        await Assert.That(observed.Text).IsEqualTo("adbc");
    }

    /// <summary>Reentrant context callbacks observe collapsed pointers and preserve callback failures.</summary>
    /// <param name="attached">Whether the span belongs to a flow document.</param>
    /// <param name="mode">The callback action.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, "normal")]
    [Arguments(false, "readd")]
    [Arguments(false, "throw")]
    [Arguments(false, "readd-throw")]
    [Arguments(true, "normal")]
    [Arguments(true, "readd")]
    [Arguments(true, "throw")]
    [Arguments(true, "readd-throw")]
    public async Task RemovalCallbacksObserveCollapsedPointers(bool attached, string mode)
    {
        const int CollapsedOffset = 3;
        const int ReentrantEvents = 2;
        var observed = await OnSta(() => CaptureRemovalCallback(attached, mode));
        var readd = mode.StartsWith("readd", StringComparison.Ordinal);
        var throws = mode.EndsWith("throw", StringComparison.Ordinal);
        await Assert.That(observed.Events.Count).IsEqualTo(readd ? ReentrantEvents : 1);
        await Assert.That(observed.Events[0].ParentNull).IsTrue();
        await Assert.That(observed.Events[0].SavedInSpan).IsTrue();
        await Assert.That(observed.Events[0].Offset).IsEqualTo(CollapsedOffset);
        await Assert.That(observed.ExpectedFailure).IsEqualTo(throws);
        await Assert.That(observed.Reattached).IsEqualTo(readd);
        await Assert.That(observed.FinalOffset).IsEqualTo(CollapsedOffset);
        await Assert.That(observed.Text).IsEqualTo(readd ? "adbc" : "ad");
    }

    /// <summary>Captures boundary results without conflating symbols with text offsets.</summary>
    /// <param name="layout">The detached root layout.</param>
    /// <returns>The observed insertion and range positions.</returns>
    private static List<(int Forward, int Backward, int Collapsed, int Start, int End, string Suffix, string Prefix)> CaptureDetachedBoundaries(string layout)
    {
        var run = new Run("abc");
        TextElement root = layout switch { "run" => run, "span" => new Span(run), _ => new Paragraph(run) };
        var first = root.ElementStart;
        var last = root.ElementEnd;
        var rows = new List<(int, int, int, int, int, string, string)>();
        for (var offset = 0; offset <= first.GetOffsetToPosition(last); offset++)
        {
            var position = first.GetPositionAtOffset(offset)!;
            var caret = new TextRange(position, position);
            var after = new TextRange(position, last);
            var before = new TextRange(first, position);
            rows.Add((
                first.GetOffsetToPosition(position.GetInsertionPosition(LogicalDirection.Forward)),
                first.GetOffsetToPosition(position.GetInsertionPosition(LogicalDirection.Backward)),
                first.GetOffsetToPosition(caret.Start),
                first.GetOffsetToPosition(after.Start),
                first.GetOffsetToPosition(before.End),
                after.Text,
                before.Text));
        }

        return rows;
    }

    /// <summary>Captures property callback timing around removal and optional reentry.</summary>
    /// <param name="attached">Whether the span is connected to a document.</param>
    /// <param name="mode">The selected callback action.</param>
    /// <returns>The observations and final state.</returns>
    private static (
        List<(bool ParentNull, bool SavedInSpan, int Offset)> Events,
        bool ExpectedFailure,
        bool Reattached,
        int FinalOffset,
        string Text) CaptureRemovalCallback(bool attached, string mode)
    {
        var span = new Span(new Run("a")) { DataContext = new() };
        var run = new Run("bc");
        span.Inlines.Add(run);
        span.Inlines.Add(new Run("d"));
        if (attached)
        {
            _ = new FlowDocument(new Paragraph(span));
        }

        var saved = run.ContentStart.GetPositionAtOffset(1)!;
        var expected = new InvalidOperationException("context callback failure");
        List<(bool ParentNull, bool SavedInSpan, int Offset)> events = [];
        run.DataContextChanged += (_, _) =>
        {
            events.Add((run.Parent is null, ReferenceEquals(saved.Parent, span), span.ContentStart.GetOffsetToPosition(saved)));
            if (events.Count != 1)
            {
                return;
            }

            if (mode.StartsWith("readd", StringComparison.Ordinal))
            {
                span.Inlines.Add(run);
            }

            if (!mode.EndsWith("throw", StringComparison.Ordinal))
            {
                return;
            }

            throw expected;
        };
        Exception? actual = null;
        try
        {
            _ = span.Inlines.Remove(run);
        }
        catch (Exception error)
        {
            actual = error;
        }

        return (
            events,
            ReferenceEquals(actual, expected),
            ReferenceEquals(run.Parent, span),
            span.ContentStart.GetOffsetToPosition(saved),
            new TextRange(span.ContentStart, span.ContentEnd).Text);
    }

    /// <summary>Runs document operations on a fresh STA thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation.</param>
    /// <returns>The operation result.</returns>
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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native text block container boundaries and pointer transfers.</summary>
[NotInParallel]
public sealed class TextBlockHostTextContainerParityTests
{
    /// <summary>Host boundaries normalize into inline content.</summary>
    /// <param name="layout">The inline layout.</param>
    /// <param name="extent">The symbol count.</param>
    /// <param name="first">The first insertion offset.</param>
    /// <param name="last">The last insertion offset.</param>
    /// <param name="text">The native range text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("run", 5, 1, 4, "abc")]
    [Arguments("span", 7, 2, 5, "abc")]
    [Arguments("leading", 7, 3, 6, "abc")]
    [Arguments("trailing", 7, 1, 4, "abc")]
    [Arguments("mixed", 10, 1, 9, "abc\r\nd")]
    [Arguments("object", 11, 1, 10, "abc d")]
    public async Task HostBoundaries(string layout, int extent, int first, int last, string text)
    {
        var result = await OnSta(() => CaptureBoundaries(layout));
        await Assert.That(result.StartParent).IsTrue();
        await Assert.That(result.EndParent).IsTrue();
        await Assert.That(result.StartDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(result.EndDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(result.Extent).IsEqualTo(extent);
        await Assert.That(result.First).IsEqualTo(first);
        await Assert.That(result.Last).IsEqualTo(last);
        await Assert.That(result.Text).IsEqualTo(text);
    }

    /// <summary>Checks every native insertion and range endpoint around inline objects.</summary>
    /// <param name="layout">The inline topology.</param>
    /// <param name="forward">The forward insertion offsets.</param>
    /// <param name="backward">The backward insertion offsets.</param>
    /// <param name="collapsed">The collapsed range offsets.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("run", "1,1,2,3,4,4", "1,1,2,3,4,4", "1,1,2,3,4,4")]
    [Arguments("leading", "3,3,3,3,4,5,6,6", "3,3,3,3,4,5,6,6", "3,3,3,3,4,5,6,6")]
    [Arguments("trailing", "1,1,2,3,4,4,4,4", "1,1,2,3,4,4,4,4", "1,1,2,3,4,4,4,4")]
    [Arguments("mixed", "1,1,2,3,4,4,8,8,8,9,9", "1,1,2,3,4,4,4,8,8,9,9", "1,1,2,3,4,4,4,8,8,9,9")]
    [Arguments("object", "1,1,2,3,4,4,4,9,9,9,10,10", "1,1,2,3,4,4,4,9,9,9,10,10", "1,1,2,3,4,4,4,9,9,9,10,10")]
    public async Task HostInsertionMatrix(string layout, string forward, string backward, string collapsed)
    {
        var rows = await OnSta(() => CaptureInsertionMatrix(layout));
        var expectedForward = Array.ConvertAll(forward.Split(','), int.Parse);
        var expectedBackward = Array.ConvertAll(backward.Split(','), int.Parse);
        var expectedCollapsed = Array.ConvertAll(collapsed.Split(','), int.Parse);
        await Assert.That(rows.Count).IsEqualTo(expectedForward.Length);
        for (var index = 0; index < rows.Count; index++)
        {
            await Assert.That(rows[index].Forward).IsEqualTo(expectedForward[index]);
            await Assert.That(rows[index].Backward).IsEqualTo(expectedBackward[index]);
            await Assert.That(rows[index].Collapsed).IsEqualTo(expectedCollapsed[index]);
            await Assert.That(rows[index].Start).IsEqualTo(expectedForward[index]);
            await Assert.That(rows[index].End).IsEqualTo(expectedBackward[index]);
        }
    }

    /// <summary>Live anchors remain in their original container during transfers.</summary>
    /// <param name="mode">The change to make.</param>
    /// <param name="backward">The backward pointer offset.</param>
    /// <param name="forward">The forward pointer offset.</param>
    /// <param name="text">The source host range text.</param>
    /// <param name="same">Whether the run remains in the source host.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("set-text", 0, 3, "Q", false)]
    [Arguments("run-text", 1, 3, "xyz", true)]
    [Arguments("remove-readd", 0, 0, "zabc", true)]
    [Arguments("cross-block", 0, 0, "z", false)]
    public async Task HostTransferRetainsOriginalAnchors(string mode, int backward, int forward, string text, bool same)
    {
        var result = await OnSta(() => CaptureTransfer(mode));
        await Assert.That(result.Backward).IsEqualTo(backward);
        await Assert.That(result.Forward).IsEqualTo(forward);
        await Assert.That(result.Text).IsEqualTo(text);
        await Assert.That(result.Same).IsEqualTo(same);
    }

    /// <summary>Empty and simple text materialize usable native host positions.</summary>
    /// <param name="text">The initial simple text.</param>
    /// <param name="length">The expected symbol length.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("", 0)]
    [Arguments("abc", 5)]
    public async Task SimpleTextHasHostBoundaries(string text, int length)
    {
        var result = await OnSta(() =>
        {
            var block = new TextBlock { Text = text };
            var start = block.ContentStart;
            var end = block.ContentEnd;
            return (Start: ReferenceEquals(start.Parent, block), End: ReferenceEquals(end.Parent, block),
                Length: start.GetOffsetToPosition(end), new TextRange(start, end).Text);
        });
        await Assert.That(result.Start).IsTrue();
        await Assert.That(result.End).IsTrue();
        await Assert.That(result.Length).IsEqualTo(length);
        await Assert.That(result.Text).IsEqualTo(text);
    }

    /// <summary>Replacing simple host text preserves the original pointer gravity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplaceSimpleTextRetainsPointerGravity()
    {
        const int InteriorOffset = 2;
        const int ReplacementEnd = 3;
        var result = await OnSta(static () =>
        {
            var block = new TextBlock { Text = "abc" };
            var root = block.ContentStart;
            var backward = root.GetPositionAtOffset(InteriorOffset, LogicalDirection.Backward)!;
            var forward = root.GetPositionAtOffset(InteriorOffset, LogicalDirection.Forward)!;
            var run = block.Inlines.FirstInline;
            block.Text = "Q";
            return (Backward: root.GetOffsetToPosition(backward), Forward: root.GetOffsetToPosition(forward),
                OldParent: run.Parent is null, new TextRange(root, block.ContentEnd).Text);
        });
        await Assert.That(result.Backward).IsEqualTo(0);
        await Assert.That(result.Forward).IsEqualTo(ReplacementEnd);
        await Assert.That(result.OldParent).IsTrue();
        await Assert.That(result.Text).IsEqualTo("Q");
    }

    /// <summary>Attaching and removing a run creates a fresh container for new positions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachAndRemoveKeepEarlierPositionsInTheirContainers()
    {
        var result = await OnSta(static () =>
        {
            var block = new TextBlock();
            var run = new Run("abc");
            var orphan = run.ContentStart;
            block.Inlines.Add(run);
            var hosted = run.ContentStart;
            var sameWhenAttached = orphan.IsInSameDocument(hosted);
            var orphanLength = orphan.DocumentStart.GetOffsetToPosition(orphan.DocumentEnd);
            _ = block.Inlines.Remove(run);
            var detached = run.ContentStart;
            return (sameWhenAttached, orphanLength, SameWhenRemoved: hosted.IsInSameDocument(detached),
                HostedParent: ReferenceEquals(hosted.Parent, block),
                HostLength: hosted.DocumentStart.GetOffsetToPosition(hosted.DocumentEnd),
                new TextRange(detached, run.ContentEnd).Text);
        });
        await Assert.That(result.sameWhenAttached).IsFalse();
        await Assert.That(result.orphanLength).IsEqualTo(0);
        await Assert.That(result.SameWhenRemoved).IsFalse();
        await Assert.That(result.HostedParent).IsTrue();
        await Assert.That(result.HostLength).IsEqualTo(0);
        await Assert.That(result.Text).IsEqualTo("abc");
    }

    /// <summary>Removal callbacks observe committed pointer collapse and may reinsert or throw.</summary>
    /// <param name="readd">Whether the callback reinserts the run.</param>
    /// <param name="throws">Whether the callback throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task RemovalCallbacksSeeCommittedContainer(bool readd, bool throws)
    {
        const int ReentrantEventCount = 2;
        var result = await OnSta(() => CaptureRemovalCallback(readd, throws));
        await Assert.That(result.Events.Count).IsEqualTo(readd ? ReentrantEventCount : 1);
        await Assert.That(result.Events[0].Detached).IsTrue();
        await Assert.That(result.Events[0].Parent).IsTrue();
        await Assert.That(result.Events[0].Offset).IsEqualTo(0);
        await Assert.That(result.Events[0].Text).IsEqualTo("z");
        await Assert.That(result.Error).IsEqualTo(throws);
        await Assert.That(result.Reattached).IsEqualTo(readd);
        await Assert.That(result.Offset).IsEqualTo(0);
        await Assert.That(result.Text).IsEqualTo(readd ? "zabc" : "z");
    }

    /// <summary>Runs one reentrant removal and records each observed state.</summary>
    /// <param name="readd">Whether to insert the child again.</param>
    /// <param name="throws">Whether to throw the expected exception.</param>
    /// <returns>The recorded observations.</returns>
    private static (List<(bool Detached, bool Parent, int Offset, string Text)> Events, bool Error, bool Reattached, int Offset, string Text) CaptureRemovalCallback(bool readd, bool throws)
    {
        var block = new TextBlock { DataContext = new() };
        var run = new Run("abc");
        block.Inlines.Add(run);
        block.Inlines.Add(new Run("z"));
        var root = block.ContentStart;
        var saved = run.ContentStart.GetPositionAtOffset(1, LogicalDirection.Forward)!;
        var expected = new InvalidOperationException("expected");
        List<(bool Detached, bool Parent, int Offset, string Text)> events = [];
        run.DataContextChanged += (_, _) =>
        {
            events.Add((run.Parent is null, ReferenceEquals(saved.Parent, block), root.GetOffsetToPosition(saved), new TextRange(root, root.DocumentEnd).Text));
            if (events.Count != 1)
            {
                return;
            }

            if (readd)
            {
                block.Inlines.Add(run);
            }

            if (!throws)
            {
                return;
            }

            throw expected;
        };
        Exception? caught = null;
        try
        {
            _ = block.Inlines.Remove(run);
        }
        catch (Exception error)
        {
            caught = error;
        }

        return (events, ReferenceEquals(caught, expected), ReferenceEquals(run.Parent, block), root.GetOffsetToPosition(saved), new TextRange(root, root.DocumentEnd).Text);
    }

    /// <summary>Captures native host boundary behavior.</summary>
    /// <param name="layout">The inline layout.</param>
    /// <returns>The boundary observations.</returns>
    private static (bool StartParent, bool EndParent, LogicalDirection StartDirection, LogicalDirection EndDirection, int Extent, int First, int Last, string Text) CaptureBoundaries(string layout)
    {
        var block = CreateBlock(layout);
        var start = block.ContentStart;
        var end = block.ContentEnd;
        return (
            ReferenceEquals(start.Parent, block),
            ReferenceEquals(end.Parent, block),
            start.LogicalDirection,
            end.LogicalDirection,
            start.GetOffsetToPosition(end),
            start.GetOffsetToPosition(start.GetInsertionPosition(LogicalDirection.Forward)),
            start.GetOffsetToPosition(end.GetInsertionPosition(LogicalDirection.Backward)),
            new TextRange(start, end).Text);
    }

    /// <summary>Captures each boundary in the hosted symbol stream.</summary>
    /// <param name="layout">The inline topology.</param>
    /// <returns>The positions observed at each symbol boundary.</returns>
    private static List<(int Forward, int Backward, int Collapsed, int Start, int End)> CaptureInsertionMatrix(string layout)
    {
        var block = CreateBlock(layout);
        var root = block.ContentStart;
        var length = root.GetOffsetToPosition(block.ContentEnd);
        List<(int Forward, int Backward, int Collapsed, int Start, int End)> rows = [];
        for (var offset = 0; offset <= length; offset++)
        {
            var position = root.GetPositionAtOffset(offset)!;
            rows.Add((
                root.GetOffsetToPosition(position.GetInsertionPosition(LogicalDirection.Forward)),
                root.GetOffsetToPosition(position.GetInsertionPosition(LogicalDirection.Backward)),
                root.GetOffsetToPosition(new TextRange(position, position).Start),
                root.GetOffsetToPosition(new TextRange(position, block.ContentEnd).Start),
                root.GetOffsetToPosition(new TextRange(root, position).End)));
        }

        return rows;
    }

    /// <summary>Creates one of the native host topologies.</summary>
    /// <param name="layout">The inline layout.</param>
    /// <returns>The populated host.</returns>
    private static TextBlock CreateBlock(string layout)
    {
        var block = new TextBlock();
        var run = new Run("abc");
        if (layout == "leading")
        {
            block.Inlines.Add(new LineBreak());
        }

        block.Inlines.Add(layout == "span" ? new Span(run) : run);
        if (layout is "mixed" or "trailing")
        {
            block.Inlines.Add(new LineBreak());
        }

        if (layout == "mixed")
        {
            block.Inlines.Add(new Run("d"));
        }

        if (layout == "object")
        {
            block.Inlines.Add(new InlineUIContainer(new Button()));
            block.Inlines.Add(new Run("d"));
        }

        return block;
    }

    /// <summary>Captures positions around one host transfer.</summary>
    /// <param name="mode">The mutation.</param>
    /// <returns>The resulting pointers and text.</returns>
    private static (int Backward, int Forward, string Text, bool Same) CaptureTransfer(string mode)
    {
        var block = new TextBlock();
        var run = new Run("abc");
        block.Inlines.Add(run);
        block.Inlines.Add(new Run("z"));
        var backward = run.ContentStart.GetPositionAtOffset(1, LogicalDirection.Backward)!;
        var forward = run.ContentStart.GetPositionAtOffset(1, LogicalDirection.Forward)!;
        var root = block.ContentStart;
        var other = new TextBlock();
        if (mode == "set-text")
        {
            block.Text = "Q";
        }
        else if (mode == "run-text")
        {
            run.Text = "xy";
        }
        else
        {
            _ = block.Inlines.Remove(run);
            if (mode == "remove-readd")
            {
                block.Inlines.Add(run);
            }
            else
            {
                other.Inlines.Add(run);
            }
        }

        return (
            root.GetOffsetToPosition(backward),
            root.GetOffsetToPosition(forward),
            new TextRange(root, root.DocumentEnd).Text,
            root.IsInSameDocument(run.ContentStart));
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

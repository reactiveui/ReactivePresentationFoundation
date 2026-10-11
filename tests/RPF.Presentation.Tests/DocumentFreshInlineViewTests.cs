// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks document inline collection views against native WPF.</summary>
public sealed class DocumentFreshInlineViewTests
{
    /// <summary>The bold owner case.</summary>
    private const int BoldKind = 2;

    /// <summary>The italic owner case.</summary>
    private const int ItalicKind = 3;

    /// <summary>The number of pieces after splitting a run.</summary>
    private const int SplitCount = 3;

    /// <summary>Checks fresh views, shared contents, mutations, ownership and enumeration.</summary>
    /// <param name="kind">The paragraph or span kind.</param>
    /// <param name="attached">Whether the owner belongs to a flow document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(0, true)]
    [Arguments(1, false)]
    [Arguments(1, true)]
    [Arguments(2, false)]
    [Arguments(2, true)]
    [Arguments(3, false)]
    [Arguments(3, true)]
    [Arguments(4, false)]
    [Arguments(4, true)]
    public async Task ViewsShareLiveContentAndOwnership(int kind, bool attached)
    {
        var result = await OnSta(() =>
        {
            TextElement owner = CreateOwner(kind);
            var paragraph = owner as Paragraph ?? new Paragraph((Inline)owner);
            var document = attached ? new FlowDocument(paragraph) : null;
            InlineCollection first = owner is Paragraph p ? p.Inlines : ((Span)owner).Inlines;
            InlineCollection second = owner is Paragraph p2 ? p2.Inlines : ((Span)owner).Inlines;
            bool fresh = !ReferenceEquals(first, second) && !first.Equals(second);
            bool sync = ReferenceEquals(((ICollection)first).SyncRoot, ((ICollection)second).SyncRoot)
                && ((ICollection)first).IsSynchronized && ((ICollection)second).IsSynchronized;
            var a = new Run("A");
            var b = new Run("B");
            first.Add(a);
            bool firstVisible = second.Count == 1 && ReferenceEquals(second.FirstInline, a) && ReferenceEquals(a.Parent, owner);
            second.InsertAfter(a, b);
            bool secondVisible = first.Count == 2 && ReferenceEquals(first.LastInline, b) && ReferenceEquals(b.Parent, owner);
            var enumerator = first.GetEnumerator();
            bool started = enumerator.MoveNext();
            bool removed = second.Remove(a);
            bool invalidated = false;
            try
            {
                _ = enumerator.MoveNext();
            }
            catch (InvalidOperationException)
            {
                invalidated = true;
            }

            bool removalVisible = first.Count == 1 && ReferenceEquals(first.FirstInline, b) && a.Parent is null;
            first.Clear();
            bool clearVisible = second.Count == 0 && second.FirstInline is null && b.Parent is null;
            GC.KeepAlive(document);
            return (fresh, sync, firstVisible, secondVisible, started, removed, invalidated, removalVisible, clearVisible);
        });
        await Assert.That(result.fresh).IsTrue();
        await Assert.That(result.sync).IsTrue();
        await Assert.That(result.firstVisible).IsTrue();
        await Assert.That(result.secondVisible).IsTrue();
        await Assert.That(result.started).IsTrue();
        await Assert.That(result.removed).IsTrue();
        await Assert.That(result.invalidated).IsTrue();
        await Assert.That(result.removalVisible).IsTrue();
        await Assert.That(result.clearVisible).IsTrue();
    }

    /// <summary>Checks views acquired before a range split observe the resulting content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ViewsFollowRangeWrappingAndSplit()
    {
        var result = await OnSta(static () =>
        {
            var run = new Run("abcd");
            var paragraph = new Paragraph(run);
            var document = new FlowDocument(paragraph);
            var first = paragraph.Inlines;
            var second = paragraph.Inlines;
            var start = run.ContentStart.GetPositionAtOffset(1)!;
            var end = run.ContentStart.GetPositionAtOffset(SplitCount)!;
            var wrapped = new Span(start, end);
            bool observed = first.Count == SplitCount && second.Count == SplitCount
                && ReferenceEquals(first.FirstInline, second.FirstInline)
                && ReferenceEquals(first.LastInline, second.LastInline)
                && ReferenceEquals(wrapped.Parent, paragraph)
                && wrapped.Inlines.FirstInline is Run middle && middle.Text == "bc";
            bool edges = first.FirstInline is Run left && left.Text == "a"
                && first.LastInline is Run right && right.Text == "d";
            GC.KeepAlive(document);
            return (observed, edges);
        });
        await Assert.That(result.observed).IsTrue();
        await Assert.That(result.edges).IsTrue();
    }

    /// <summary>Creates the owner selected by the test case.</summary>
    /// <param name="kind">The owner kind.</param>
    /// <returns>The newly created owner.</returns>
    private static TextElement CreateOwner(int kind) => kind switch
    {
        0 => new Paragraph(),
        1 => new Span(),
        BoldKind => new Bold(),
        ItalicKind => new Italic(),
        _ => new Underline(),
    };

    /// <summary>Executes the scenario on an STA thread when available.</summary>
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

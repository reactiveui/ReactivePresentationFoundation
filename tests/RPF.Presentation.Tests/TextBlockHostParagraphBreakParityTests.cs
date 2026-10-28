// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks hosted paragraph rejection against native WPF.</summary>
[NotInParallel]
public sealed class TextBlockHostParagraphBreakParityTests
{
    /// <summary>Rejects paragraphs without altering hosted content or pointers.</summary>
    /// <param name="layout">The physical inline layout.</param>
    /// <param name="offset">The requested symbol offset.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("empty", 0)]
    [Arguments("run", 0)]
    [Arguments("run", 1)]
    [Arguments("run", 2)]
    [Arguments("run", 4)]
    [Arguments("run", 5)]
    [Arguments("span", 0)]
    [Arguments("span", 1)]
    [Arguments("span", 2)]
    [Arguments("span", 3)]
    [Arguments("span", 5)]
    [Arguments("span", 6)]
    [Arguments("span", 7)]
    [Arguments("empty-span", 1)]
    public async Task ParagraphBreakIsRejectedWithoutMutation(string layout, int offset)
    {
        foreach (var direction in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
        {
            var result = await OnSta(() => CaptureRejection(layout, offset, direction));
            await Assert.That(result.ExceptionType).IsEqualTo(nameof(InvalidOperationException));
            await Assert.That(result.Message).IsEqualTo("Cannot insert elements of type 'Paragraph' into this 'System.Windows.Controls.TextBlock'.");
            await Assert.That(result.Before).IsEqualTo(result.After);
            await Assert.That(result.OriginalInlinesPreserved).IsTrue();
            await Assert.That(result.OriginalParentsPreserved).IsTrue();
            await Assert.That(result.SourceParentPreserved).IsTrue();
            await Assert.That(result.ReturnedPosition).IsFalse();
        }
    }

    /// <summary>A foreign thread observes the host schema rejection without changing the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadParagraphBreakIsRejectedWithoutMutation()
    {
        const int InteriorOffset = 2;
        var result = await OnSta(static () => CaptureRejection("run", InteriorOffset, LogicalDirection.Forward, true));
        await Assert.That(result.ExceptionType).IsEqualTo(nameof(InvalidOperationException));
        await Assert.That(result.Message).IsEqualTo("Cannot insert elements of type 'Paragraph' into this 'System.Windows.Controls.TextBlock'.");
        await Assert.That(result.Before).IsEqualTo(result.After);
        await Assert.That(result.OriginalInlinesPreserved).IsTrue();
        await Assert.That(result.OriginalParentsPreserved).IsTrue();
        await Assert.That(result.SourceParentPreserved).IsTrue();
        await Assert.That(result.ReturnedPosition).IsFalse();
    }

    /// <summary>A derived host reports its runtime type in the schema rejection.</summary>
    /// <param name="foreignThread">Whether to invoke insertion on another thread.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DerivedHostParagraphBreakIsRejectedWithoutMutation(bool foreignThread)
    {
        const int InteriorOffset = 2;
        var result = await OnSta(() => CaptureRejection("run", InteriorOffset, LogicalDirection.Forward, foreignThread, true));
        await Assert.That(result.ExceptionType).IsEqualTo(nameof(InvalidOperationException));
        await Assert.That(result.Message).IsEqualTo($"Cannot insert elements of type 'Paragraph' into this '{typeof(DerivedTextBlock).FullName}'.");
        await Assert.That(result.Before).IsEqualTo(result.After);
        await Assert.That(result.OriginalInlinesPreserved).IsTrue();
        await Assert.That(result.OriginalParentsPreserved).IsTrue();
        await Assert.That(result.SourceParentPreserved).IsTrue();
        await Assert.That(result.ReturnedPosition).IsFalse();
    }

    /// <summary>Captures the exception and all relevant document state on an STA.</summary>
    /// <param name="layout">The physical inline layout.</param>
    /// <param name="offset">The requested symbol offset.</param>
    /// <param name="direction">The source pointer direction.</param>
    /// <param name="foreignThread">Whether to invoke insertion on another thread.</param>
    /// <param name="derivedHost">Whether the host has a derived runtime type.</param>
    /// <returns>The rejection and document state.</returns>
    private static Rejection CaptureRejection(string layout, int offset, LogicalDirection direction, bool foreignThread = false, bool derivedHost = false)
    {
        var block = CreateHost(layout, derivedHost);
        var originalInlines = new List<Inline>(Flatten(block.Inlines));
        List<object?> originalParents = [];
        foreach (var inline in originalInlines)
        {
            originalParents.Add(inline.Parent);
        }

        var source = block.ContentStart.GetPositionAtOffset(offset, direction)!;
        var backward = source.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var forward = source.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        var sourceParent = source.Parent;
        var before = CaptureState(block, source, backward, forward);
        var (failure, returned) = InsertParagraph(source, foreignThread);

        var after = CaptureState(block, source, backward, forward);
        var finalInlines = new List<Inline>(Flatten(block.Inlines));
        var sameInlines = finalInlines.Count == originalInlines.Count;
        var sameParents = true;
        for (var index = 0; index < originalInlines.Count; index++)
        {
            sameInlines = sameInlines && ReferenceEquals(originalInlines[index], finalInlines[index]);
            sameParents = sameParents && ReferenceEquals(originalInlines[index].Parent, originalParents[index]);
        }

        return new(
            failure?.GetType().Name ?? string.Empty,
            failure?.Message ?? string.Empty,
            before,
            after,
            sameInlines,
            sameParents,
            ReferenceEquals(sourceParent, source.Parent),
            returned is not null);
    }

    /// <summary>Attempts the insertion on the requested thread.</summary>
    /// <param name="source">The source pointer.</param>
    /// <param name="foreignThread">Whether to invoke insertion on another thread.</param>
    /// <returns>The exception and returned pointer.</returns>
    private static (Exception? Failure, TextPointer? Returned) InsertParagraph(TextPointer source, bool foreignThread)
    {
        Exception? failure = null;
        TextPointer? returned = null;
        void Invoke()
        {
            try
            {
                returned = source.InsertParagraphBreak();
            }
            catch (Exception error)
            {
                failure = error;
            }
        }

        if (foreignThread)
        {
            var worker = new Thread(Invoke);
            worker.Start();
            worker.Join();
        }
        else
        {
            Invoke();
        }

        return (failure, returned);
    }

    /// <summary>Creates the requested inline layout.</summary>
    /// <param name="layout">The physical inline layout.</param>
    /// <param name="derivedHost">Whether to create a derived host.</param>
    /// <returns>The text host.</returns>
    private static TextBlock CreateHost(string layout, bool derivedHost)
    {
        TextBlock block = derivedHost ? new DerivedTextBlock() : new TextBlock();
        if (layout == "run")
        {
            if (derivedHost)
            {
                block.Inlines.Add(new Run("abc"));
            }
            else
            {
                block.Text = "abc";
            }
        }
        else if (layout == "span")
        {
            block.Inlines.Add(new Span(new Run("abc")));
        }
        else if (layout == "empty-span")
        {
            block.Inlines.Add(new Span());
        }

        return block;
    }

    /// <summary>Reads the host state without activating layout.</summary>
    /// <param name="block">The text host.</param>
    /// <param name="source">The source pointer.</param>
    /// <param name="backward">The backward-gravity pointer.</param>
    /// <param name="forward">The forward-gravity pointer.</param>
    /// <returns>The observed state.</returns>
    private static State CaptureState(TextBlock block, TextPointer source, TextPointer backward, TextPointer forward) =>
        new(
            Describe(block.Inlines),
            new TextRange(block.ContentStart, block.ContentEnd).Text,
            block.Text,
            block.Inlines.Count,
            block.ContentStart.GetOffsetToPosition(block.ContentEnd),
            block.ContentStart.GetOffsetToPosition(source),
            block.ContentStart.GetOffsetToPosition(backward),
            block.ContentStart.GetOffsetToPosition(forward),
            source.LogicalDirection,
            backward.LogicalDirection,
            forward.LogicalDirection);

    /// <summary>Describes the physical inline graph.</summary>
    /// <param name="inlines">The inline collection.</param>
    /// <returns>The inline graph description.</returns>
    private static string Describe(InlineCollection inlines)
    {
        List<string> parts = [];
        foreach (var inline in inlines)
        {
            parts.Add(inline switch
            {
                Run run => $"Run({run.Text})",
                Span span => $"Span({Describe(span.Inlines)})",
                _ => inline.GetType().Name,
            });
        }

        return string.Join("|", parts);
    }

    /// <summary>Enumerates inline identities in document order.</summary>
    /// <param name="inlines">The inline collection.</param>
    /// <returns>The inline elements in document order.</returns>
    private static IEnumerable<Inline> Flatten(InlineCollection inlines)
    {
        foreach (var inline in inlines)
        {
            yield return inline;
            if (inline is Span span)
            {
                foreach (var descendant in Flatten(span.Inlines))
                {
                    yield return descendant;
                }
            }
        }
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

    /// <summary>A host with a derived runtime type.</summary>
    private sealed class DerivedTextBlock : TextBlock;

    /// <summary>The state that rejection must preserve.</summary>
    /// <param name="Graph">The inline graph.</param>
    /// <param name="Range">The range text.</param>
    /// <param name="Text">The host text.</param>
    /// <param name="Count">The number of direct inlines.</param>
    /// <param name="Length">The symbol count.</param>
    /// <param name="SourceOffset">The source pointer offset.</param>
    /// <param name="BackwardOffset">The backward pointer offset.</param>
    /// <param name="ForwardOffset">The forward pointer offset.</param>
    /// <param name="SourceDirection">The source pointer direction.</param>
    /// <param name="BackwardDirection">The backward pointer direction.</param>
    /// <param name="ForwardDirection">The forward pointer direction.</param>
    private sealed record State(
        string Graph,
        string Range,
        string Text,
        int Count,
        int Length,
        int SourceOffset,
        int BackwardOffset,
        int ForwardOffset,
        LogicalDirection SourceDirection,
        LogicalDirection BackwardDirection,
        LogicalDirection ForwardDirection);

    /// <summary>The result of attempting to create an unsupported paragraph.</summary>
    /// <param name="ExceptionType">The exception type name.</param>
    /// <param name="Message">The exception message.</param>
    /// <param name="Before">The state before insertion.</param>
    /// <param name="After">The state after insertion.</param>
    /// <param name="OriginalInlinesPreserved">Whether the original inlines remain.</param>
    /// <param name="OriginalParentsPreserved">Whether the original parents remain.</param>
    /// <param name="SourceParentPreserved">Whether the source pointer parent remains.</param>
    /// <param name="ReturnedPosition">Whether a position was returned.</param>
    private sealed record Rejection(
        string ExceptionType,
        string Message,
        State Before,
        State After,
        bool OriginalInlinesPreserved,
        bool OriginalParentsPreserved,
        bool SourceParentPreserved,
        bool ReturnedPosition);
}

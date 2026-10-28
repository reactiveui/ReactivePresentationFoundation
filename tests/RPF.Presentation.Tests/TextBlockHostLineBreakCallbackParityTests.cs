// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks hosted line-break callback ordering and reentrancy against native WPF.</summary>
[NotInParallel]
public sealed class TextBlockHostLineBreakCallbackParityTests
{
    /// <summary>The nested host layout name.</summary>
    private const string Nested = "nested";

    /// <summary>The intermediate split graph.</summary>
    private const string SplitGraph = "Run(ab,original)|Run(cd,new)";

    /// <summary>The character offset at which the run splits.</summary>
    private const int SplitOffset = 2;

    /// <summary>The backward pointer offset during the callback.</summary>
    private const int CallbackBackward = 3;

    /// <summary>The forward pointer offset during the callback.</summary>
    private const int CallbackForward = 5;

    /// <summary>The forward pointer offset after insertion.</summary>
    private const int FinalForward = 7;

    /// <summary>The forward pointer offset after recursive insertion.</summary>
    private const int RecursiveForward = 11;

    /// <summary>A throwing Run.Text observer leaves the physical split before the break is inserted.</summary>
    /// <param name="layout">The host layout.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("explicit")]
    [Arguments("implicit")]
    [Arguments(Nested)]
    public async Task ThrowingRunTextCallbackRetainsSplit(string layout)
    {
        var result = await OnSta(() => Capture(layout, "throw"));
        var shift = layout == Nested ? 1 : 0;
        await Assert.That(result.Error).IsSameReferenceAs(result.Failure);
        await Assert.That(result.Events.Count).IsEqualTo(1);
        await Assert.That(result.Events[0]).IsEqualTo(Expected(layout, SplitGraph, CallbackBackward + shift, CallbackForward + shift));
        await Assert.That(result.Final).IsEqualTo(result.Events[0]);
        await Assert.That(result.ReturnOffset).IsEqualTo(-1);
    }

    /// <summary>Replacing the host from a split callback removes the old tree and aborts insertion.</summary>
    /// <param name="layout">The host layout.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("explicit")]
    [Arguments("implicit")]
    [Arguments(Nested)]
    public async Task ReplacingHostTextDuringCallbackAbortsInsertion(string layout)
    {
        var result = await OnSta(() => Capture(layout, "block-edit"));
        var shift = layout == Nested ? 1 : 0;
        await Assert.That(result.Error).IsTypeOf<ArgumentException>();
        await Assert.That(result.Events.Count).IsEqualTo(1);
        await Assert.That(result.Events[0]).IsEqualTo(Expected(layout, SplitGraph, CallbackBackward + shift, CallbackForward + shift));
        await Assert.That(result.Final).IsEqualTo("X;ab;Run(X,new);0,3");
        if (layout == Nested)
        {
            await Assert.That(result.OriginalParent).IsTypeOf<Span>();
        }
        else
        {
            await Assert.That(result.OriginalParent).IsNull();
        }

        await Assert.That(result.ReturnOffset).IsEqualTo(-1);
    }

    /// <summary>Editing the surviving prefix recursively publishes another callback and keeps the insertion boundary.</summary>
    /// <param name="layout">The host layout.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("explicit")]
    [Arguments("implicit")]
    [Arguments(Nested)]
    public async Task ReentrantRunTextEditPreservesSplitBoundary(string layout)
    {
        var result = await OnSta(() => Capture(layout, "run-edit"));
        var shift = layout == Nested ? 1 : 0;
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Events.Count).IsEqualTo(SplitOffset);
        await Assert.That(result.Events[0]).IsEqualTo(Expected(layout, SplitGraph, CallbackBackward + shift, CallbackForward + shift));
        await Assert.That(result.Events[1]).IsEqualTo(Expected(layout, "Run(X,original)|Run(cd,new)", CallbackBackward + shift, CallbackForward + shift, "X"));
        await Assert.That(result.Final).IsEqualTo(Expected(layout, "Run(X,original)|LineBreak|Run(cd,new)", CallbackBackward + shift, FinalForward + shift, "X"));
        await Assert.That(result.ReturnOffset).IsEqualTo(FinalForward + shift);
        await Assert.That(result.ReturnDirection).IsEqualTo(LogicalDirection.Backward);
    }

    /// <summary>Recursive line-break insertion uses the live forward pointer in the intermediate split.</summary>
    /// <param name="layout">The host layout.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("explicit")]
    [Arguments("implicit")]
    [Arguments(Nested)]
    public async Task ReentrantLineBreakUsesIntermediatePointer(string layout)
    {
        var result = await OnSta(() => Capture(layout, "line-edit"));
        var shift = layout == Nested ? 1 : 0;
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Events.Count).IsEqualTo(1);
        await Assert.That(result.Events[0]).IsEqualTo(Expected(layout, SplitGraph, CallbackBackward + shift, CallbackForward + shift));
        await Assert.That(result.Final).IsEqualTo(Expected(layout, "Run(ab,original)|LineBreak|Run(,new)|LineBreak|Run(cd,new)", CallbackBackward + shift, RecursiveForward + shift));
        await Assert.That(result.ReturnOffset).IsEqualTo(FinalForward + shift);
        await Assert.That(result.ReturnDirection).IsEqualTo(LogicalDirection.Backward);
    }

    /// <summary>The host Text descriptor is not published by the examined insertion.</summary>
    /// <param name="layout">The host layout.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("explicit")]
    [Arguments("implicit")]
    [Arguments(Nested)]
    public async Task HostTextDescriptorDoesNotFire(string layout)
    {
        var result = await OnSta(() => Capture(layout, "block-observe"));
        var shift = layout == Nested ? 1 : 0;
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Events.Count).IsEqualTo(0);
        await Assert.That(result.Final).IsEqualTo(Expected(layout, "Run(ab,original)|LineBreak|Run(cd,new)", CallbackBackward + shift, FinalForward + shift));
        await Assert.That(result.ReturnOffset).IsEqualTo(FinalForward + shift);
        await Assert.That(result.ReturnDirection).IsEqualTo(LogicalDirection.Backward);
    }

    /// <summary>Adding or removing a preceding sibling retains the split insertion boundary.</summary>
    /// <param name="insert">Whether to insert the sibling instead of removing it.</param>
    /// <param name="during">The state observed by the callback.</param>
    /// <param name="after">The state after the sibling edit.</param>
    /// <param name="final">The state after insertion completes.</param>
    /// <param name="returned">The returned pointer offset.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, ";ab;Run(ab,original)|Run(cd,new);3,5", ";ab;Run(X,new)|Run(ab,original)|Run(cd,new);6,8", ";ab;Run(X,new)|Run(ab,original)|LineBreak|Run(cd,new);6,10", 10)]
    [Arguments(false, ";ab;Run(X,new)|Run(ab,original)|Run(cd,new);6,8", ";ab;Run(ab,original)|Run(cd,new);3,5", ";ab;Run(ab,original)|LineBreak|Run(cd,new);3,7", 7)]
    public async Task SiblingEditDuringCallbackPreservesBoundary(bool insert, string during, string after, string final, int returned)
    {
        var result = await OnSta(() => CaptureSiblingEdit(insert));
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Events.Count).IsEqualTo(SplitOffset);
        await Assert.That(result.Events[0]).IsEqualTo(during);
        await Assert.That(result.Events[1]).IsEqualTo(after);
        await Assert.That(result.Final).IsEqualTo(final);
        await Assert.That(result.ReturnOffset).IsEqualTo(returned);
        await Assert.That(result.ReturnDirection).IsEqualTo(LogicalDirection.Backward);
    }

    /// <summary>Captures a sibling edit in the split callback and its resulting pointer state.</summary>
    /// <param name="insert">Whether to insert the sibling instead of removing it.</param>
    /// <returns>The observed callback sequence and final state.</returns>
    private static Observation CaptureSiblingEdit(bool insert)
    {
        var block = new TextBlock();
        var run = new Run("abcd");
        var sibling = new Run("X");
        if (!insert)
        {
            block.Inlines.Add(sibling);
        }

        block.Inlines.Add(run);
        var position = run.ContentStart.GetPositionAtOffset(SplitOffset)!;
        var backward = position.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var forward = position.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        List<string> events = [];
        string State() => $"{block.Text};{run.Text};{Describe(block.Inlines, run)};{block.ContentStart.GetOffsetToPosition(backward)},{block.ContentStart.GetOffsetToPosition(forward)}";
        DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run)).AddValueChanged(run, (_, _) =>
        {
            events.Add(State());
            if (events.Count != 1)
            {
                return;
            }

            if (insert)
            {
                block.Inlines.InsertBefore(run, sibling);
            }
            else
            {
                _ = block.Inlines.Remove(sibling);
            }

            events.Add(State());
        });
        TextPointer? returned = null;
        Exception? error = null;
        try
        {
            returned = position.InsertLineBreak();
        }
        catch (Exception exception)
        {
            error = exception;
        }

        return new(events, State(), error, new InvalidOperationException(), run.Parent, returned is null ? -1 : block.ContentStart.GetOffsetToPosition(returned), returned?.LogicalDirection);
    }

    /// <summary>Captures the callback sequence and final tree.</summary>
    /// <param name="layout">The host layout.</param>
    /// <param name="action">The callback action.</param>
    /// <returns>The observations from the insertion.</returns>
    private static Observation Capture(string layout, string action)
    {
        var block = new TextBlock();
        Run run;
        if (layout == "implicit")
        {
            block.Text = "abcd";
            run = (Run)block.Inlines.FirstInline!;
        }
        else
        {
            run = new("abcd");
            block.Inlines.Add(layout == Nested ? new Span(run) : run);
        }

        var position = run.ContentStart.GetPositionAtOffset(SplitOffset)!;
        var backward = position.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var forward = position.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        var failure = new InvalidOperationException("callback-throw");
        List<string> events = [];
        string State() => $"{block.Text};{run.Text};{Describe(block.Inlines, run)};{block.ContentStart.GetOffsetToPosition(backward)},{block.ContentStart.GetOffsetToPosition(forward)}";
        EventHandler callback = (_, _) =>
        {
            events.Add(State());
            if (events.Count != 1)
            {
                return;
            }

            PerformAction(action, block, run, forward, failure);
        };
        if (action == "block-observe")
        {
            DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(block, callback);
        }
        else
        {
            DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run)).AddValueChanged(run, callback);
        }

        TextPointer? returned = null;
        Exception? error = null;
        try
        {
            returned = position.InsertLineBreak();
        }
        catch (Exception exception)
        {
            error = exception;
        }

        return new(events, State(), error, failure, run.Parent, returned is null ? -1 : block.ContentStart.GetOffsetToPosition(returned), returned?.LogicalDirection);
    }

    /// <summary>Performs the requested reentrant callback action.</summary>
    /// <param name="action">The action name.</param>
    /// <param name="block">The host.</param>
    /// <param name="run">The original run.</param>
    /// <param name="forward">The live forward pointer.</param>
    /// <param name="failure">The callback exception.</param>
    private static void PerformAction(string action, TextBlock block, Run run, TextPointer forward, Exception failure)
    {
        if (action == "throw")
        {
            throw failure;
        }

        if (action == "block-edit")
        {
            block.Text = "X";
        }
        else if (action == "run-edit")
        {
            run.Text = "X";
        }
        else if (action == "line-edit")
        {
            _ = forward.InsertLineBreak();
        }
    }

    /// <summary>Describes the inline tree and original run identity.</summary>
    /// <param name="items">The inline collection.</param>
    /// <param name="original">The source run.</param>
    /// <returns>The physical tree description.</returns>
    private static string Describe(InlineCollection items, Run original)
    {
        List<string> descriptions = [];
        foreach (Inline inline in items)
        {
            descriptions.Add(inline switch
            {
                Run run => $"Run({run.Text},{(ReferenceEquals(run, original) ? "original" : "new")})",
                Span span => $"Span({Describe(span.Inlines, original)})",
                _ => inline.GetType().Name,
            });
        }

        return string.Join("|", descriptions);
    }

    /// <summary>Formats a native observation for the selected host.</summary>
    /// <param name="layout">The host layout.</param>
    /// <param name="graph">The expected physical tree.</param>
    /// <param name="backward">The backward pointer offset.</param>
    /// <param name="forward">The forward pointer offset.</param>
    /// <param name="text">The original run text.</param>
    /// <returns>The formatted observation.</returns>
    private static string Expected(string layout, string graph, int backward, int forward, string text = "ab")
    {
        var property = layout == "implicit" ? "abcd" : string.Empty;
        var tree = layout == Nested ? $"Span({graph})" : graph;
        return $"{property};{text};{tree};{backward},{forward}";
    }

    /// <summary>Runs an observation on an STA thread when supported.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The observation to run.</param>
    /// <returns>The observation task.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }

    /// <summary>The callback sequence and final insertion state.</summary>
    /// <param name="Events">States observed by the callback.</param>
    /// <param name="Final">The final tree and offsets.</param>
    /// <param name="Error">The thrown exception, if any.</param>
    /// <param name="Failure">The original callback exception.</param>
    /// <param name="OriginalParent">The original run's final parent.</param>
    /// <param name="ReturnOffset">The returned pointer offset.</param>
    /// <param name="ReturnDirection">The returned pointer gravity.</param>
    private sealed record Observation(List<string> Events, string Final, Exception? Error, Exception Failure, object? OriginalParent, int ReturnOffset, LogicalDirection? ReturnDirection);
}

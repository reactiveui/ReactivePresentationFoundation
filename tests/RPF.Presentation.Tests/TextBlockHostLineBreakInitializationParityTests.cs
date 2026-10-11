// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks hosted nested-shell initialization reentry against native WPF.</summary>
[NotInParallel]
public sealed class TextBlockHostLineBreakInitializationParityTests
{
    /// <summary>The original run's split character offset.</summary>
    private const int SplitOffset = 2;

    /// <summary>The original live position after the nested split.</summary>
    private const int FinalPosition = 4;

    /// <summary>The returned nested position after successful insertion.</summary>
    private const int NestedPosition = 9;

    /// <summary>The physical host length after successful nested insertion.</summary>
    private const int InsertedLength = 14;

    /// <summary>The physical host length when the text observer throws.</summary>
    private const int InterruptedLength = 12;

    /// <summary>The native rejection after nested initialization changes the original split scope.</summary>
    private const string ScopeError = "'start' and 'end' are not scoped by the same text element.";

    /// <summary>The graph after the original text observer publishes the nested split.</summary>
    private const string SplitGraph = "ObservedRun(ab,parent=Span)|ObservedRun(cd,parent=Span)";

    /// <summary>The graph after the nested line break is inserted.</summary>
    private const string InsertedGraph = "ObservedRun(ab,parent=Span)|LineBreak|ObservedRun(cd,parent=Span)";

    /// <summary>Nested insertion lifts physical shells before rejecting the interrupted outer split.</summary>
    /// <param name="scenario">Whether to edit the child, the original live point, or throw from the text observer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("child")]
    [Arguments("point")]
    [Arguments("throw-callback")]
    public async Task InitializationReentryMatchesNative(string scenario)
    {
        var result = await OnSta(() => Capture(scenario));
        var interrupted = scenario == "throw-callback";
        var finalGraph = interrupted ? SplitGraph : InsertedGraph;
        var nestedEvent = interrupted
            ? $"nested exception InvalidOperationException original callback;tree={SplitGraph}"
            : $"nested success {InsertedGraph}";
        var expected = "init child=,parent=ObservedRun;tree=ObservedRun(abcd,parent=Span)\n" +
            $"original-text callback {SplitGraph};pending-parent=ObservedRun;pending-text=\n" +
            $"{nestedEvent}\nouter exception ArgumentException {ScopeError};tree={finalGraph}";
        await Assert.That(string.Join("\n", result.Events)).IsEqualTo(expected);
        await Assert.That(result.Error).IsTypeOf<ArgumentException>();
        await Assert.That(result.Error!.Message).IsEqualTo(ScopeError);
        await Assert.That(result.Position).IsEqualTo(FinalPosition);
        await Assert.That(result.Direction).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(result.Length).IsEqualTo(interrupted ? InterruptedLength : InsertedLength);
        await Assert.That(result.Range).IsEqualTo(interrupted ? "abcd" : "ab\r\ncd");
        await Assert.That(result.OriginalIsFirst).IsTrue();
        await Assert.That(result.PendingParentIsLast).IsTrue();
        await Assert.That(result.PendingText).IsEqualTo("cd");
        await Assert.That(result.ReturnOffset).IsEqualTo(interrupted ? -1 : NestedPosition);
        if (interrupted)
        {
            await Assert.That(result.NestedError).IsSameReferenceAs(result.Failure);
            await Assert.That(result.ReturnDirection).IsNull();
        }
        else
        {
            await Assert.That(result.NestedError).IsNull();
            await Assert.That(result.ReturnDirection).IsEqualTo(LogicalDirection.Backward);
        }
    }

    /// <summary>Captures the exact native callback transcript and resulting physical positions.</summary>
    /// <param name="scenario">The reentrant callback action.</param>
    /// <returns>The callback and final state observations.</returns>
    private static Observation Capture(string scenario)
    {
        var host = new TextBlock();
        var original = new ObservedRun { Text = "abcd" };
        var span = new Span(original);
        host.Inlines.Add(span);
        var point = original.ContentStart.GetPositionAtOffset(SplitOffset)!;
        var failure = new InvalidOperationException("original callback");
        ObservedRun? pending = null;
        TextPointer? returned = null;
        Exception? nestedError = null;
        List<string> events = [];
        string State() => Describe(span.Inlines);
        EventHandler observer = (_, _) =>
        {
            events.Add($"original-text callback {State()};pending-parent={pending?.Parent?.GetType().Name};pending-text={pending?.Text}");
            if (scenario != "throw-callback")
            {
                return;
            }

            throw failure;
        };
        var descriptor = DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run));
        descriptor.AddValueChanged(original, observer);
        ObservedRun.Initializing.Value = child =>
        {
            pending = child;
            events.Add($"init child={child.Text},parent={child.Parent?.GetType().Name};tree={State()}");
            var insertion = scenario == "point" ? point : child.ContentStart;
            (returned, nestedError) = InsertAndRecord(insertion, events, State, "nested");
        };
        Exception? error = null;
        try
        {
            (_, error) = InsertAndRecord(point, events, State, "outer");
        }
        finally
        {
            ObservedRun.Initializing.Value = null;
            descriptor.RemoveValueChanged(original, observer);
        }

        return new(
            events,
            error,
            nestedError,
            failure,
            host.ContentStart.GetOffsetToPosition(point),
            point.LogicalDirection,
            host.ContentStart.GetOffsetToPosition(host.ContentEnd),
            new TextRange(host.ContentStart, host.ContentEnd).Text,
            ReferenceEquals(span.Inlines.FirstInline, original),
            ReferenceEquals(pending?.Parent, span.Inlines.LastInline),
            pending?.Text,
            returned is null ? -1 : host.ContentStart.GetOffsetToPosition(returned),
            returned?.LogicalDirection);
    }

    /// <summary>Captures insertion success or failure before reading the resulting graph.</summary>
    /// <param name="point">The insertion point.</param>
    /// <param name="events">The callback transcript.</param>
    /// <param name="state">The current graph reader.</param>
    /// <param name="label">The insertion's transcript label.</param>
    /// <returns>The returned pointer or the propagated failure.</returns>
    private static (TextPointer? Returned, Exception? Error) InsertAndRecord(TextPointer point, List<string> events, Func<string> state, string label)
    {
        try
        {
            var returned = point.InsertLineBreak();
            events.Add($"{label} success {state()}");
            return (returned, null);
        }
        catch (Exception exception)
        {
            events.Add($"{label} exception {exception.GetType().Name} {exception.Message};tree={state()}");
            return (null, exception);
        }
    }

    /// <summary>Describes the immediate physical siblings and their effective text.</summary>
    /// <param name="inlines">The span's physical children.</param>
    /// <returns>The native graph description.</returns>
    private static string Describe(InlineCollection inlines)
    {
        List<string> descriptions = [];
        foreach (Inline inline in inlines)
        {
            descriptions.Add(inline is Run run
                ? $"{run.GetType().Name}({run.Text},parent={run.Parent?.GetType().Name})"
                : inline.GetType().Name);
        }

        return string.Join("|", descriptions);
    }

    /// <summary>Runs document callbacks on an STA thread when supported.</summary>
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

    /// <summary>Provides the custom Run shell created by the native split algorithm.</summary>
    public sealed class ObservedRun : Run
    {
        /// <summary>Stores the one-shot callback for the current observation.</summary>
        internal static readonly AsyncLocal<Action<ObservedRun>?> Initializing = new();

        /// <inheritdoc/>
        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
            var callback = Initializing.Value;
            Initializing.Value = null;
            callback?.Invoke(this);
        }
    }

    /// <summary>The callback transcript and physical results of the interrupted outer insertion.</summary>
    /// <param name="Events">The callback transcript.</param>
    /// <param name="Error">The outer insertion error.</param>
    /// <param name="NestedError">The nested insertion error.</param>
    /// <param name="Failure">The injected text observer error.</param>
    /// <param name="Position">The original point's final offset.</param>
    /// <param name="Direction">The original point's gravity.</param>
    /// <param name="Length">The final host symbol length.</param>
    /// <param name="Range">The final physical text projection.</param>
    /// <param name="OriginalIsFirst">Whether the original run remains first in its span.</param>
    /// <param name="PendingParentIsLast">Whether the pending shell remains nested in the final trailing run.</param>
    /// <param name="PendingText">The pending shell's final effective text.</param>
    /// <param name="ReturnOffset">The nested returned point's final offset.</param>
    /// <param name="ReturnDirection">The nested returned point's gravity.</param>
    private sealed record Observation(
        List<string> Events,
        Exception? Error,
        Exception? NestedError,
        Exception Failure,
        int Position,
        LogicalDirection Direction,
        int Length,
        string Range,
        bool OriginalIsFirst,
        bool PendingParentIsLast,
        string? PendingText,
        int ReturnOffset,
        LogicalDirection? ReturnDirection);
}

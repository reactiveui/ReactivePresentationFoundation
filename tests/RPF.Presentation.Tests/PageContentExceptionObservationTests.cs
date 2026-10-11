// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks private page request task ownership without changing legacy loading failures.</summary>
public sealed class PageContentExceptionObservationTests
{
    /// <summary>Source failures retain their wait, routing, priority and pending-request behavior without leaking task faults.</summary>
    /// <param name="missingFile">Whether to load a nonexistent XAML file instead of an unsupported transport.</param>
    /// <param name="handled">Whether the dispatcher handles the source failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task SourceFailureRetainsLegacyBehaviorAndObservesPrivateTask(bool missingFile, bool handled)
    {
        var result = RunSourceFailure(missingFile, handled);
        var operation = result.Operation;
        var observed = operation.Task.IsFaulted && TaskFailureObservation.IsObserved(operation.Task);
        var taskFailure = operation.Task.Exception?.InnerException;
        await Assert.That(operation.Priority).IsEqualTo(DispatcherPriority.Normal);
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(result.PostedCount).IsEqualTo(1);
        await Assert.That(result.RoutedCount).IsEqualTo(1);
        await Assert.That(result.CompletedCount).IsEqualTo(0);
        await Assert.That(result.Routed!.GetType()).IsEqualTo(missingFile ? typeof(WebException) : typeof(NotSupportedException));
        await Assert.That(result.Propagated!.GetType()).IsEqualTo(result.Routed.GetType());
        await Assert.That(operation.Task.IsFaulted).IsEqualTo(!handled);
        if (handled)
        {
            // A handled legacy callback completes successfully; the synchronous caller retries loading.
            await Assert.That(operation.Task.IsCompletedSuccessfully).IsTrue();
            await Assert.That(result.Propagated).IsNotSameReferenceAs(result.Routed);
        }
        else
        {
            await Assert.That(result.Propagated).IsSameReferenceAs(result.Routed);
            await Assert.That(taskFailure).IsSameReferenceAs(result.Routed);
            await Assert.That(observed).IsTrue();
        }
    }

    /// <summary>Runs a source failure without consuming the operation task exception.</summary>
    /// <param name="missingFile">Whether to load a missing file.</param>
    /// <param name="handled">Whether to handle the dispatcher failure.</param>
    /// <returns>The operation, failures and event counts.</returns>
    private static (DispatcherOperation Operation, Exception? Routed, Exception? Propagated, int PostedCount, int RoutedCount, int CompletedCount) RunSourceFailure(bool missingFile, bool handled)
    {
        var source = missingFile
            ? new Uri(Path.Combine(Path.GetTempPath(), $"rpf-page-missing-{Guid.NewGuid():N}.xaml"))
            : new Uri("rpf-unsupported://example.test/page.fpage");
        var content = new PageContent { Source = source };
        var dispatcher = content.Dispatcher;
        DispatcherOperation? operation = null;
        Exception? routed = null;
        Exception? propagated = null;
        var postedCount = 0;
        var routedCount = 0;
        var completedCount = 0;
        void Posted(object? _, DispatcherHookEventArgs args)
        {
            operation = args.Operation;
            postedCount++;
        }

        void Unhandled(object _, DispatcherUnhandledExceptionEventArgs args)
        {
            routed = args.Exception;
            routedCount++;
            args.Handled = handled;
        }

        content.GetPageRootCompleted += (_, _) => completedCount++;
        dispatcher.Hooks.OperationPosted += Posted;
        dispatcher.UnhandledException += Unhandled;
        try
        {
            content.GetPageRootAsync(false);
            try
            {
                _ = content.GetPageRoot(false);
            }
            catch (Exception exception)
            {
                propagated = exception;
            }

            // An uncaught source error keeps WPF's pending request until cancellation.
            content.GetPageRootAsync(false);
            return (operation!, routed, propagated, postedCount, routedCount, completedCount);
        }
        finally
        {
            dispatcher.Hooks.OperationPosted -= Posted;
            dispatcher.UnhandledException -= Unhandled;
            content.GetPageRootAsyncCancel();
        }
    }
}

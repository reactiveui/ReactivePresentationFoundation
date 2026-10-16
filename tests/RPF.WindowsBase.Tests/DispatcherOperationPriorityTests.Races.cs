// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Checks finite foreign cancellation and post-claim callback accessibility.</summary>
public sealed partial class DispatcherOperationPriorityTests
{
    /// <summary>Foreign token cancellation competes with real heap changes without callback resurrection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForeignCancellationAndRepeatedSettersHaveOneTerminalWinner()
    {
        List<(bool Condition, string Message)> observations = [];
        for (var attempt = 0; attempt < RaceCount; attempt++)
        {
            var dispatcher = new Dispatcher();
            using var cancellation = new CancellationTokenSource();
            using var start = new ManualResetEventSlim();
            Exception? failure = null;
            var calls = 0;
            var operation = dispatcher.InvokeAsync(() => calls++, DispatcherPriority.Inactive, cancellation.Token);
            var worker = new Thread(() =>
            {
                try
                {
                    if (!start.Wait(TimeSpan.FromSeconds(TimeoutSeconds)))
                    {
                        throw new TimeoutException("The cancellation start gate was not released.");
                    }

                    cancellation.Cancel();
                }
                catch (Exception error)
                {
                    failure = error;
                }
            }) { IsBackground = true };
            worker.Start();
            start.Set();
            for (var index = 0; index < MoveCount; index++)
            {
                operation.Priority = index % PriorityCycle == 0 ? DispatcherPriority.Send : DispatcherPriority.Inactive;
            }

            observations.Add((worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)), "worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)) IsTrue "));
            observations.Add((failure is null, "failure IsNull "));
            var terminalPriority = operation.Priority;
            operation.Priority = DispatcherPriority.Normal;
            dispatcher.Pump();
            observations.Add((operation.Status == DispatcherOperationStatus.Aborted, "operation.Status IsEqualTo DispatcherOperationStatus.Aborted"));
            observations.Add((operation.Priority == terminalPriority, "operation.Priority IsEqualTo terminalPriority"));
            observations.Add((operation.Task.IsCanceled, "operation.Task.IsCanceled IsTrue "));
            observations.Add((calls == 0, "calls IsEqualTo 0"));
            observations.Add((Ready(dispatcher).Count == 0, "Ready(dispatcher).Count IsEqualTo 0"));
        }

        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Aborted subscribers run after the new claim gate and may post from another thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AbortedSubscriberDoesNotInheritTheNewClaimGate()
    {
        List<(bool Condition, string Message)> observations = [];
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Inactive);
        var accessible = false;
        operation.Aborted += (_, _) => accessible = CanPostFromWorker(dispatcher);
        var aborted = operation.Abort();
        dispatcher.Pump();
        observations.Add((aborted, "aborted IsTrue "));
        observations.Add((accessible, "accessible IsTrue "));
        observations.Add((operation.Status == DispatcherOperationStatus.Aborted, "operation.Status IsEqualTo DispatcherOperationStatus.Aborted"));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Uses a bounded foreign post to detect an unexpectedly held queue gate.</summary>
    /// <param name="dispatcher">The dispatcher whose queue must remain reachable.</param>
    /// <returns>Whether the worker completed without failure.</returns>
    private static bool CanPostFromWorker(Dispatcher dispatcher)
    {
        var posted = new ManualResetEventSlim();
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                _ = dispatcher.BeginInvoke(static () => { });
            }
            catch (Exception error)
            {
                failure = error;
            }
            finally
            {
                posted.Set();
            }
        }) { IsBackground = true };
        worker.Start();
        if (!posted.Wait(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            return false;
        }

        var joined = worker.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        if (joined)
        {
            posted.Dispose();
        }

        return joined && failure is null;
    }
}

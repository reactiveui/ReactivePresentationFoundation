// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks ComponentDispatcher modal nesting, edge-only events and unmatched-pop clamping on a dedicated thread.</summary>
public sealed class ComponentDispatcherParityModalTests
{
    /// <summary>The message text that a leave subscriber throws.</summary>
    private const string LeaveFailureText = "leave failure";

    /// <summary>Nested modal entries raise enter on the first entry and leave only when the last entry ends.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedModalEntriesRaiseOnlyOuterEdges()
    {
        var (events, states) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var trace = new List<string>();
            var modal = new List<bool>();
            ComponentDispatcher.EnterThreadModal += ComponentDispatcherParityHelpers.Record(trace, ComponentDispatcherParityHelpers.EnterToken);
            ComponentDispatcher.LeaveThreadModal += ComponentDispatcherParityHelpers.Record(trace, ComponentDispatcherParityHelpers.LeaveToken);
            ComponentDispatcher.PushModal();
            modal.Add(ComponentDispatcher.IsThreadModal);
            ComponentDispatcher.PushModal();
            modal.Add(ComponentDispatcher.IsThreadModal);
            ComponentDispatcher.PopModal();
            modal.Add(ComponentDispatcher.IsThreadModal);
            ComponentDispatcher.PopModal();
            modal.Add(ComponentDispatcher.IsThreadModal);
            return (string.Join(',', trace), string.Join(',', modal));
        });

        await Assert.That(events).IsEqualTo($"{ComponentDispatcherParityHelpers.EnterToken},{ComponentDispatcherParityHelpers.LeaveToken}");
        await Assert.That(states).IsEqualTo("True,True,True,False");
    }

    /// <summary>An unmatched pop clamps the modal count to zero without raising leave, so the next push raises enter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnmatchedPopClampsWithoutLeaveEvent()
    {
        var (events, states) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var trace = new List<string>();
            var modal = new List<bool>();
            ComponentDispatcher.EnterThreadModal += ComponentDispatcherParityHelpers.Record(trace, ComponentDispatcherParityHelpers.EnterToken);
            ComponentDispatcher.LeaveThreadModal += ComponentDispatcherParityHelpers.Record(trace, ComponentDispatcherParityHelpers.LeaveToken);
            ComponentDispatcher.PopModal();
            modal.Add(ComponentDispatcher.IsThreadModal);
            ComponentDispatcher.PushModal();
            modal.Add(ComponentDispatcher.IsThreadModal);
            return (string.Join(',', trace), string.Join(',', modal));
        });

        await Assert.That(events).IsEqualTo(ComponentDispatcherParityHelpers.EnterToken);
        await Assert.That(states).IsEqualTo("False,True");
    }

    /// <summary>Enter subscribers observe the modal state while leave subscribers observe the idle state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EdgeSubscribersObserveTheirModalState()
    {
        var observed = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var trace = new List<string>();
            ComponentDispatcher.EnterThreadModal += (_, _) => trace.Add($"enter:{ComponentDispatcher.IsThreadModal}");
            ComponentDispatcher.LeaveThreadModal += (_, _) => trace.Add($"leave:{ComponentDispatcher.IsThreadModal}");
            ComponentDispatcher.PushModal();
            ComponentDispatcher.PopModal();
            return string.Join(',', trace);
        });

        await Assert.That(observed).IsEqualTo("enter:True,leave:False");
    }

    /// <summary>A leave subscriber that throws propagates to the caller after the modal count has returned to idle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeaveSubscriberFailurePropagatesAfterReturningToIdle()
    {
        var (message, modal) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            EventHandler failing = static (_, _) => throw new InvalidOperationException(LeaveFailureText);
            ComponentDispatcher.LeaveThreadModal += failing;
            ComponentDispatcher.PushModal();
            string? caught = null;
            try
            {
                ComponentDispatcher.PopModal();
            }
            catch (InvalidOperationException exception)
            {
                caught = exception.Message;
            }

            return (caught, ComponentDispatcher.IsThreadModal);
        });

        await Assert.That(message).IsEqualTo(LeaveFailureText);
        await Assert.That(modal).IsFalse();
    }
}

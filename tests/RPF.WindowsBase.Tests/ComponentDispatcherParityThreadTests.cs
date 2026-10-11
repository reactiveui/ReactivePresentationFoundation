// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that ComponentDispatcher state and subscribers belong to the thread that registered them.</summary>
public sealed class ComponentDispatcherParityThreadTests
{
    /// <summary>Modal state and edge events registered on one thread are invisible to another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModalStateAndEdgeEventsDoNotCrossThreads()
    {
        var (nestedBefore, nestedAfter, ownModal, ownEvents) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var trace = new List<string>();
            ComponentDispatcher.EnterThreadModal += ComponentDispatcherParityHelpers.Record(trace, ComponentDispatcherParityHelpers.EnterToken);
            ComponentDispatcher.PushModal();
            var nested = ComponentDispatcherParityHelpers.RunOnThread(static () =>
            {
                var before = ComponentDispatcher.IsThreadModal;
                ComponentDispatcher.PushModal();
                return (Before: before, After: ComponentDispatcher.IsThreadModal);
            });
            return (nested.Before, nested.After, ComponentDispatcher.IsThreadModal, string.Join(',', trace));
        });

        await Assert.That(nestedBefore).IsFalse();
        await Assert.That(nestedAfter).IsTrue();
        await Assert.That(ownModal).IsTrue();
        await Assert.That(ownEvents).IsEqualTo(ComponentDispatcherParityHelpers.EnterToken);
    }

    /// <summary>The most recent keyboard message is stored per thread and starts empty on each thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentKeyboardMessageIsStoredPerThread()
    {
        var (own, other, ownAfterOther) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            ComponentDispatcher.UnsecureCurrentKeyboardMessage = new MSG { message = ComponentDispatcherParityHelpers.KeyDownMessage };
            var otherMessage = ComponentDispatcherParityHelpers.RunOnThread(static () => ComponentDispatcher.CurrentKeyboardMessage.message);
            return (ComponentDispatcher.CurrentKeyboardMessage.message, otherMessage, ComponentDispatcher.UnsecureCurrentKeyboardMessage.message);
        });

        await Assert.That(own).IsEqualTo(ComponentDispatcherParityHelpers.KeyDownMessage);
        await Assert.That(other).IsEqualTo(0);
        await Assert.That(ownAfterOther).IsEqualTo(ComponentDispatcherParityHelpers.KeyDownMessage);
    }

    /// <summary>Idle subscribers hear only raises from their own thread, with a null sender and the shared empty arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdleSubscribersReceiveOnlyOwnThreadRaisesWithEmptyArguments()
    {
        var (afterOtherRaise, afterOwnRaise, observed) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var trace = new List<string>();
            ComponentDispatcher.ThreadIdle += (sender, args) => trace.Add($"{sender is null}:{ReferenceEquals(args, EventArgs.Empty)}");
            ComponentDispatcherParityHelpers.RunOnThread(static () => ComponentDispatcher.RaiseIdle());
            var afterOtherRaise = trace.Count;
            ComponentDispatcher.RaiseIdle();
            return (afterOtherRaise, trace.Count, string.Join(',', trace));
        });

        await Assert.That(afterOtherRaise).IsEqualTo(0);
        await Assert.That(afterOwnRaise).IsEqualTo(1);
        await Assert.That(observed).IsEqualTo("True:True");
    }

    /// <summary>Adding a handler twice and removing it once leaves one registration, and removing an unknown handler is a no-op.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EachRemovalDetachesOneRegistration()
    {
        var (afterFirstRaise, afterSecondRaise) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var trace = new List<string>();
            var handler = ComponentDispatcherParityHelpers.Record(trace, ComponentDispatcherParityHelpers.IdleToken);
            var unknown = ComponentDispatcherParityHelpers.Record([], ComponentDispatcherParityHelpers.IdleToken);
            ComponentDispatcher.ThreadIdle += handler;
            ComponentDispatcher.ThreadIdle += handler;
            ComponentDispatcher.ThreadIdle -= handler;
            ComponentDispatcher.ThreadIdle -= unknown;
            ComponentDispatcher.RaiseIdle();
            var first = trace.Count;
            ComponentDispatcher.ThreadIdle -= handler;
            ComponentDispatcher.RaiseIdle();
            return (first, trace.Count);
        });

        await Assert.That(afterFirstRaise).IsEqualTo(1);
        await Assert.That(afterSecondRaise).IsEqualTo(1);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks ComponentDispatcher keyboard dispatch, handled-message semantics, mutation and handler ordering on a dedicated thread.</summary>
public sealed class ComponentDispatcherParityMessageTests
{
    /// <summary>The trace label of the first-chance stage.</summary>
    private const string FilterLabel = "filter";

    /// <summary>The trace label of the second-chance stage.</summary>
    private const string PreprocessLabel = "preprocess";

    /// <summary>The trace text for a filter record that observed the initial message without a handled flag.</summary>
    private static readonly string FilterObservedInitial = $"filter:{ComponentDispatcherParityHelpers.KeyDownMessage}:False";

    /// <summary>The trace text for a preprocess record that observed the initial message without a handled flag.</summary>
    private static readonly string PreprocessObservedInitial = $"preprocess:{ComponentDispatcherParityHelpers.KeyDownMessage}:False";

    /// <summary>Without subscribers the message is not handled, unchanged, and not recorded as the current message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RaiseWithoutSubscribersReturnsFalseAndLeavesMessageUnchanged()
    {
        var (handled, message, current) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var msg = new MSG { message = ComponentDispatcherParityHelpers.KeyDownMessage };
            var result = ComponentDispatcher.RaiseThreadMessage(ref msg);
            return (result, msg.message, ComponentDispatcher.CurrentKeyboardMessage.message);
        });

        await Assert.That(handled).IsFalse();
        await Assert.That(message).IsEqualTo(ComponentDispatcherParityHelpers.KeyDownMessage);
        await Assert.That(current).IsEqualTo(0);
    }

    /// <summary>A filter that handles the message stops dispatch before the preprocess stage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledFilterStopsBeforePreprocess()
    {
        var (handled, trace) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var calls = new List<string>();
            ComponentDispatcher.ThreadFilterMessage += ComponentDispatcherParityHelpers.Handle(calls, FilterLabel);
            ComponentDispatcher.ThreadPreprocessMessage += ComponentDispatcherParityHelpers.Observe(calls, PreprocessLabel);
            var msg = new MSG { message = ComponentDispatcherParityHelpers.KeyDownMessage };
            var result = ComponentDispatcher.RaiseThreadMessage(ref msg);
            return (result, string.Join(',', calls));
        });

        await Assert.That(handled).IsTrue();
        await Assert.That(trace).IsEqualTo(FilterObservedInitial);
    }

    /// <summary>An unhandled message reaches the preprocess stage, and a preprocess handler marks it handled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnhandledFilterReachesPreprocessThatHandles()
    {
        var (handled, trace) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var calls = new List<string>();
            ComponentDispatcher.ThreadFilterMessage += ComponentDispatcherParityHelpers.Observe(calls, FilterLabel);
            ComponentDispatcher.ThreadPreprocessMessage += ComponentDispatcherParityHelpers.Handle(calls, PreprocessLabel);
            var msg = new MSG { message = ComponentDispatcherParityHelpers.KeyDownMessage };
            var result = ComponentDispatcher.RaiseThreadMessage(ref msg);
            return (result, string.Join(',', calls));
        });

        await Assert.That(handled).IsTrue();
        await Assert.That(trace).IsEqualTo($"{FilterObservedInitial},{PreprocessObservedInitial}");
    }

    /// <summary>When neither stage handles the message, both stages run and the result is false.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnhandledAfterBothStagesReturnsFalse()
    {
        var (handled, trace) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var calls = new List<string>();
            ComponentDispatcher.ThreadFilterMessage += ComponentDispatcherParityHelpers.Observe(calls, FilterLabel);
            ComponentDispatcher.ThreadPreprocessMessage += ComponentDispatcherParityHelpers.Observe(calls, PreprocessLabel);
            var msg = new MSG { message = ComponentDispatcherParityHelpers.KeyDownMessage };
            var result = ComponentDispatcher.RaiseThreadMessage(ref msg);
            return (result, string.Join(',', calls));
        });

        await Assert.That(handled).IsFalse();
        await Assert.That(trace).IsEqualTo($"{FilterObservedInitial},{PreprocessObservedInitial}");
    }

    /// <summary>Filter subscribers after a handling subscriber still run and observe the shared handled flag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LaterFilterSubscribersObserveSharedHandledFlag()
    {
        var (handled, trace) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var calls = new List<string>();
            ComponentDispatcher.ThreadFilterMessage += ComponentDispatcherParityHelpers.Handle(calls, "first");
            ComponentDispatcher.ThreadFilterMessage += ComponentDispatcherParityHelpers.Observe(calls, "second");
            ComponentDispatcher.ThreadPreprocessMessage += ComponentDispatcherParityHelpers.Observe(calls, PreprocessLabel);
            var msg = new MSG { message = ComponentDispatcherParityHelpers.KeyDownMessage };
            var result = ComponentDispatcher.RaiseThreadMessage(ref msg);
            return (result, string.Join(',', calls));
        });

        await Assert.That(handled).IsTrue();
        await Assert.That(trace).IsEqualTo($"first:{ComponentDispatcherParityHelpers.KeyDownMessage}:False,second:{ComponentDispatcherParityHelpers.KeyDownMessage}:True");
    }

    /// <summary>A message replaced by one subscriber is seen by later subscribers and returned to the caller.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MessageChangesPropagateToLaterSubscribersAndCaller()
    {
        var (message, trace) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var calls = new List<string>();
            ComponentDispatcher.ThreadFilterMessage += ComponentDispatcherParityHelpers.Mutate(calls, "first", ComponentDispatcherParityHelpers.MutatedMessage);
            ComponentDispatcher.ThreadFilterMessage += ComponentDispatcherParityHelpers.Observe(calls, "second");
            var msg = new MSG { message = ComponentDispatcherParityHelpers.KeyDownMessage };
            _ = ComponentDispatcher.RaiseThreadMessage(ref msg);
            return (msg.message, string.Join(',', calls));
        });

        await Assert.That(message).IsEqualTo(ComponentDispatcherParityHelpers.MutatedMessage);
        await Assert.That(trace).IsEqualTo($"first:{ComponentDispatcherParityHelpers.MutatedMessage}:False,second:{ComponentDispatcherParityHelpers.MutatedMessage}:False");
    }

    /// <summary>A failing filter propagates its exception and prevents the preprocess stage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FilterFailureStopsDispatchBeforePreprocess()
    {
        var (caught, preprocessCount) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var calls = new List<string>();
            ComponentDispatcher.ThreadFilterMessage += ComponentDispatcherParityHelpers.Fail();
            ComponentDispatcher.ThreadPreprocessMessage += ComponentDispatcherParityHelpers.Observe(calls, PreprocessLabel);
            var msg = new MSG { message = ComponentDispatcherParityHelpers.KeyDownMessage };
            string? failure = null;
            try
            {
                _ = ComponentDispatcher.RaiseThreadMessage(ref msg);
            }
            catch (InvalidOperationException exception)
            {
                failure = exception.Message;
            }

            return (failure, calls.Count);
        });

        await Assert.That(caught).IsEqualTo($"{ComponentDispatcherParityHelpers.FailureText}:{ComponentDispatcherParityHelpers.KeyDownMessage}:False");
        await Assert.That(preprocessCount).IsEqualTo(0);
    }

    /// <summary>A handler added with CriticalAddThreadPreprocessMessageHandlerFirst runs first, and CriticalRemove detaches it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CriticalAddAndRemoveOrderPreprocessHandlers()
    {
        var (first, second, third) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var calls = new List<string>();
            var named = ComponentDispatcherParityHelpers.Observe(calls, "A");
            var front = ComponentDispatcherParityHelpers.Observe(calls, "B");
            ComponentDispatcher.ThreadPreprocessMessage += named;
            ComponentDispatcher.CriticalAddThreadPreprocessMessageHandlerFirst(front);
            var msg = new MSG { message = ComponentDispatcherParityHelpers.KeyDownMessage };
            _ = ComponentDispatcher.RaiseThreadMessage(ref msg);
            var firstRaise = string.Join(',', calls);
            calls.Clear();
            ComponentDispatcher.CriticalRemoveThreadPreprocessMessageHandlerFirst(front);
            _ = ComponentDispatcher.RaiseThreadMessage(ref msg);
            var secondRaise = string.Join(',', calls);
            calls.Clear();
            ComponentDispatcher.CriticalRemoveThreadPreprocessMessageHandlerFirst(front);
            _ = ComponentDispatcher.RaiseThreadMessage(ref msg);
            return (firstRaise, secondRaise, string.Join(',', calls));
        });

        await Assert.That(first).IsEqualTo($"B:{ComponentDispatcherParityHelpers.KeyDownMessage}:False,A:{ComponentDispatcherParityHelpers.KeyDownMessage}:False");
        await Assert.That(second).IsEqualTo($"A:{ComponentDispatcherParityHelpers.KeyDownMessage}:False");
        await Assert.That(third).IsEqualTo($"A:{ComponentDispatcherParityHelpers.KeyDownMessage}:False");
    }

    /// <summary>CriticalRemove detaches only the first occurrence of a handler registered twice.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CriticalRemoveDetachesOnlyOneOccurrence()
    {
        var trace = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var calls = new List<string>();
            var named = ComponentDispatcherParityHelpers.Observe(calls, "A");
            ComponentDispatcher.ThreadPreprocessMessage += named;
            ComponentDispatcher.ThreadPreprocessMessage += named;
            ComponentDispatcher.CriticalRemoveThreadPreprocessMessageHandlerFirst(named);
            var msg = new MSG { message = ComponentDispatcherParityHelpers.KeyDownMessage };
            _ = ComponentDispatcher.RaiseThreadMessage(ref msg);
            return string.Join(',', calls);
        });

        await Assert.That(trace).IsEqualTo($"A:{ComponentDispatcherParityHelpers.KeyDownMessage}:False");
    }
}

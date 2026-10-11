// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the handler list behind the static resource events behaves as a multicast delegate and scales to many subscribers.</summary>
public sealed class StaticEventHandlerListTests
{
    /// <summary>The number of subscribers in the scaling test.</summary>
    private const int ManySubscribers = 200_000;

    /// <summary>The number of subscriptions after three additions.</summary>
    private const int ThreeSubscriptions = 3;

    /// <summary>The number of subscriptions after one of three is removed.</summary>
    private const int TwoSubscriptions = 2;

    /// <summary>The name of the first handler.</summary>
    private const string First = "first";

    /// <summary>The name of the second handler.</summary>
    private const string Second = "second";

    /// <summary>The name of a handler added during a raise.</summary>
    private const string Late = "late";

    /// <summary>The name of a handler removed during a raise.</summary>
    private const string Removed = "removed";

    /// <summary>The time the scaling test may take; a multicast delegate takes minutes for the same work.</summary>
    private static readonly TimeSpan ScalingBudget = TimeSpan.FromSeconds(10);

    /// <summary>Handlers are called in the order they subscribed, and a handler added twice is called twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandlersRunInSubscriptionOrderIncludingDuplicates()
    {
        var list = new HandlerList();
        List<string> calls = [];
        EventHandler first = (_, _) => calls.Add(First);
        EventHandler second = (_, _) => calls.Add(Second);
        list.Add(first);
        list.Add(second);
        list.Add(first);

        list.Raise(null, EventArgs.Empty);

        await Assert.That(calls).IsEquivalentTo([First, Second, First], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(list.Count).IsEqualTo(ThreeSubscriptions);
    }

    /// <summary>Removing a handler removes its latest subscription only, and removing one that is not subscribed does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemoveTakesTheLatestSubscription()
    {
        var list = new HandlerList();
        List<string> calls = [];
        EventHandler first = (_, _) => calls.Add(First);
        EventHandler second = (_, _) => calls.Add(Second);
        list.Add(first);
        list.Add(second);
        list.Add(first);

        list.Remove(first);
        list.Remove((_, _) => calls.Add(Late));
        list.Remove(null);
        list.Raise(null, EventArgs.Empty);

        await Assert.That(calls).IsEquivalentTo([First, Second], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(list.Count).IsEqualTo(TwoSubscriptions);
    }

    /// <summary>As with a multicast delegate, a handler removed during a raise still runs in it, and one added during a raise does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ARaiseCallsTheHandlersSubscribedWhenItStarted()
    {
        var list = new HandlerList();
        List<string> calls = [];
        EventHandler late = (_, _) => calls.Add(Late);
        EventHandler removed = (_, _) => calls.Add(Removed);
        list.Add((_, _) =>
        {
            calls.Add(First);
            list.Remove(removed);
            list.Add(late);
        });
        list.Add(removed);

        list.Raise(null, EventArgs.Empty);
        string[] firstRaise = [.. calls];
        calls.Clear();
        list.Raise(null, EventArgs.Empty);

        await Assert.That(firstRaise).IsEquivalentTo([First, Removed], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(calls).IsEquivalentTo([First, Late], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>The sender and arguments reach every handler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SenderAndArgumentsReachTheHandlers()
    {
        var list = new HandlerList();
        var sender = new object();
        var arguments = new MarkerEventArgs();
        object? seenSender = null;
        EventArgs? seenArguments = null;
        list.Add((source, e) => (seenSender, seenArguments) = (source, e));

        list.Raise(sender, arguments);

        await Assert.That(seenSender).IsSameReferenceAs(sender);
        await Assert.That(seenArguments).IsSameReferenceAs(arguments);
    }

    /// <summary>
    /// Many subscribers that each remove themselves when raised, as collected resource references do, take linear time: a multicast delegate
    /// copies every handler on each change.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ManySelfRemovingSubscribersScale()
    {
        var list = new HandlerList();
        var calls = 0;
        var started = Stopwatch.GetTimestamp();
        for (var index = 0; index < ManySubscribers; index++)
        {
            EventHandler? handler = null;
            handler = (_, _) =>
            {
                calls++;
                list.Remove(handler);
            };
            list.Add(handler);
        }

        list.Raise(null, EventArgs.Empty);
        list.Raise(null, EventArgs.Empty);
        var elapsed = Stopwatch.GetElapsedTime(started);

        await Assert.That(calls).IsEqualTo(ManySubscribers);
        await Assert.That(list.Count).IsEqualTo(0);
        await Assert.That(elapsed).IsLessThan(ScalingBudget);
    }

    /// <summary>Arguments that can be told apart from <see cref="EventArgs.Empty"/>.</summary>
    private sealed class MarkerEventArgs : EventArgs;

    /// <summary>Reaches the internal handler list of the framework through delegates bound once.</summary>
    private sealed class HandlerList
    {
        /// <summary>The internal type.</summary>
        private static readonly Type ListType = typeof(ResourceDictionary).Assembly.GetType("System.Windows.StaticEventHandlerList", throwOnError: true)!;

        /// <summary>Adds a handler.</summary>
        private readonly Action<EventHandler?> _add;

        /// <summary>Removes a handler.</summary>
        private readonly Action<EventHandler?> _remove;

        /// <summary>Raises the event.</summary>
        private readonly Action<object?, EventArgs> _raise;

        /// <summary>Reads the number of subscriptions.</summary>
        private readonly Func<int> _count;

        /// <summary>Initializes a new instance of the <see cref="HandlerList"/> class.</summary>
        internal HandlerList()
        {
            var instance = Activator.CreateInstance(ListType, nonPublic: true)!;
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
            _add = ListType.GetMethod(nameof(Add), Flags)!.CreateDelegate<Action<EventHandler?>>(instance);
            _remove = ListType.GetMethod(nameof(Remove), Flags)!.CreateDelegate<Action<EventHandler?>>(instance);
            _raise = ListType.GetMethod(nameof(Raise), Flags)!.CreateDelegate<Action<object?, EventArgs>>(instance);
            _count = ListType.GetProperty(nameof(Count), Flags)!.GetMethod!.CreateDelegate<Func<int>>(instance);
        }

        /// <summary>Gets the number of subscriptions.</summary>
        internal int Count => _count();

        /// <summary>Adds a handler.</summary>
        /// <param name="handler">The handler.</param>
        internal void Add(EventHandler? handler) => _add(handler);

        /// <summary>Removes a handler.</summary>
        /// <param name="handler">The handler.</param>
        internal void Remove(EventHandler? handler) => _remove(handler);

        /// <summary>Raises the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="arguments">The arguments.</param>
        internal void Raise(object? sender, EventArgs arguments) => _raise(sender, arguments);
    }
}

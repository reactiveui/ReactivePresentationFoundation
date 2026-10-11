// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the protected weak-list contract through an ordinary derived manager.</summary>
[NotInParallel]
public sealed class WeakEventManagerListenerListTests : WeakEventManager
{
    /// <summary>Counts the actual static handler invocations.</summary>
    private static int _staticCalls;

    /// <summary>Checks capacity constructors, ordering and removal of the last matching occurrence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListenerOrderAndDuplicateRemovalAreStable()
    {
        const int initialCapacity = 3;
        const int remainingListeners = 2;
        var list = new ListenerList(initialCapacity);
        var first = new Listener();
        var second = new Listener();
        await Assert.That(list.IsEmpty).IsTrue();
        list.Add(first);
        list.Add(second);
        list.Add(first);
        list.Remove(first);
        await Assert.That(list.Count).IsEqualTo(remainingListeners);
        await Assert.That(list[0]).IsSameReferenceAs(first);
        await Assert.That(list[1]).IsSameReferenceAs(second);
        list.Remove(first);
        list.Remove(second);
        list.Remove(second);
        await Assert.That(list.Count).IsEqualTo(0);
        await Assert.That(list.IsEmpty).IsTrue();
    }

    /// <summary>Checks nested use and replacement through the public reference parameter protocol.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrepareForWritingClonesOnlyWhileInUse()
    {
        const int writableListeners = 2;
        var original = new ListenerList();
        var first = new Listener();
        var second = new Listener();
        original.Add(first);
        var writable = original;
        await Assert.That(ListenerList.PrepareForWriting(ref writable)).IsFalse();
        await Assert.That(writable).IsSameReferenceAs(original);
        await Assert.That(original.BeginUse()).IsFalse();
        await Assert.That(original.BeginUse()).IsTrue();
        original.EndUse();
        await Assert.That(ListenerList.PrepareForWriting(ref writable)).IsTrue();
        writable.Add(second);
        await Assert.That(ReferenceEquals(writable, original)).IsFalse();
        await Assert.That(original.Count).IsEqualTo(1);
        await Assert.That(writable.Count).IsEqualTo(writableListeners);
        original.EndUse();
        writable = original;
        await Assert.That(ListenerList.PrepareForWriting(ref writable)).IsFalse();
    }

    /// <summary>Checks the shared empty list without mutating its process-wide instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyIsSharedAndCanBeClonedForWriting()
    {
        var empty = ListenerList.Empty;
        await Assert.That(ListenerList<EventArgs>.Empty).IsSameReferenceAs(empty);
        await Assert.That(ListenerList.Empty).IsSameReferenceAs(empty);
        await Assert.That(empty.Count).IsEqualTo(0);
        await Assert.That(empty.IsEmpty).IsTrue();
        _ = empty.BeginUse();
        var writable = empty;
        try
        {
            await Assert.That(ListenerList.PrepareForWriting(ref writable)).IsTrue();
        }
        finally
        {
            empty.EndUse();
        }

        writable.Add(new Listener());
        await Assert.That(writable.Count).IsEqualTo(1);
        await Assert.That(empty.Count).IsEqualTo(0);
    }

    /// <summary>Checks that stale references remain indexable until purge and disappear from clones.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeadListenersAreReportedAndPurged()
    {
        var list = new ListenerList();
        var dead = AddCollectibleListener(list);
        Collect();
        await Assert.That(dead.IsAlive).IsFalse();
        await Assert.That(list.Count).IsEqualTo(1);
        await Assert.That(list[0]).IsNull();
        await Assert.That(list.DeliverEvent(this, EventArgs.Empty, GetType())).IsTrue();
        await Assert.That(list.Clone().Count).IsEqualTo(0);
        await Assert.That(list.Purge()).IsTrue();
        await Assert.That(list.IsEmpty).IsTrue();
        await Assert.That(list.Purge()).IsFalse();
    }

    /// <summary>Checks the canonical static sentinel used for direct null listener entries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectNullListenerEntryUsesTheStaticSentinel()
    {
        var list = new ListenerList();
        list.Add(null!);
        await Assert.That(list.Count).IsEqualTo(1);
        await Assert.That(() => _ = list[0]).Throws<InvalidCastException>();
        await Assert.That(list.DeliverEvent(this, EventArgs.Empty, GetType())).IsFalse();
        await Assert.That(list.Purge()).IsFalse();
        await Assert.That(list.Clone().IsEmpty).IsTrue();
    }

    /// <summary>Checks typed handlers and legacy listeners on the same generic list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericDeliveryPreservesArgumentsAndLegacyFallback()
    {
        const int initialCapacity = 2;
        const int payloadValue = 7;
        var list = new ListenerList<PayloadArgs>(initialCapacity);
        var target = new HandlerTarget();
        var listener = new Listener();
        var args = new PayloadArgs(payloadValue);
        list.AddHandler(new EventHandler<PayloadArgs>(target.ReceiveTyped));
        list.Add(listener);
        var clone = list.Clone();
        await Assert.That(clone.GetType()).IsEqualTo(typeof(ListenerList<PayloadArgs>));
        await Assert.That(clone.DeliverEvent(this, args, GetType())).IsFalse();
        await Assert.That(target.Sender).IsSameReferenceAs(this);
        await Assert.That(target.Args).IsSameReferenceAs(args);
        await Assert.That((target.Args as PayloadArgs)?.Value == payloadValue).IsTrue();
        await Assert.That(listener.Args).IsSameReferenceAs(args);
        await Assert.That(listener.ManagerType).IsEqualTo(GetType());
        GC.KeepAlive(target);
        GC.KeepAlive(listener);
    }

    /// <summary>Checks that argument and delegate casts retain the canonical failure behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeliveryRejectsWrongDelegateAndArgumentTypes()
    {
        var plain = new ListenerList();
        plain.AddHandler(new Action(Collect));
        await Assert.That(() => plain.DeliverEvent(this, EventArgs.Empty, GetType())).Throws<InvalidCastException>();
        var typed = new ListenerList<PayloadArgs>();
        await Assert.That(() => typed.DeliverEvent(this, EventArgs.Empty, GetType())).Throws<InvalidCastException>();
        typed.AddHandler(new EventHandler(Ignore));
        await Assert.That(() => typed.DeliverEvent(this, new PayloadArgs(), GetType())).Throws<InvalidCastException>();
    }

    /// <summary>Checks multicast invocation and removal of one repeated delegate entry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MulticastAndStaticDelegatesKeepTheirInvocationSemantics()
    {
        const int targetCalls = 2;
        var list = new ListenerList();
        var target = new HandlerTarget();
        var staticCallsBeforeDelivery = _staticCalls;
        EventHandler handler = target.Receive;
        handler += target.Receive;
        handler += Ignore;
        list.AddHandler(handler);
        list.AddHandler(handler);
        list.RemoveHandler(handler);
        _ = list.DeliverEvent(this, EventArgs.Empty, GetType());
        await Assert.That(target.Calls).IsEqualTo(targetCalls);
        await Assert.That(_staticCalls).IsEqualTo(staticCallsBeforeDelivery + 1);
        await Assert.That(list.Count).IsEqualTo(1);
        list.RemoveHandler(handler);
        await Assert.That(list.IsEmpty).IsTrue();
        GC.KeepAlive(target);
    }

    /// <summary>Checks each clone retains the delegate while the original target remains live.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneRetainsHandlerWithoutRetainingTheOriginalList()
    {
        var target = new HandlerTarget();
        var clone = CreateHandlerClone(target);
        Collect();
        _ = clone.DeliverEvent(this, EventArgs.Empty, GetType());
        await Assert.That(target.Calls).IsEqualTo(1);
        GC.KeepAlive(target);
    }

    /// <summary>Checks the delegate retention table does not root a dead instance target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlerEntriesDoNotKeepTheirTargetsAlive()
    {
        var list = new ListenerList();
        var dead = AddCollectibleHandler(list);
        Collect();
        await Assert.That(dead.IsAlive).IsFalse();
        await Assert.That(list.DeliverEvent(this, EventArgs.Empty, GetType())).IsTrue();
        await Assert.That(list.Purge()).IsTrue();
        await Assert.That(list.IsEmpty).IsTrue();
    }

    /// <inheritdoc/>
    protected override void StartListening(object source) => throw new NotSupportedException("This fixture only exercises listener lists.");

    /// <inheritdoc/>
    protected override void StopListening(object source) => throw new NotSupportedException("This fixture only exercises listener lists.");

    /// <summary>Creates a weak legacy entry outside the collecting caller's stack frame.</summary>
    /// <param name="list">The list receiving the entry.</param>
    /// <returns>The weak observation.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleListener(ListenerList list)
    {
        var listener = new Listener();
        list.Add(listener);
        return new(listener);
    }

    /// <summary>Creates a weak delegate entry outside the collecting caller's stack frame.</summary>
    /// <param name="list">The list receiving the handler.</param>
    /// <returns>The weak target observation.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleHandler(ListenerList list)
    {
        var target = new HandlerTarget();
        list.AddHandler(new EventHandler(target.Receive));
        return new(target);
    }

    /// <summary>Creates a clone as the only surviving holder of a handler.</summary>
    /// <param name="target">The strongly live handler target.</param>
    /// <returns>The independently retained clone.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ListenerList CreateHandlerClone(HandlerTarget target)
    {
        var list = new ListenerList();
        EventHandler handler = target.Receive;
        list.AddHandler(handler);
        var clone = list.Clone();
        list.RemoveHandler(handler);
        return clone;
    }

    /// <summary>Collects weak targets and finalizable intermediates deterministically.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Weak-list lifetime regressions require explicit collection while the real listener list and held-root controls remain alive.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Supplies a genuine static delegate target.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="args">The event data.</param>
    private static void Ignore(object? sender, EventArgs args) => _staticCalls++;

    /// <summary>Supplies a distinct generic event argument type.</summary>
    /// <param name="value">The typed payload.</param>
    private sealed class PayloadArgs(int value = 0) : EventArgs
    {
        /// <summary>Gets the typed payload.</summary>
        public int Value { get; } = value;
    }

    /// <summary>Records accepted legacy notifications.</summary>
    private sealed class Listener : IWeakEventListener
    {
        /// <summary>Gets the last delivered event arguments.</summary>
        public EventArgs? Args { get; private set; }

        /// <summary>Gets the concrete manager type supplied to delivery.</summary>
        public Type? ManagerType { get; private set; }

        /// <inheritdoc/>
        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            ManagerType = managerType;
            Args = e;
            return true;
        }
    }

    /// <summary>Records ordinary and typed delegate invocations.</summary>
    private sealed class HandlerTarget
    {
        /// <summary>Gets the number of delivered calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the most recent sender.</summary>
        public object? Sender { get; private set; }

        /// <summary>Gets the most recent event arguments.</summary>
        public EventArgs? Args { get; private set; }

        /// <summary>Receives an ordinary event.</summary>
        /// <param name="sender">The source.</param>
        /// <param name="args">The event data.</param>
        public void Receive(object? sender, EventArgs args)
        {
            Calls++;
            Sender = sender;
            Args = args;
        }

        /// <summary>Receives an event with a specific argument type.</summary>
        /// <param name="sender">The source.</param>
        /// <param name="args">The event data.</param>
        public void ReceiveTyped(object? sender, PayloadArgs args) => Receive(sender, args);
    }
}

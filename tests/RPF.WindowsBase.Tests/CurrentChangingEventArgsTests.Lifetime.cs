// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Distinguishes product lifetime from ordinary strong event subscriptions.</summary>
public sealed partial class CurrentChangingEventArgsTests
{
    /// <summary>The bounded collection attempts.</summary>
    private const int CollectionAttempts = 8;

    /// <summary>An unsubscribed handler and its captured event are released while the publisher stays alive.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task RemovedSubscriberReleasesItsArguments()
    {
        var removedPublisher = new EventSource();
        var retainedPublisher = new EventSource();
        var removed = CreateSubscription(removedPublisher, remove: true);
        var retained = CreateSubscription(retainedPublisher, remove: false);
        for (var attempt = 0; attempt < CollectionAttempts && (removed.Subscriber.IsAlive || removed.Arguments.IsAlive); attempt++)
        {
            CollectReleasedArguments();
        }

        Require(!removed.Subscriber.IsAlive && !removed.Arguments.IsAlive, "Removing the handler releases its target and last argument while the source remains alive.");
        Require(retained.Subscriber.IsAlive && retained.Arguments.IsAlive, "A real attached subscription is a strong-retention positive control.");
        GC.KeepAlive(removedPublisher);
        GC.KeepAlive(retainedPublisher);
        return Task.CompletedTask;
    }

    /// <summary>Directly constructed arguments have no hidden product root.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ReleasedArgumentsHaveNoGlobalRoot()
    {
        var released = CreateReleasedArguments();
        var held = new CurrentChangingEventArgs();
        var retained = new WeakReference(held);
        for (var attempt = 0; attempt < CollectionAttempts && released.IsAlive; attempt++)
        {
            CollectReleasedArguments();
        }

        Require(!released.IsAlive, "An otherwise unreachable event is collectible.");
        Require(retained.IsAlive && held.IsCancelable, "The deliberately retained event remains available.");
        GC.KeepAlive(held);
        return Task.CompletedTask;
    }

    /// <summary>Creates the only strong subscriber and event roots through an actual event.</summary>
    /// <param name="publisher">The retained publisher.</param>
    /// <param name="remove">Whether to remove the created handler.</param>
    /// <returns>Weak observations of the subscriber and its last event.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Subscriber, WeakReference Arguments) CreateSubscription(EventSource publisher, bool remove)
    {
        var subscriber = new Subscriber();
        var arguments = new CurrentChangingEventArgs();
        publisher.CurrentChanging += subscriber.OnCurrentChanging;
        publisher.Publish(arguments);
        Require(subscriber.LastWasCancelable, "The real handler accepted and retained the event.");
        if (remove)
        {
            publisher.CurrentChanging -= subscriber.OnCurrentChanging;
        }

        return (new WeakReference(subscriber), new WeakReference(arguments));
    }

    /// <summary>Ends the strong lifetime before the collection observer starts.</summary>
    /// <returns>A weak argument reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateReleasedArguments() => new(new CurrentChangingEventArgs());

    /// <summary>Separates weak release from deliberately retained positive controls.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Forced collection distinguishes removed event subscriptions and released arguments from deliberately retained positive controls.")]
    private static void CollectReleasedArguments()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>A real event consumer retains its last event until the consumer is released.</summary>
    private sealed class Subscriber
    {
        /// <summary>The last event accepted by this consumer.</summary>
        private CurrentChangingEventArgs? _last;

        /// <summary>Gets whether the event actually reached the consumer.</summary>
        public bool LastWasCancelable => _last is { IsCancelable: true };

        /// <summary>Retains the event passed through the actual delegate.</summary>
        /// <param name="sender">The event source.</param>
        /// <param name="e">The supplied event.</param>
        public void OnCurrentChanging(object? sender, CurrentChangingEventArgs e) => _last = e;
    }
}

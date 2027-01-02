// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation.Tests.WeakEventManagerAot;

/// <summary>Exercises named weak event subscriptions through inherited attributes.</summary>
public sealed class WeakEventManagerAotTests
{
    /// <summary>Names the event reached only through reflection.</summary>
    private const string EventName = "Changed";

    /// <summary>Retains the event metadata needed to attach and detach delivery.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task NamedEventIsPreservedAndDelivered()
    {
        var source = new EventSource();
        var calls = 0;
        EventHandler<EventArgs> handler = (_, _) => calls++;
        WeakEventManager<EventSource, EventArgs>.AddHandler(source, EventName, handler);
        var subscribed = source.Subscribers;
        source.Raise();
        WeakEventManager<EventSource, EventArgs>.RemoveHandler(source, EventName, handler);
        var detached = source.Subscribers;
        source.Raise();
        await Assert.That(subscribed).IsEqualTo(1);
        await Assert.That(detached).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(1);
        GC.KeepAlive(handler);
    }

    /// <summary>Retains inherited public events on the declared source type.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task InheritedEventIsPreservedAndDelivered()
    {
        var source = new DerivedEventSource();
        var calls = 0;
        EventHandler<EventArgs> handler = (_, _) => calls++;
        WeakEventManager<DerivedEventSource, EventArgs>.AddHandler(source, EventName, handler);
        var subscribed = source.Subscribers;
        source.Raise();
        WeakEventManager<DerivedEventSource, EventArgs>.RemoveHandler(source, EventName, handler);
        var detached = source.Subscribers;
        source.Raise();
        await Assert.That(subscribed).IsEqualTo(1);
        await Assert.That(detached).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(1);
        GC.KeepAlive(handler);
    }

    /// <summary>Exposes an event accessed by name only.</summary>
    public class EventSource
    {
        /// <summary>Stores the currently attached delivery delegates.</summary>
        private EventHandler<EventArgs>? _changed;

        /// <summary>Occurs when the source raises a change.</summary>
        public event EventHandler<EventArgs>? Changed
        {
            add
            {
                _changed += value;
                Subscribers++;
            }

            remove
            {
                _changed -= value;
                Subscribers--;
            }
        }

        /// <summary>Gets the number of attached delivery delegates.</summary>
        public int Subscribers { get; private set; }

        /// <summary>Raises the event.</summary>
        public void Raise() => _changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Inherits the public source event.</summary>
    public sealed class DerivedEventSource : EventSource;
}

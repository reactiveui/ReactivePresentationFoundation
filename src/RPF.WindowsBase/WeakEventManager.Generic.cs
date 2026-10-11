// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace System.Windows;

#nullable disable annotations

/// <summary>Provides weak handler subscriptions to a public event selected by name.</summary>
/// <remarks>The source type's public events are preserved for name-based lookup when trimming or publishing Native AOT.</remarks>
/// <typeparam name="TEventSource">The declared type exposing the event.</typeparam>
/// <typeparam name="TEventArgs">The event arguments received by handlers.</typeparam>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225:Make class sealed", Justification = "The canonical WPF generic manager is nonsealed and exposes only a private constructor.")]
public class WeakEventManager<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicEvents)] TEventSource, TEventArgs> : WeakEventManager
    where TEventArgs : EventArgs
{
    /// <summary>The public event selected from the declared source type.</summary>
    private readonly EventInfo _eventInfo;

    /// <summary>The event's delegate type bound to the base delivery method.</summary>
    private readonly Delegate _handler;

    /// <summary>Initializes a new instance of the <see cref="WeakEventManager{TEventSource, TEventArgs}"/> class.</summary>
    /// <param name="eventName">The case-sensitive public event name.</param>
    private WeakEventManager(string eventName)
    {
        _eventInfo = typeof(TEventSource).GetEvent(eventName) ?? throw new ArgumentException($"'{eventName}' event not found on type '{typeof(TEventSource).FullName}'.");
        _handler = Delegate.CreateDelegate(_eventInfo.EventHandlerType!, this, DeliverEventMethodInfo);
    }

    /// <summary>Adds a handler whose target is held weakly for the named source event.</summary>
    /// <param name="source">The event source, or null for a static event.</param>
    /// <param name="eventName">The case-sensitive public event name.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddHandler(TEventSource source, string eventName, EventHandler<TEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager(eventName).ProtectedAddHandler(source, handler);
    }

    /// <summary>Removes the last matching handler for the named source event.</summary>
    /// <param name="source">The event source, or null for a static event.</param>
    /// <param name="eventName">The case-sensitive public event name.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveHandler(TEventSource source, string eventName, EventHandler<TEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager(eventName).ProtectedRemoveHandler(source, handler);
    }

    /// <summary>Creates a listener list that delivers the declared event arguments.</summary>
    /// <returns>A new typed listener list.</returns>
    protected override ListenerList NewListenerList() => new ListenerList<TEventArgs>();

    /// <summary>Attaches the adapted delivery delegate to the selected event.</summary>
    /// <param name="source">The event source, or null for a static event.</param>
    protected override void StartListening(object source) => _eventInfo.AddEventHandler(source, _handler);

    /// <summary>Detaches the adapted delivery delegate from the selected event.</summary>
    /// <param name="source">The event source, or null for a static event.</param>
    protected override void StopListening(object source) => _eventInfo.RemoveEventHandler(source, _handler);

    /// <summary>Finds or creates the current thread's manager for the declared source type and event name.</summary>
    /// <param name="eventName">The case-sensitive public event name.</param>
    /// <returns>The registered manager for the named event.</returns>
    private static WeakEventManager<TEventSource, TEventArgs> CurrentManager(string eventName)
    {
        var manager = (WeakEventManager<TEventSource, TEventArgs>)GetCurrentNamedManager(typeof(TEventSource), eventName);
        if (manager is null)
        {
            manager = new(eventName);
            SetCurrentNamedManager(typeof(TEventSource), eventName, manager);
        }

        return manager;
    }
}

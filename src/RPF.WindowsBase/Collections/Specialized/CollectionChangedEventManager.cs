// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace System.Collections.Specialized;

#nullable disable annotations

/// <summary>Manages weak listeners for the <see cref="INotifyCollectionChanged.CollectionChanged"/> event.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225", Justification = "Preserves WPF's nonsealed collection-change manager with a private constructor.")]
public class CollectionChangedEventManager : WeakEventManager
{
    /// <summary>Initializes a new instance of the <see cref="CollectionChangedEventManager"/> class.</summary>
    private CollectionChangedEventManager()
    {
    }

    /// <summary>Gets the event manager registered on the current thread.</summary>
    private static CollectionChangedEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(CollectionChangedEventManager);
            var manager = (CollectionChangedEventManager)GetCurrentManager(managerType);
            if (manager is null)
            {
                manager = new();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }

    /// <summary>Adds a listener to the given collection's event.</summary>
    /// <param name="source">The collection to observe.</param>
    /// <param name="listener">The listener to add.</param>
    public static void AddListener(INotifyCollectionChanged source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);
        CurrentManager.ProtectedAddListener(source, listener);
    }

    /// <summary>Removes a listener from the given collection's event.</summary>
    /// <param name="source">The observed collection, or null for a no-op.</param>
    /// <param name="listener">The listener to remove.</param>
    public static void RemoveListener(INotifyCollectionChanged source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        CurrentManager.ProtectedRemoveListener(source, listener);
    }

    /// <summary>Adds a handler to the given collection's event.</summary>
    /// <param name="source">The collection to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddHandler(INotifyCollectionChanged source, EventHandler<NotifyCollectionChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedAddHandler(source, handler);
    }

    /// <summary>Removes a handler from the given collection's event.</summary>
    /// <param name="source">The observed collection.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveHandler(INotifyCollectionChanged source, EventHandler<NotifyCollectionChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedRemoveHandler(source, handler);
    }

    /// <summary>Creates typed storage for the event's listeners and handlers.</summary>
    /// <returns>A new listener list.</returns>
    protected override ListenerList NewListenerList() => new ListenerList<NotifyCollectionChangedEventArgs>();

    /// <summary>Attaches to the collection's change event.</summary>
    /// <param name="source">The collection to observe.</param>
    protected override void StartListening(object source)
    {
        var typedSource = (INotifyCollectionChanged)source;
        typedSource.CollectionChanged += OnCollectionChanged;
    }

    /// <summary>Detaches from the collection's change event.</summary>
    /// <param name="source">The observed collection.</param>
    protected override void StopListening(object source)
    {
        var typedSource = (INotifyCollectionChanged)source;
        typedSource.CollectionChanged -= OnCollectionChanged;
    }

    /// <summary>Delivers a collection notification to its weak listeners.</summary>
    /// <param name="sender">The collection that raised the event.</param>
    /// <param name="args">The original notification arguments.</param>
    private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs args) => DeliverEvent(sender, args);
}

#nullable restore annotations

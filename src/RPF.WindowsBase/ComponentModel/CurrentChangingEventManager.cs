// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace System.ComponentModel;

#nullable disable annotations

/// <summary>Manages weak listeners for the <see cref="ICollectionView.CurrentChanging"/> event.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225", Justification = "WPF exposes a nonsealed CurrentChangingEventManager with a private constructor; preserve its exact API shape.")]
public class CurrentChangingEventManager : WeakEventManager
{
    /// <summary>Initializes a new instance of the <see cref="CurrentChangingEventManager"/> class.</summary>
    private CurrentChangingEventManager()
    {
    }

    /// <summary>Gets the event manager registered on the current thread.</summary>
    private static CurrentChangingEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(CurrentChangingEventManager);
            var manager = (CurrentChangingEventManager)GetCurrentManager(managerType);
            if (manager is null)
            {
                manager = new();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }

    /// <summary>Adds a listener to the given view's event.</summary>
    /// <param name="source">The view to observe.</param>
    /// <param name="listener">The listener to add.</param>
    public static void AddListener(ICollectionView source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);
        CurrentManager.ProtectedAddListener(source, listener);
    }

    /// <summary>Removes a listener from the given view's event.</summary>
    /// <param name="source">The observed view, or null for a no-op.</param>
    /// <param name="listener">The listener to remove.</param>
    public static void RemoveListener(ICollectionView source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        CurrentManager.ProtectedRemoveListener(source, listener);
    }

    /// <summary>Adds a handler to the given view's event.</summary>
    /// <param name="source">The view to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddHandler(ICollectionView source, EventHandler<CurrentChangingEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedAddHandler(source, handler);
    }

    /// <summary>Removes a handler from the given view's event.</summary>
    /// <param name="source">The observed view.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveHandler(ICollectionView source, EventHandler<CurrentChangingEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedRemoveHandler(source, handler);
    }

    /// <summary>Creates typed storage for the event's listeners and handlers.</summary>
    /// <returns>A new listener list.</returns>
    protected override ListenerList NewListenerList() => new ListenerList<CurrentChangingEventArgs>();

    /// <summary>Attaches to the view's current-changing event.</summary>
    /// <param name="source">The view to observe.</param>
    protected override void StartListening(object source)
    {
        var typedSource = (ICollectionView)source;
        typedSource.CurrentChanging += OnCurrentChanging;
    }

    /// <summary>Detaches from the view's current-changing event.</summary>
    /// <param name="source">The observed view.</param>
    protected override void StopListening(object source)
    {
        var typedSource = (ICollectionView)source;
        typedSource.CurrentChanging -= OnCurrentChanging;
    }

    /// <summary>Delivers a current-changing notification to its weak listeners.</summary>
    /// <param name="sender">The view that raised the event.</param>
    /// <param name="args">The original notification arguments, including cancellation state.</param>
    private void OnCurrentChanging(object sender, CurrentChangingEventArgs args) => DeliverEvent(sender, args);
}

#nullable restore annotations

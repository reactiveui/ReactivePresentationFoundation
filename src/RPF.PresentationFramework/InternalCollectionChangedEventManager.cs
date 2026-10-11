// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/GridViewRowPresenterBase.cs.
using System.Collections.Specialized;

namespace System.Windows.Controls;

/// <summary>Delivers the internal change notifications of a <see cref="GridViewColumnCollection"/> to the row presenters through weak references.</summary>
internal sealed class InternalCollectionChangedEventManager : WeakEventManager
{
    /// <summary>Initializes a new instance of the <see cref="InternalCollectionChangedEventManager"/> class.</summary>
    private InternalCollectionChangedEventManager()
    {
    }

    /// <summary>Gets the event manager registered on the current thread.</summary>
    private static InternalCollectionChangedEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(InternalCollectionChangedEventManager);
            if (GetCurrentManager(managerType) is InternalCollectionChangedEventManager manager)
            {
                return manager;
            }

            manager = new();
            SetCurrentManager(managerType, manager);
            return manager;
        }
    }

    /// <summary>Adds a handler to the internal change event of a collection.</summary>
    /// <param name="source">The collection to observe.</param>
    /// <param name="handler">The handler to add.</param>
    internal static void AddHandler(GridViewColumnCollection source, EventHandler<NotifyCollectionChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedAddHandler(source, handler);
    }

    /// <summary>Removes a handler from the internal change event of a collection.</summary>
    /// <param name="source">The observed collection.</param>
    /// <param name="handler">The handler to remove.</param>
    internal static void RemoveHandler(GridViewColumnCollection source, EventHandler<NotifyCollectionChangedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedRemoveHandler(source, handler);
    }

    /// <summary>Creates typed storage for the event's listeners and handlers.</summary>
    /// <returns>A new listener list.</returns>
    protected override ListenerList NewListenerList() => new ListenerList<NotifyCollectionChangedEventArgs>();

    /// <summary>Attaches to the internal change event of the collection.</summary>
    /// <param name="source">The collection to observe.</param>
    protected override void StartListening(object source) => ((GridViewColumnCollection)source).InternalCollectionChanged += OnCollectionChanged;

    /// <summary>Detaches from the internal change event of the collection.</summary>
    /// <param name="source">The observed collection.</param>
    protected override void StopListening(object source) => ((GridViewColumnCollection)source).InternalCollectionChanged -= OnCollectionChanged;

    /// <summary>Delivers a notification to the weak handlers.</summary>
    /// <param name="sender">The collection that raised the event.</param>
    /// <param name="args">The notification arguments.</param>
    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args) => DeliverEvent(sender!, args);
}

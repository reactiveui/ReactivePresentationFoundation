// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Publishes presentation lifetime changes for a framework element tree.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the event raised when an element is loaded for presentation.</summary>
    public static readonly RoutedEvent LoadedEvent = new(nameof(Loaded), RoutingStrategy.Direct);

    /// <summary>Identifies the event raised when an element leaves presentation.</summary>
    public static readonly RoutedEvent UnloadedEvent = new(nameof(Unloaded), RoutingStrategy.Direct);

    /// <summary>Stores whether the last presentation transition loaded this element.</summary>
    private bool _isLoaded;

    /// <summary>Stores the previous visual parent for pending transition cancellation.</summary>
    private Visual? _lifecycleParent;

    /// <summary>Stores the parent from which a pending unload detached this element.</summary>
    private Visual? _unloadParent;

    /// <summary>Stores the pending load callback.</summary>
    private Threading.DispatcherOperation? _pendingLoad;

    /// <summary>Stores the pending unload callback.</summary>
    private Threading.DispatcherOperation? _pendingUnload;

    /// <summary>Stores whether this element is itself a presentation root.</summary>
    private bool _presentationConnected;

    /// <summary>Gets whether this element has been loaded into its current presentation tree.</summary>
    public bool IsLoaded
    {
        get
        {
            VerifyAccess();
            return _isLoaded;
        }
    }

    /// <summary>Collects changed framework elements and publishes their loaded state.</summary>
    /// <param name="visual">The visual subtree.</param>
    /// <param name="loaded">The new state.</param>
    /// <param name="route">The parent-first event route.</param>
    internal static void CollectLifetimeRoute(Visual visual, bool loaded, List<FrameworkElement> route)
    {
        if (visual is FrameworkElement element && element._isLoaded != loaded)
        {
            element._isLoaded = loaded;
            route.Add(element);
        }

        foreach (var child in visual.VisualChildren)
        {
            CollectLifetimeRoute(child, loaded, route);
        }
    }

    /// <summary>Connects or disconnects the element's presentation source.</summary>
    /// <param name="connected">Whether the presentation source is connected.</param>
    internal void SetPresentationConnected(bool connected)
    {
        _presentationConnected = connected;
        if (connected)
        {
            BroadcastLifetime(true);
        }
        else
        {
            QueueUnload();
        }
    }

    /// <summary>Queues presentation changes after a visual parent changes.</summary>
    private void RefreshLoadedState()
    {
        var previous = _lifecycleParent;
        _lifecycleParent = VisualParent;
        if (VisualParent is null)
        {
            if (_pendingLoad is not null)
            {
                _ = _pendingLoad.Abort();
                _pendingLoad = null;
            }

            if (_isLoaded)
            {
                _unloadParent = previous;
                QueueUnload();
            }
        }
        else if (IsConnectedToPresentation())
        {
            if (_pendingUnload is not null && ReferenceEquals(_unloadParent, VisualParent))
            {
                _ = _pendingUnload.Abort();
                _pendingUnload = null;
                _unloadParent = null;
            }

            if (!_isLoaded || _pendingUnload is not null)
            {
                _pendingLoad ??= Dispatcher.BeginInvoke(CompleteLoad, Threading.DispatcherPriority.Loaded);
            }
        }
    }

    /// <summary>Determines whether an ancestor provides a connected presentation source.</summary>
    /// <returns>Whether the visual tree is connected.</returns>
    private bool IsConnectedToPresentation()
    {
        for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.VisualParent)
        {
            if (ancestor is FrameworkElement { _presentationConnected: true })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Queues an unload before any later load at the same dispatcher priority.</summary>
    private void QueueUnload() => _pendingUnload ??= Dispatcher.BeginInvoke(CompleteUnload, Threading.DispatcherPriority.Loaded);

    /// <summary>Loads the subtree after its pending visual changes settle.</summary>
    private void CompleteLoad()
    {
        _pendingLoad = null;
        if (!IsConnectedToPresentation())
        {
            return;
        }

        UpdateLayout();
        BroadcastLifetime(true);
    }

    /// <summary>Unloads the subtree after its presentation source or visual parent disappears.</summary>
    private void CompleteUnload()
    {
        _pendingUnload = null;
        _unloadParent = null;
        BroadcastLifetime(false);
    }

    /// <summary>Updates every subtree state before raising independent direct events in parent order.</summary>
    /// <param name="loaded">The new loaded state.</param>
    private void BroadcastLifetime(bool loaded)
    {
        var route = new List<FrameworkElement>();
        CollectLifetimeRoute(this, loaded, route);
        var routedEvent = loaded ? LoadedEvent : UnloadedEvent;
        foreach (var element in route)
        {
            element.RaiseEvent(new(routedEvent) { Source = element });
        }
    }
}

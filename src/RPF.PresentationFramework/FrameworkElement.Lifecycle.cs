// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Publishes presentation lifetime changes for a framework element tree.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the event raised when an element is loaded for presentation.</summary>
#nullable disable annotations
    public static readonly RoutedEvent LoadedEvent = EventManager.RegisterRoutedEvent(
        nameof(Loaded),
        RoutingStrategy.Direct,
        typeof(RoutedEventHandler),
        typeof(FrameworkElement));

    /// <summary>Identifies the event raised when an element leaves presentation.</summary>
    public static readonly RoutedEvent UnloadedEvent = EventManager.RegisterRoutedEvent(
        nameof(Unloaded),
        RoutingStrategy.Direct,
        typeof(RoutedEventHandler),
        typeof(FrameworkElement));
#nullable restore annotations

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

    /// <summary>Retains the originally pending loaded subtree until unload completion or cancellation.</summary>
    private List<FrameworkElement>? _pendingUnloadSnapshot;

    /// <summary>Owns a weak shutdown callback only while a deferred unload remains pending.</summary>
    private EventHandler? _pendingUnloadShutdown;

    /// <summary>Fences captured shutdown callbacks from a canceled or replaced deferred unload.</summary>
    private ulong _pendingUnloadVersion;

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

    /// <inheritdoc/>
    internal override bool IsPresentationRoot => _presentationConnected;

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

    /// <summary>Reconciles internal presentation work after state commitment and before public lifetime handlers.</summary>
    internal virtual void OnPresentationLifetimeChanged()
    {
    }

    /// <summary>Connects or disconnects the element's presentation source.</summary>
    /// <param name="connected">Whether the presentation source is connected.</param>
    internal void SetPresentationConnected(bool connected)
    {
        _presentationConnected = connected;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            UpdateIsVisibleCache();
        }
        catch (Exception exception)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        // An IsVisibleChanged handler can reconnect or disconnect this root.
        if (_presentationConnected != connected)
        {
            failure?.Throw();
            return;
        }

        try
        {
            if (connected)
            {
                if (_pendingUnload is not null)
                {
                    _ = _pendingUnload.Abort();
                    ReleasePendingUnloadOwnership();
                    _unloadParent = null;
                }

                BroadcastLifetime(true);
            }
            else if (Dispatcher.HasShutdownStarted)
            {
                BroadcastShutdownUnload();
            }
            else
            {
                QueueUnload();
            }
        }
        catch (Exception exception)
        {
            failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Captures the actual loaded subtree without changing normal deferred lifetime state.</summary>
    /// <param name="visual">The originally queued subtree.</param>
    /// <param name="snapshot">The parent-first loaded element snapshot.</param>
    private static void CapturePendingUnloadSnapshot(Visual visual, List<FrameworkElement> snapshot)
    {
        if (visual is FrameworkElement { _isLoaded: true } element)
        {
            snapshot.Add(element);
        }

        foreach (var child in visual.VisualChildren)
        {
            CapturePendingUnloadSnapshot(child, snapshot);
        }
    }

    /// <summary>Creates a callback that does not strongly root a closed window or detached subtree.</summary>
    /// <param name="target">The actual pending unload owner.</param>
    /// <param name="version">The specific pending unload revision.</param>
    /// <returns>The weak owner shutdown callback.</returns>
    private static EventHandler CreatePendingUnloadShutdown(WeakReference<FrameworkElement> target, ulong version) => (_, _) =>
    {
        if (!target.TryGetTarget(out var element))
        {
            return;
        }

        element.CompletePendingUnloadShutdown(version);
    };

    /// <summary>Attempts every independent unloaded node notification while preserving the first callback failure.</summary>
    /// <param name="route">The actual parent-first route whose unloaded state is already committed.</param>
    private static void RaiseUnloadRoute(List<FrameworkElement> route)
    {
        var failure = ReconcileLifetimeRoute(route, false);
        foreach (var element in route)
        {
            try
            {
                element.RaiseEvent(new(UnloadedEvent) { Source = element });
            }
            catch (Exception exception)
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Attempts every internal owner reconciliation before any public callback while retaining its first error.</summary>
    /// <param name="route">The actual committed parent-first route.</param>
    /// <param name="loaded">The state committed by this route.</param>
    /// <returns>The first internal failure, if any, without skipping independent peers.</returns>
    private static System.Runtime.ExceptionServices.ExceptionDispatchInfo? ReconcileLifetimeRoute(List<FrameworkElement> route, bool loaded)
    {
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        foreach (var element in route)
        {
            if (element._isLoaded != loaded)
            {
                continue;
            }

            try
            {
                element.OnPresentationLifetimeChanged();
            }
            catch (Exception exception)
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        return failure;
    }

    /// <summary>Preserves public loaded-event order and first-failure termination after all internal hooks have run.</summary>
    /// <param name="route">The actual committed parent-first loaded route.</param>
    private static void RaiseLoadedRoute(List<FrameworkElement> route)
    {
        var failure = ReconcileLifetimeRoute(route, true);
        foreach (var element in route)
        {
            if (element.Dispatcher.HasShutdownStarted)
            {
                break;
            }

            try
            {
                element.RaiseEvent(new(LoadedEvent) { Source = element });
            }
            catch (Exception exception)
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                break;
            }
        }

        failure?.Throw();
    }

    /// <summary>Queues presentation changes after a visual parent changes.</summary>
    private void RefreshLoadedState()
    {
        var previous = _lifecycleParent;
        _lifecycleParent = VisualParent;
        if (VisualParent is null || !IsConnectedToPresentation())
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
        else
        {
            if (_pendingUnload is not null && ReferenceEquals(_unloadParent, VisualParent))
            {
                _ = _pendingUnload.Abort();
                ReleasePendingUnloadOwnership();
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
        => FindPresentationRoot() is not null;

    /// <summary>Finds the nearest framework element that owns the connected presentation source.</summary>
    /// <returns>The connected presentation root, or null outside a presentation.</returns>
    private FrameworkElement? FindPresentationRoot()
    {
        for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.VisualParent)
        {
            if (ancestor is FrameworkElement { _presentationConnected: true } root)
            {
                return root;
            }
        }

        return null;
    }

    /// <summary>Queues an unload before any later load at the same dispatcher priority.</summary>
    private void QueueUnload()
    {
        if (_pendingUnload is not null)
        {
            return;
        }

        if (Dispatcher.HasShutdownStarted)
        {
            BroadcastShutdownUnload();
            return;
        }

        var snapshot = new List<FrameworkElement>();
        CapturePendingUnloadSnapshot(this, snapshot);
        _pendingUnload = Dispatcher.BeginInvoke(CompleteUnload, Threading.DispatcherPriority.Loaded);
        _pendingUnloadSnapshot = snapshot;
        _pendingUnloadVersion = unchecked(_pendingUnloadVersion + 1);
        _pendingUnloadShutdown = CreatePendingUnloadShutdown(new(this), _pendingUnloadVersion);
        Dispatcher.ShutdownStarted += _pendingUnloadShutdown;

        // Started handlers run before HasShutdownStarted is committed. An unload queued by
        // one of those handlers misses its captured invocation list and must retire at Finished.
        Dispatcher.ShutdownFinished += _pendingUnloadShutdown;
    }

    /// <summary>Loads the subtree after its pending visual changes settle.</summary>
    private void CompleteLoad()
    {
        _pendingLoad = null;
        if (_isLoaded || FindPresentationRoot() is not { } root)
        {
            return;
        }

        root.UpdateLayout();
        root.BroadcastLifetime(true);
    }

    /// <summary>Unloads the subtree after its presentation source or visual parent disappears.</summary>
    private void CompleteUnload()
    {
        ReleasePendingUnloadOwnership();
        _unloadParent = null;
        BroadcastLifetime(false);
    }

    /// <summary>Updates every subtree state before raising independent direct events in parent order.</summary>
    /// <param name="loaded">The new loaded state.</param>
    private void BroadcastLifetime(bool loaded)
    {
        var route = new List<FrameworkElement>();
        CollectLifetimeRoute(this, loaded, route);
        if (!loaded)
        {
            RaiseUnloadRoute(route);
            return;
        }

        RaiseLoadedRoute(route);
    }

    /// <summary>Unloads the actual subtree without scheduling onto an owner dispatcher that is retiring.</summary>
    private void BroadcastShutdownUnload()
    {
        _ = _pendingLoad?.Abort();
        _pendingLoad = null;
        var snapshot = _pendingUnloadSnapshot;
        _ = _pendingUnload?.Abort();
        ReleasePendingUnloadOwnership();
        _unloadParent = null;
        var route = new List<FrameworkElement>();
        CollectLifetimeRoute(this, false, route);
        if (snapshot is not null)
        {
            foreach (var element in snapshot)
            {
                if (element._isLoaded)
                {
                    element._isLoaded = false;
                    route.Add(element);
                }
            }
        }

        RaiseUnloadRoute(route);
    }

    /// <summary>Commits an uncanceled deferred unload before dispatcher queue cancellation loses its callbacks.</summary>
    /// <param name="version">The captured pending unload revision.</param>
    private void CompletePendingUnloadShutdown(ulong version)
    {
        if (_pendingUnloadShutdown is null || version != _pendingUnloadVersion)
        {
            return;
        }

        BroadcastShutdownUnload();
    }

    /// <summary>Releases pending snapshots and the weak shutdown registration before unload callbacks can reenter.</summary>
    private void ReleasePendingUnloadOwnership()
    {
        _pendingUnload = null;
        _pendingUnloadSnapshot = null;
        if (_pendingUnloadShutdown is null)
        {
            return;
        }

        Dispatcher.ShutdownStarted -= _pendingUnloadShutdown;
        Dispatcher.ShutdownFinished -= _pendingUnloadShutdown;
        _pendingUnloadShutdown = null;
    }
}

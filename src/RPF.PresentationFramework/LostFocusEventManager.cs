// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;

namespace System.Windows;

#nullable disable annotations

/// <summary>Manages weak listeners for the lost focus routed event.</summary>
[SuppressMessage("Design", "RCS1225", Justification = "WPF exposes a nonsealed LostFocusEventManager with a private constructor; preserve its exact API shape.")]
public class LostFocusEventManager : WeakEventManager
{
    /// <summary>Forwards lost focus notifications from the observed element to the weak listeners.</summary>
    private readonly RoutedEventHandler _lostFocusHandler;

    /// <summary>Initializes a new instance of the <see cref="LostFocusEventManager"/> class.</summary>
    private LostFocusEventManager()
    {
        _lostFocusHandler = OnLostFocus;
    }

    /// <summary>Gets the event manager registered on the current thread.</summary>
    private static LostFocusEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(LostFocusEventManager);
            var manager = (LostFocusEventManager)GetCurrentManager(managerType);
            if (manager is null)
            {
                manager = new();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }

    /// <summary>Adds a handler for the lost focus event of the given element.</summary>
    /// <param name="source">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddHandler(DependencyObject source, EventHandler<RoutedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedAddHandler(source, handler);
    }

    /// <summary>Removes a handler for the lost focus event of the given element.</summary>
    /// <param name="source">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveHandler(DependencyObject source, EventHandler<RoutedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedRemoveHandler(source, handler);
    }

    /// <summary>Adds a weak listener for the lost focus event of the given element.</summary>
    /// <param name="source">The element to observe.</param>
    /// <param name="listener">The listener to add.</param>
    public static void AddListener(DependencyObject source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);
        CurrentManager.ProtectedAddListener(source, listener);
    }

    /// <summary>Removes a weak listener for the lost focus event of the given element.</summary>
    /// <param name="source">The observed element, or null for a no-op.</param>
    /// <param name="listener">The listener to remove.</param>
    public static void RemoveListener(DependencyObject source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        CurrentManager.ProtectedRemoveListener(source, listener);
    }

    /// <summary>Creates typed storage for the event's listeners and handlers.</summary>
    /// <returns>A new listener list.</returns>
    protected override ListenerList NewListenerList() => new ListenerList<RoutedEventArgs>();

    /// <summary>Attaches to the element's lost focus routed event.</summary>
    /// <param name="source">The element to observe.</param>
    protected override void StartListening(object source) => FocusManager.AddLostFocusHandler((DependencyObject)source, _lostFocusHandler);

    /// <summary>Detaches from the element's lost focus routed event.</summary>
    /// <param name="source">The observed element.</param>
    protected override void StopListening(object source) => FocusManager.RemoveLostFocusHandler((DependencyObject)source, _lostFocusHandler);

    /// <summary>Delivers a lost focus notification to the weak listeners.</summary>
    /// <param name="sender">The element that raised the event.</param>
    /// <param name="args">The original routed event arguments.</param>
    private void OnLostFocus(object sender, RoutedEventArgs args) => DeliverEvent(sender, args);
}

#nullable restore annotations

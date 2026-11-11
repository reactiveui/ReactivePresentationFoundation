// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

/// <summary>Declares the manipulation routed events and state of an element.</summary>
public partial class UIElement
{
    /// <summary>Identifies the manipulation-enabled property.</summary>
    public static readonly DependencyProperty IsManipulationEnabledProperty = DependencyProperty.Register(
        nameof(IsManipulationEnabled),
        typeof(bool),
        typeof(UIElement),
        new(false));

    /// <summary>Identifies the manipulation starting routed event.</summary>
    public static readonly RoutedEvent ManipulationStartingEvent = EventManager.RegisterRoutedEvent(
        nameof(ManipulationStarting),
        RoutingStrategy.Bubble,
        typeof(EventHandler<ManipulationStartingEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the manipulation started routed event.</summary>
    public static readonly RoutedEvent ManipulationStartedEvent = EventManager.RegisterRoutedEvent(
        nameof(ManipulationStarted),
        RoutingStrategy.Bubble,
        typeof(EventHandler<ManipulationStartedEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the manipulation delta routed event.</summary>
    public static readonly RoutedEvent ManipulationDeltaEvent = EventManager.RegisterRoutedEvent(
        nameof(ManipulationDelta),
        RoutingStrategy.Bubble,
        typeof(EventHandler<ManipulationDeltaEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the manipulation inertia starting routed event.</summary>
    public static readonly RoutedEvent ManipulationInertiaStartingEvent = EventManager.RegisterRoutedEvent(
        nameof(ManipulationInertiaStarting),
        RoutingStrategy.Bubble,
        typeof(EventHandler<ManipulationInertiaStartingEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the manipulation boundary feedback routed event.</summary>
    public static readonly RoutedEvent ManipulationBoundaryFeedbackEvent = EventManager.RegisterRoutedEvent(
        nameof(ManipulationBoundaryFeedback),
        RoutingStrategy.Bubble,
        typeof(EventHandler<ManipulationBoundaryFeedbackEventArgs>),
        typeof(UIElement));

    /// <summary>Identifies the manipulation completed routed event.</summary>
    public static readonly RoutedEvent ManipulationCompletedEvent = EventManager.RegisterRoutedEvent(
        nameof(ManipulationCompleted),
        RoutingStrategy.Bubble,
        typeof(EventHandler<ManipulationCompletedEventArgs>),
        typeof(UIElement));

    /// <summary>Occurs when a manipulation is about to start.</summary>
    public event EventHandler<ManipulationStartingEventArgs> ManipulationStarting
    {
        add => AddHandler(ManipulationStartingEvent, value);
        remove => RemoveHandler(ManipulationStartingEvent, value);
    }

    /// <summary>Occurs when a manipulation started.</summary>
    public event EventHandler<ManipulationStartedEventArgs> ManipulationStarted
    {
        add => AddHandler(ManipulationStartedEvent, value);
        remove => RemoveHandler(ManipulationStartedEvent, value);
    }

    /// <summary>Occurs when the input device changes position during a manipulation.</summary>
    public event EventHandler<ManipulationDeltaEventArgs> ManipulationDelta
    {
        add => AddHandler(ManipulationDeltaEvent, value);
        remove => RemoveHandler(ManipulationDeltaEvent, value);
    }

    /// <summary>Occurs when the input device loses contact and inertia begins.</summary>
    public event EventHandler<ManipulationInertiaStartingEventArgs> ManipulationInertiaStarting
    {
        add => AddHandler(ManipulationInertiaStartingEvent, value);
        remove => RemoveHandler(ManipulationInertiaStartingEvent, value);
    }

    /// <summary>Occurs when the manipulation encounters a boundary.</summary>
    public event EventHandler<ManipulationBoundaryFeedbackEventArgs> ManipulationBoundaryFeedback
    {
        add => AddHandler(ManipulationBoundaryFeedbackEvent, value);
        remove => RemoveHandler(ManipulationBoundaryFeedbackEvent, value);
    }

    /// <summary>Occurs when a manipulation and inertia complete.</summary>
    public event EventHandler<ManipulationCompletedEventArgs> ManipulationCompleted
    {
        add => AddHandler(ManipulationCompletedEvent, value);
        remove => RemoveHandler(ManipulationCompletedEvent, value);
    }

    /// <summary>Gets or sets whether manipulation events are enabled on this element.</summary>
    public bool IsManipulationEnabled
    {
        get => (bool)GetValue(IsManipulationEnabledProperty)!;
        set => SetValue(IsManipulationEnabledProperty, value);
    }

    /// <summary>Invoked when a manipulation starting event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnManipulationStarting(ManipulationStartingEventArgs e)
    {
    }

    /// <summary>Invoked when a manipulation started event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnManipulationStarted(ManipulationStartedEventArgs e)
    {
    }

    /// <summary>Invoked when a manipulation delta event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnManipulationDelta(ManipulationDeltaEventArgs e)
    {
    }

    /// <summary>Invoked when a manipulation inertia starting event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnManipulationInertiaStarting(ManipulationInertiaStartingEventArgs e)
    {
    }

    /// <summary>Invoked when a manipulation boundary feedback event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnManipulationBoundaryFeedback(ManipulationBoundaryFeedbackEventArgs e)
    {
    }

    /// <summary>Invoked when a manipulation completed event reaches this element.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnManipulationCompleted(ManipulationCompletedEventArgs e)
    {
    }

    /// <summary>Registers the class handlers that dispatch manipulation events to the virtual methods.</summary>
    private static void RegisterManipulationClassHandlers()
    {
        RegisterClassHandler<ManipulationStartingEventArgs>(ManipulationStartingEvent, static (element, e) => element.OnManipulationStarting(e));
        RegisterClassHandler<ManipulationStartedEventArgs>(ManipulationStartedEvent, static (element, e) => element.OnManipulationStarted(e));
        RegisterClassHandler<ManipulationDeltaEventArgs>(ManipulationDeltaEvent, static (element, e) => element.OnManipulationDelta(e));
        RegisterClassHandler<ManipulationInertiaStartingEventArgs>(ManipulationInertiaStartingEvent, static (element, e) => element.OnManipulationInertiaStarting(e));
        RegisterClassHandler<ManipulationBoundaryFeedbackEventArgs>(ManipulationBoundaryFeedbackEvent, static (element, e) => element.OnManipulationBoundaryFeedback(e));
        RegisterClassHandler<ManipulationCompletedEventArgs>(ManipulationCompletedEvent, static (element, e) => element.OnManipulationCompleted(e));
    }

    /// <summary>Registers one class handler that forwards to an element virtual.</summary>
    /// <typeparam name="T">The routed event argument type.</typeparam>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="invoke">The virtual dispatch callback.</param>
    private static void RegisterClassHandler<T>(RoutedEvent routedEvent, Action<UIElement, T> invoke)
        where T : RoutedEventArgs =>
        EventManager.RegisterClassHandler(typeof(UIElement), routedEvent, new EventHandler<T>((sender, e) => invoke((UIElement)sender!, e)));
}

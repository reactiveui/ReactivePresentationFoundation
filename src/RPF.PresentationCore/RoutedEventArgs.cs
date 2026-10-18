// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Contains state information and event data associated with a routed event.</summary>
public class RoutedEventArgs : EventArgs
{
    /// <summary>The currently associated event identifier.</summary>
    private RoutedEvent _routedEvent;

    /// <summary>The current reporting source.</summary>
    private object _source;

    /// <summary>The first reporting source, retained across source adjustments.</summary>
    private object _originalSource;

    /// <summary>The number of active routes using this instance.</summary>
    private int _routeDepth;

    /// <summary>The original delegate for the active adapter invocation.</summary>
    private Delegate _dispatchHandler;

    /// <summary>The active registration's compatibility or typed adapter.</summary>
    private EventHandler<RoutedEventArgs> _dispatchAdapter;

    /// <summary>Initializes a new instance of the <see cref="RoutedEventArgs"/> class.</summary>
    public RoutedEventArgs()
        : this(null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RoutedEventArgs"/> class with an event identifier.</summary>
    /// <param name="routedEvent">The event identifier.</param>
    public RoutedEventArgs(RoutedEvent routedEvent)
        : this(routedEvent, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RoutedEventArgs"/> class with an event identifier and source.</summary>
    /// <param name="routedEvent">The event identifier.</param>
    /// <param name="source">The initial reporting source.</param>
    public RoutedEventArgs(RoutedEvent routedEvent, object source)
    {
        _routedEvent = routedEvent;
        _source = source;
        _originalSource = source;
    }

    /// <summary>Gets or sets the routed event.</summary>
    /// <exception cref="InvalidOperationException">The identifier is changed while this instance is being routed.</exception>
    public RoutedEvent RoutedEvent
    {
        get => _routedEvent;
        set
        {
            if (_routeDepth != 0 && !ReferenceEquals(_routedEvent, value))
            {
                throw new InvalidOperationException("The routed event cannot change while the event is being routed.");
            }

            _routedEvent = value;
        }
    }

    /// <summary>Gets or sets the current reporting source.</summary>
    public object Source
    {
        get => _source;
        set
        {
            if (ReferenceEquals(_source, value))
            {
                return;
            }

            _source = value;
            _originalSource ??= value;
            OnSetSource(value);
        }
    }

    /// <summary>Gets the original reporting source before subsequent source adjustments.</summary>
    public object OriginalSource => _originalSource;

    /// <summary>Gets or sets whether a handler has marked this event handled.</summary>
    public bool Handled { get; set; }

    /// <summary>Marks entry into a route, including a nested route of this same instance.</summary>
    internal void BeginRoute() => _routeDepth++;

    /// <summary>Restores routing state when a route completes or throws.</summary>
    internal void EndRoute() => _routeDepth--;

    /// <summary>Dispatches the original delegate while retaining its registered adapter and reentrant context.</summary>
    /// <param name="handler">The original handler delegate.</param>
    /// <param name="target">The current route element.</param>
    /// <param name="adapter">The registered invocation adapter.</param>
    internal void InvokeHandler(Delegate handler, object target, EventHandler<RoutedEventArgs> adapter)
    {
        var registeredHandlerType = RoutedEvent?.HandlerType;
        if (handler is EventHandler<RoutedEventArgs> ||
            (registeredHandlerType is not null && handler.GetType() != registeredHandlerType))
        {
            adapter(target, this);
            return;
        }

        var priorHandler = _dispatchHandler;
        var priorAdapter = _dispatchAdapter;
        _dispatchHandler = handler;
        _dispatchAdapter = adapter;
        try
        {
            InvokeEventHandler(handler, target);
        }
        finally
        {
            _dispatchHandler = priorHandler;
            _dispatchAdapter = priorAdapter;
        }
    }

    /// <summary>Notifies a derived class after the source identity changes.</summary>
    /// <param name="source">The new reporting source.</param>
    protected virtual void OnSetSource(object source)
    {
    }

    /// <summary>Invokes an event handler, allowing derived arguments to specialize delegate dispatch.</summary>
    /// <param name="genericHandler">The original handler delegate.</param>
    /// <param name="genericTarget">The route element reported as sender.</param>
    protected virtual void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        ArgumentNullException.ThrowIfNull(genericHandler);
        if (_dispatchAdapter is not null && ReferenceEquals(_dispatchHandler, genericHandler))
        {
            _dispatchAdapter(genericTarget, this);
        }
        else if (genericHandler is RoutedEventHandler routed)
        {
            routed(genericTarget, this);
        }
        else if (genericHandler is EventHandler<RoutedEventArgs> compatibility)
        {
            compatibility(genericTarget, this);
        }
        else
        {
            try
            {
                _ = genericHandler.DynamicInvoke(genericTarget, this);
            }
            catch (Reflection.TargetInvocationException exception)
            {
                Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception.InnerException!).Throw();
            }
        }
    }
}

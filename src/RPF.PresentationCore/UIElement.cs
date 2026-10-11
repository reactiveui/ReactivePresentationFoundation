// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides u i element behavior.</summary>
public class UIElement : Media.Visual
{
    /// <summary>Stores the handlers.</summary>
    private readonly Dictionary<RoutedEvent, EventHandler<RoutedEventArgs>> _handlers = [];

    /// <summary>Gets the desired size.</summary>
    public Size DesiredSize { get; protected set; }

    /// <summary>Gets the render size.</summary>
    public Size RenderSize { get; private set; }

    /// <summary>Performs the measure operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    public virtual void Measure(Size availableSize)
    {
        VerifyAccess();
        DesiredSize = MeasureCore(availableSize);
    }

    /// <summary>Performs the arrange operation.</summary>
    /// <param name = "finalRect">The finalRect value.</param>
    public virtual void Arrange(Rect finalRect)
    {
        VerifyAccess();
        Bounds = finalRect;
        RenderSize = new(Math.Max(0, finalRect.Width), Math.Max(0, finalRect.Height));
        ArrangeCore(RenderSize);
    }

    /// <summary>Performs the render drawing operation.</summary>
    /// <param name = "context">The context value.</param>
    public override void RenderDrawing(Media.DrawingContext context)
    {
        base.RenderDrawing(context);
        OnRender(context);
    }

    /// <summary>Performs the add handler operation.</summary>
    /// <param name = "routedEvent">The routedEvent value.</param>
    /// <param name = "handler">The handler value.</param>
    public void AddHandler(RoutedEvent routedEvent, EventHandler<RoutedEventArgs> handler)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        _handlers[routedEvent] = _handlers.GetValueOrDefault(routedEvent) + handler;
    }

    /// <summary>Performs the remove handler operation.</summary>
    /// <param name = "routedEvent">The routedEvent value.</param>
    /// <param name = "handler">The handler value.</param>
    public void RemoveHandler(RoutedEvent routedEvent, EventHandler<RoutedEventArgs> handler)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        if (!_handlers.TryGetValue(routedEvent, out var handlers))
        {
            return;
        }

        var remaining = (EventHandler<RoutedEventArgs>?)Delegate.Remove(handlers, handler);
        if (remaining is null)
        {
            _ = _handlers.Remove(routedEvent);
        }
        else
        {
            _handlers[routedEvent] = remaining;
        }
    }

    /// <summary>Observes routed events received by this element; disposal detaches the handler.</summary>
    /// <param name = "routedEvent">The routedEvent value.</param>
    /// <returns>The operation result.</returns>
    public IObservable<RoutedEventArgs> ObserveEvent(RoutedEvent routedEvent)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        VerifyAccess();
        return new AnonymousSignal<RoutedEventArgs>(observer =>
        {
            VerifyAccess();
            var gate = new object();
            var disposed = false;
            EventHandler<RoutedEventArgs> handler = (_, args) =>
            {
                lock (gate)
                {
                    if (!disposed)
                    {
                        observer.OnNext(args);
                    }
                }
            };
            AddHandler(routedEvent, handler);
            return new ActionDisposable(() =>
            {
                lock (gate)
                {
                    disposed = true;
                }

                if (CheckAccess())
                {
                    RemoveHandler(routedEvent, handler);
                }
                else
                {
                    _ = Dispatcher.BeginInvoke(() => RemoveHandler(routedEvent, handler));
                }
            });
        });
    }

    /// <summary>Performs the raise event operation.</summary>
    /// <param name = "e">The e value.</param>
    public void RaiseEvent(RoutedEventArgs e)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(e);
        e.Source ??= this;
        if (e.RoutedEvent is not null && _handlers.TryGetValue(e.RoutedEvent, out var handlers))
        {
            handlers(this, e);
        }

        if (e.Handled || VisualParent is not UIElement parent)
        {
            return;
        }

        parent.RaiseEvent(e);
    }

    /// <summary>Performs the measure core operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    /// <returns>The operation result.</returns>
    protected virtual Size MeasureCore(Size availableSize) => new();

    /// <summary>Performs the arrange core operation.</summary>
    /// <param name = "finalSize">The finalSize value.</param>
    protected virtual void ArrangeCore(Size finalSize)
    {
    }

    /// <summary>Performs the on render operation.</summary>
    /// <param name = "drawingContext">The drawingContext value.</param>
    protected virtual void OnRender(Media.DrawingContext drawingContext)
    {
    }
}

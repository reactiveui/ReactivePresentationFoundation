// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Coordinates competing dispatcher and normal layout completion paths.</summary>
internal sealed class DetachedVisualLayoutRequest
{
    /// <summary>The owning brush.</summary>
    private readonly Brush _brush;

    /// <summary>The original detached content.</summary>
    private readonly UIElement _element;

    /// <summary>The queued fallback, when publication has finished.</summary>
    private Threading.DispatcherOperation? _operation;

    /// <summary>Whether this request has retired.</summary>
    private bool _completed;

    /// <summary>Initializes a new instance of the <see cref="DetachedVisualLayoutRequest"/> class.</summary>
    /// <param name="brush">The owner.</param>
    /// <param name="element">The detached content.</param>
    internal DetachedVisualLayoutRequest(VisualBrush brush, UIElement element)
    {
        _brush = brush;
        _element = element;
    }

    /// <summary>Initializes a new instance of the <see cref="DetachedVisualLayoutRequest"/> class.</summary>
    /// <param name="brush">The bitmap cache owner.</param>
    /// <param name="element">The detached content.</param>
    internal DetachedVisualLayoutRequest(BitmapCacheBrush brush, UIElement element)
    {
        _brush = brush;
        _element = element;
    }

    /// <summary>Publishes both one-shot completion paths with reentrant scheduling protection.</summary>
    internal void Schedule()
    {
        LayoutCompletion.Add(_brush.Dispatcher, Run);
        _brush.Dispatcher.ShutdownStarted += OnStopped;
        try
        {
            var operation = _brush.Dispatcher.BeginInvoke(Run, Threading.DispatcherPriority.Normal);
            if (_completed || !OwnsLayoutRequest())
            {
                Cancel();
                _ = operation.Abort();
                return;
            }

            _operation = operation;
            operation.Aborted += OnStopped;
            if (operation.Status == Threading.DispatcherOperationStatus.Aborted)
            {
                Cancel();
            }
        }
        catch
        {
            Cancel();
            throw;
        }
    }

    /// <summary>Retires all subscriptions before abort hooks or layout can reenter.</summary>
    internal void Cancel()
    {
        if (_completed)
        {
            return;
        }

        _completed = true;
        LayoutCompletion.Remove(_brush.Dispatcher, Run);
        _brush.Dispatcher.ShutdownStarted -= OnStopped;
        var operation = _operation;
        _operation = null;
        if (operation is null)
        {
            return;
        }

        operation.Aborted -= OnStopped;
        _ = operation.Abort();
    }

    /// <summary>Checks the owner's current request identity and target eligibility.</summary>
    /// <returns>Whether the owner still permits layout.</returns>
    private bool OwnsLayoutRequest() => _brush switch
    {
        VisualBrush visual => visual.OwnsLayoutRequest(this, _element),
        BitmapCacheBrush bitmap => bitmap.OwnsLayoutRequest(this, _element),
        _ => false,
    };

    /// <summary>Performs one current detached-content layout.</summary>
    private void Run()
    {
        if (_completed)
        {
            return;
        }

        Cancel();
        if (!OwnsLayoutRequest())
        {
            return;
        }

        _element.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        if (!OwnsLayoutRequest())
        {
            return;
        }

        _element.Arrange(new(default(Point), _element.DesiredSize));
    }

    /// <summary>Retires requests when their dispatcher or operation stops.</summary>
    /// <param name="sender">The notification source.</param>
    /// <param name="args">The notification arguments.</param>
    private void OnStopped(object? sender, EventArgs args) => Cancel();
}

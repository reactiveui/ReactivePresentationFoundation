// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Tracks mutable paint resources retained by drawing commands.</summary>
public partial class DrawingVisual
{
    /// <summary>Collects fill, stroke and text brushes once by identity before changing subscriptions.</summary>
    /// <param name="commands">The retained command list.</param>
    /// <returns>The distinct readable paint resources.</returns>
    private static HashSet<Brush> CollectRetainedBrushes(IReadOnlyList<DrawCommand> commands)
    {
        var brushes = new HashSet<Brush>(ReferenceEqualityComparer.Instance);
        foreach (var command in commands)
        {
            if (command is RPF.Presentation.OpacityMaskDrawCommand mask)
            {
                AddBrush(brushes, mask.OpacityMask);
            }
            else if (command is RectangleDrawCommand rectangle)
            {
                AddBrush(brushes, rectangle.Brush);
            }
            else if (command is GeometryDrawCommand geometry)
            {
                AddBrush(brushes, geometry.Brush);
            }
            else if (command is TextDrawCommand text)
            {
                AddBrush(brushes, text.Foreground);
            }
            else if (command is FormattedTextDrawCommand formatted)
            {
                AddBrush(brushes, formatted.Text.Foreground);
            }
        }

        return brushes;
    }

    /// <summary>Validates and records a retained brush without creating a shallow paint snapshot.</summary>
    /// <param name="brushes">The identity set.</param>
    /// <param name="brush">The optional paint resource.</param>
    private static void AddBrush(HashSet<Brush> brushes, Brush? brush)
    {
        if (brush is null)
        {
            return;
        }

        brush.VerifyAccess();
        _ = brushes.Add(brush);
    }

    /// <summary>Stages one weak paint observer per identity under the drawing transaction's rollback ownership.</summary>
    /// <param name="brushes">The already validated distinct paint resources.</param>
    /// <param name="subscriptions">The staged observer removals shared with video and clock sources.</param>
    private void StageRetainedBrushInvalidations(HashSet<Brush> brushes, List<Action> subscriptions)
    {
        foreach (var brush in brushes)
        {
            if (GeometryResourceObserver.CanObserve(brush))
            {
                var observer = new GeometryResourceObserver(brush, this, static owner => ((DrawingVisual)owner).InvalidateVisual());
                subscriptions.Add(observer.Dispose);
            }

            if (!brush.IsFrozen)
            {
                var subscription = new RetainedBrushSubscription(this, brush);
                subscriptions.Add(subscription.Dispose);
                subscription.Observe();
            }
        }
    }

    /// <summary>Invalidates a live drawing owner and detaches itself after the owner is collected.</summary>
    private sealed class RetainedBrushSubscription : IDisposable
    {
        /// <summary>Stores the drawing owner weakly so shared resources cannot keep discarded visuals alive.</summary>
        private readonly WeakReference<DrawingVisual> _owner;

        /// <summary>Stores the retained paint resource while this subscription belongs to a live command list.</summary>
        private Brush? _brush;

        /// <summary>Initializes a new instance of the <see cref="RetainedBrushSubscription"/> class. It owns a distinct mutable brush observer.</summary>
        /// <param name="owner">The visual retaining the command list.</param>
        /// <param name="brush">The mutable paint resource.</param>
        internal RetainedBrushSubscription(DrawingVisual owner, Brush brush)
        {
            _owner = new(owner);
            _brush = brush;
        }

        /// <summary>Detaches a replaced command list's callback without touching frozen event state.</summary>
        public void Dispose()
        {
            if (_brush is { IsFrozen: false } brush)
            {
                brush.Changed -= OnChanged;
            }

            _brush = null;
        }

        /// <summary>Attaches the callback after the transaction has recorded its rollback action.</summary>
        internal void Observe() => _brush!.Changed += OnChanged;

        /// <summary>Requests repaint on the owning thread or removes a dead-owner callback.</summary>
        /// <param name="sender">The changed paint resource.</param>
        /// <param name="args">The graph change arguments.</param>
        private void OnChanged(object? sender, EventArgs args)
        {
            if (_owner.TryGetTarget(out var owner))
            {
                owner.InvalidateVisual();
            }
            else
            {
                Dispose();
            }
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Tracks mutable paint resources retained by drawing commands.</summary>
public sealed partial class DrawingVisual
{
    /// <summary>Owns one weak invalidation subscription for each distinct retained mutable brush.</summary>
    private List<RetainedBrushSubscription> _paintSubscriptions = [];

    /// <summary>Collects fill, stroke and text brushes once by identity before changing subscriptions.</summary>
    /// <param name="commands">The retained command list.</param>
    /// <returns>The distinct readable paint resources.</returns>
    private static HashSet<Brush> CollectRetainedBrushes(IReadOnlyList<DrawCommand> commands)
    {
        var brushes = new HashSet<Brush>(ReferenceEqualityComparer.Instance);
        foreach (var command in commands)
        {
            if (command is RectangleDrawCommand rectangle)
            {
                AddBrush(brushes, rectangle.Brush);
                AddBrush(brushes, rectangle.Pen?.Brush);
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

    /// <summary>Commits paint subscriptions after validating every new brush on the drawing owner's thread.</summary>
    /// <param name="commands">The newly closed retained command list.</param>
    private void ObserveRetainedBrushes(IReadOnlyList<DrawCommand> commands)
    {
        VerifyAccess();
        var brushes = CollectRetainedBrushes(commands);
        var replacement = new List<RetainedBrushSubscription>(brushes.Count);
        try
        {
            foreach (var brush in brushes)
            {
                if (!brush.IsFrozen)
                {
                    replacement.Add(new(this, brush));
                }
            }
        }
        catch
        {
            foreach (var subscription in replacement)
            {
                subscription.Dispose();
            }

            throw;
        }

        foreach (var subscription in _paintSubscriptions)
        {
            subscription.Dispose();
        }

        _paintSubscriptions = replacement;
    }

    /// <summary>Invalidates a live drawing owner and detaches itself after the owner is collected.</summary>
    private sealed class RetainedBrushSubscription : IDisposable
    {
        /// <summary>Stores the drawing owner weakly so shared resources cannot keep discarded visuals alive.</summary>
        private readonly WeakReference<DrawingVisual> _owner;

        /// <summary>Stores the retained paint resource while this subscription belongs to a live command list.</summary>
        private Brush? _brush;

        /// <summary>Initializes a new instance of the <see cref="RetainedBrushSubscription"/> class. It observes a distinct mutable brush.</summary>
        /// <param name="owner">The visual retaining the command list.</param>
        /// <param name="brush">The mutable paint resource.</param>
        internal RetainedBrushSubscription(DrawingVisual owner, Brush brush)
        {
            _owner = new(owner);
            _brush = brush;
            brush.Changed += OnChanged;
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

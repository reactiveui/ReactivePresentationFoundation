// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Tracks mutable geometry resources retained by drawing commands.</summary>
public partial class DrawingVisual
{
    /// <summary>Collects retained geometry resources once by identity.</summary>
    /// <param name="commands">The retained command list.</param>
    /// <returns>The distinct readable geometries.</returns>
    private static HashSet<Freezable> CollectRetainedGeometries(IReadOnlyList<DrawCommand> commands)
    {
        var geometries = new HashSet<Freezable>(ReferenceEqualityComparer.Instance);
        foreach (var command in commands)
        {
            if (command is RPF.Presentation.DrawingResourceDrawCommand resource)
            {
                DrawingResourceGraph.Validate(resource.Drawing);
                _ = geometries.Add(resource.Drawing);
            }
            else if (command is ImageDrawCommand { ImageSource: DrawingImage image })
            {
                CollectRetainedDrawingImage(image, geometries);
            }
            else if (command is RPF.Presentation.TransformDrawCommand { Transform: { } transform })
            {
                transform.VerifyAccess();
                _ = geometries.Add(transform);
            }
            else if (command is RPF.Presentation.EffectDrawCommand effect)
            {
                CollectRetainedEffect(effect, geometries);
            }
            else if (command is ClipDrawCommand { Geometry: { } geometry })
            {
                geometry.VerifyAccess();
                _ = geometries.Add(geometry);
            }
            else if (command is GeometryDrawCommand geometryCommand)
            {
                geometryCommand.Geometry.VerifyAccess();
                _ = geometries.Add(geometryCommand.Geometry);
            }

            var pen = command switch
            {
                GeometryDrawCommand drawing => drawing.Pen,
                RectangleDrawCommand rectangle => rectangle.Pen,
                _ => null,
            };
            if (pen is not null)
            {
                pen.VerifyAccess();
                _ = geometries.Add(pen);
            }
        }

        return geometries;
    }

    /// <summary>Observes vector image content, including nested glyph foregrounds, without evaluating its drawing graph.</summary>
    /// <param name="image">The retained vector image.</param>
    /// <param name="resources">The distinct observed resources.</param>
    private static void CollectRetainedDrawingImage(DrawingImage image, HashSet<Freezable> resources)
    {
        image.VerifyAccess();

        // DrawImage retains its explicit destination without reading drawing bounds.
        // Keep cycle and depth validation at playback, preserving that lazy failure order.
        // GeometryResourceObserver uses an identity set to observe cyclic resource graphs safely.
        _ = resources.Add(image);
    }

    /// <summary>Retains readable legacy resources without executing effect extension hooks.</summary>
    /// <param name="command">The effect scope.</param>
    /// <param name="resources">The distinct observed resources.</param>
    private static void CollectRetainedEffect(RPF.Presentation.EffectDrawCommand command, HashSet<Freezable> resources)
    {
        command.Effect?.VerifyAccess();
        command.EffectInput.VerifyAccess();
        if (command.Effect is { } effect)
        {
            _ = resources.Add(effect);
        }

        _ = resources.Add(command.EffectInput);
    }

    /// <summary>Stages one weak observer per retained geometry identity.</summary>
    /// <param name="geometries">The validated distinct geometry resources.</param>
    /// <param name="subscriptions">The staged observer removals.</param>
    private void StageRetainedGeometryInvalidations(HashSet<Freezable> geometries, List<Action> subscriptions)
    {
        foreach (var geometry in geometries)
        {
            if (GeometryResourceObserver.CanObserve(geometry))
            {
                var observer = new GeometryResourceObserver(geometry, this, static owner => ((DrawingVisual)owner).RefreshInkAndInvalidate());
                subscriptions.Add(observer.Dispose);
            }

            if (!geometry.IsFrozen)
            {
                var subscription = new RetainedGeometrySubscription(this, geometry);
                subscriptions.Add(subscription.Dispose);
                subscription.Observe();
            }
        }
    }

    /// <summary>Invalidates a live drawing owner and detaches after the owner is collected.</summary>
    private sealed class RetainedGeometrySubscription : IDisposable
    {
        /// <summary>Stores the drawing owner weakly.</summary>
        private readonly WeakReference<DrawingVisual> _owner;

        /// <summary>Stores the retained geometry while the command list is active.</summary>
        private Freezable? _geometry;

        /// <summary>Initializes a new instance of the <see cref="RetainedGeometrySubscription"/> class.</summary>
        /// <param name="owner">The visual retaining the command list.</param>
        /// <param name="geometry">The mutable geometry resource.</param>
        internal RetainedGeometrySubscription(DrawingVisual owner, Freezable geometry)
        {
            _owner = new(owner);
            _geometry = geometry;
        }

        /// <summary>Detaches a replaced command list's callback.</summary>
        public void Dispose()
        {
            if (_geometry is { IsFrozen: false } geometry)
            {
                geometry.Changed -= OnChanged;
            }

            _geometry = null;
        }

        /// <summary>Attaches after rollback ownership has been recorded.</summary>
        internal void Observe() => _geometry!.Changed += OnChanged;

        /// <summary>Refreshes bounds and invalidates the live owner.</summary>
        /// <param name="sender">The changed geometry.</param>
        /// <param name="args">The graph change arguments.</param>
        private void OnChanged(object? sender, EventArgs args)
        {
            if (_owner.TryGetTarget(out var owner))
            {
                owner.RefreshInkAndInvalidate();
            }
            else
            {
                Dispose();
            }
        }
    }
}

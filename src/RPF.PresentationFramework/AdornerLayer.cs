// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Places adorners over the elements that they decorate.</summary>
public class AdornerLayer : FrameworkElement
{
    /// <summary>The z-order of an adorner that is added without one, which puts it on top.</summary>
    private const int DefaultZOrder = int.MaxValue;

    /// <summary>Stores the adorners in visual order, so that the last one is drawn on top.</summary>
    private readonly List<Adorner> _adorners = [];

    /// <summary>Tracks adorned sizes used for the last adorner measurement.</summary>
    private readonly Dictionary<Adorner, Size> _measuredSizes = [];

    /// <summary>Tracks the element mapping used for each adorner's placement.</summary>
    private readonly Dictionary<Adorner, Matrix> _elementTransforms = [];

    /// <summary>Tracks the z-order of each adorner.</summary>
    private readonly Dictionary<Adorner, int> _orders = [];

    /// <summary>Refreshes placement after an outer layout pass without retaining the layer.</summary>
    private Action _layoutCallback;

    /// <summary>Refreshes placement after a decorated visual changes its rendering state.</summary>
    private EventHandler _visualCallback;

    /// <summary>Stores the parent whose subtree invalidations are observed.</summary>
    private Visual _observedParent;

    /// <summary>Prevents transform assignment from recursively refreshing placement.</summary>
    private bool _refreshingTransforms;

    /// <summary>Initializes a new instance of the <see cref="AdornerLayer"/> class.</summary>
    internal AdornerLayer()
    {
    }

    /// <inheritdoc/>
    internal override bool HitsOwnBounds => false;

    /// <summary>Gets the logical children, which are the adorners in visual order.</summary>
    protected internal override IEnumerator LogicalChildren => ((IEnumerable)_adorners).GetEnumerator();

    /// <summary>Gets the number of adorners, which are the visual children of the layer.</summary>
    protected override int VisualChildrenCount => _adorners.Count;

    /// <summary>Gets the adorner layer that places adorners for an element.</summary>
    /// <param name="visual">The element.</param>
    /// <returns>The layer of the nearest adorner decorator or scroll content presenter that contains the element, or null.</returns>
    public static AdornerLayer GetAdornerLayer(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        for (var current = visual.ParentVisual; current is not null; current = current.ParentVisual)
        {
            if (current is AdornerDecorator decorator)
            {
                return decorator.AdornerLayer;
            }

            if (current is ScrollContentPresenter presenter)
            {
                return presenter.AdornerLayer;
            }
        }

        return null;
    }

    /// <summary>Gets the adorners of an element.</summary>
    /// <param name="element">The adorned element.</param>
    /// <returns>The adorners in visual order, or null when the element has none.</returns>
    [SuppressMessage("Style", "SST2306", Justification = "WPF returns null, not an empty array, when an element has no adorners, and callers rely on that contract.")]
    public Adorner[] GetAdorners(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var matches = new List<Adorner>();
        for (var index = 0; index < _adorners.Count; index++)
        {
            if (ReferenceEquals(_adorners[index].AdornedElement, element))
            {
                matches.Add(_adorners[index]);
            }
        }

        return matches.Count == 0 ? null : matches.ToArray();
    }

    /// <summary>Adds an adorner to the layer, where it is drawn above the adorners added before it.</summary>
    /// <param name="adorner">The adorner.</param>
    public void Add(Adorner adorner) => Add(adorner, DefaultZOrder);

    /// <summary>Removes an adorner from the layer.</summary>
    /// <param name="adorner">The adorner.</param>
    public void Remove(Adorner adorner)
    {
        ArgumentNullException.ThrowIfNull(adorner);
        if (!_adorners.Remove(adorner))
        {
            return;
        }

        RemoveVisualChild(adorner);
        _ = _measuredSizes.Remove(adorner);
        _ = _orders.Remove(adorner);
        _ = _elementTransforms.Remove(adorner);
        if (_adorners.Count == 0)
        {
            LayoutCompletion.RemoveWeak(Dispatcher, _layoutCallback);
            ObserveParent();
        }

        InvalidateArrange();
    }

    /// <summary>Finds the topmost adorner at a point.</summary>
    /// <param name="point">The point, in the layer's coordinates.</param>
    /// <returns>The hit result, or null when no adorner contains the point.</returns>
    public AdornerHitTestResult AdornerHitTest(Point point)
    {
        for (var index = _adorners.Count - 1; index >= 0; index--)
        {
            var adorner = _adorners[index];
            if (ContainsPoint(adorner, point))
            {
                return new(adorner, point);
            }
        }

        return null;
    }

    /// <summary>Recomputes the placement of every adorner.</summary>
    public void Update() => InvalidateArrange();

    /// <summary>Recomputes the placement of the adorners of an element.</summary>
    /// <param name="element">The adorned element.</param>
    public void Update(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        InvalidateArrange();
    }

    /// <summary>Gets whether an element has adorners, without allocating the array of <see cref="GetAdorners(UIElement)"/>.</summary>
    /// <param name="element">The adorned element.</param>
    /// <returns>Whether at least one adorner in the layer adorns the element.</returns>
    internal bool HasAdorners(UIElement element)
    {
        for (var index = 0; index < _adorners.Count; index++)
        {
            if (ReferenceEquals(_adorners[index].AdornedElement, element))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Adds an adorner to the layer, where it is drawn above the adorners with a lower or the same z-order that are in the layer.</summary>
    /// <param name="adorner">The adorner.</param>
    /// <param name="order">The z-order of the adorner, higher values are drawn on top.</param>
    internal void Add(Adorner adorner, int order)
    {
        ArgumentNullException.ThrowIfNull(adorner);
        if (_adorners.Contains(adorner))
        {
            throw new ArgumentException("The adorner is already in the layer.", nameof(adorner));
        }

        _orders[adorner] = order;
        _adorners.Insert(FindInsertionIndex(order), adorner);
        if (_adorners.Count == 1)
        {
            EnsureCallbacks();
            LayoutCompletion.AddWeak(Dispatcher, _layoutCallback);
            ObserveParent();
        }

        AddVisualChild(adorner);
        InvalidateMeasure();
        InvalidateArrange();
    }

    /// <summary>Moves an adorner that is in the layer to the place of a z-order.</summary>
    /// <param name="adorner">The adorner.</param>
    /// <param name="order">The new z-order.</param>
    internal void SetAdornerZOrder(Adorner adorner, int order)
    {
        ArgumentNullException.ThrowIfNull(adorner);
        if (!_adorners.Remove(adorner))
        {
            throw new ArgumentException("The adorner is not in the layer.", nameof(adorner));
        }

        _orders[adorner] = order;
        _adorners.Insert(FindInsertionIndex(order), adorner);
        InvalidateArrange();
        InvalidateRenderOnly();
    }

    /// <summary>Gets the z-order of an adorner that is in the layer.</summary>
    /// <param name="adorner">The adorner.</param>
    /// <returns>The z-order.</returns>
    internal int GetAdornerZOrder(Adorner adorner)
    {
        ArgumentNullException.ThrowIfNull(adorner);
        return _orders.TryGetValue(adorner, out var order) ? order : throw new ArgumentException("The adorner is not in the layer.", nameof(adorner));
    }

    /// <summary>Preserves the layer's explicit Add and Remove layout scheduling.</summary>
    internal override void OnVisualChildrenLayoutChanged() => InvalidateRenderOnly();

    /// <summary>Gets an adorner by its visual index.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The adorner.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF visual parameter name.")]
    protected override Visual GetVisualChild(int index)
    {
        if (index < 0 || index >= _adorners.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return _adorners[index];
    }

    /// <summary>Moves placement observation when the layer changes its visual parent.</summary>
    protected override void OnVisualParentChanged()
    {
        base.OnVisualParentChanged();
        ObserveParent();
    }

    /// <summary>Measures every adorner against the available size.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>An empty size, so adorners do not consume parent layout space.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Adorner layer override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Adorner layer override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        var adorners = _adorners.ToArray();
        for (var index = 0; index < adorners.Length; index++)
        {
            var adorner = adorners[index];
            if (!_adorners.Contains(adorner))
            {
                continue;
            }

            if (adorner is TemplatedAdorner templated)
            {
                templated.UpdateVisibility();
            }

            adorner.Measure(constraint);
            if (!_adorners.Contains(adorner))
            {
                continue;
            }

            _measuredSizes[adorner] = adorner.AdornedElement.RenderSize;
        }

        return default;
    }

    /// <summary>Places every adorner over the element it decorates.</summary>
    /// <param name="finalSize">The size that the parent allocates to the layer.</param>
    /// <returns>The size that the layer uses.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Adorner layer override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Adorner layer override parameter name.")]
    protected override Size ArrangeOverride(Size finalSize)
    {
        // WPF advances through the live list: removing the current adorner during
        // Arrange deliberately skips the sibling shifted into its previous position.
        for (var index = 0; index < _adorners.Count; index++)
        {
            var adorner = _adorners[index];
            if (adorner is TemplatedAdorner templated)
            {
                templated.UpdateVisibility();
            }

            if (!_measuredSizes.TryGetValue(adorner, out var measuredSize) || measuredSize != adorner.AdornedElement.RenderSize)
            {
                adorner.InvalidateMeasure();
                adorner.Measure(finalSize);
                if (!_adorners.Contains(adorner))
                {
                    continue;
                }

                _measuredSizes[adorner] = adorner.AdornedElement.RenderSize;
            }

            // Arrange before consulting the transform: template placeholders acquire their
            // position during arrangement, and adorners may desire more space than their element.
            adorner.Arrange(new(adorner.DesiredSize));
            if (!_adorners.Contains(adorner))
            {
                continue;
            }

            var matrix = ElementMatrix(adorner);
            _elementTransforms[adorner] = matrix;
            adorner.LocalTransform = ToAffineTransform(adorner.GetDesiredTransform(new MatrixTransform(matrix)));
        }

        return finalSize;
    }

    /// <summary>Extracts affine transforms, skipping non-affine children as WPF does.</summary>
    /// <param name="transform">The desired adorner transform.</param>
    /// <returns>The affine transform, or null when none is supplied.</returns>
    private static Transform ToAffineTransform(GeneralTransform transform)
    {
        if (transform is Transform affine)
        {
            return affine;
        }

        if (transform is not GeneralTransformGroup group)
        {
            return null;
        }

        var matrix = Matrix.Identity;
        for (var index = 0; index < group.Children.Count; index++)
        {
            if (ToAffineTransform(group.Children[index]) is { } child)
            {
                matrix.Append(child.Value);
            }
        }

        return new MatrixTransform(matrix);
    }

    /// <summary>Refreshes a weakly observed layer while it remains alive.</summary>
    /// <param name="weak">The observed layer.</param>
    /// <param name="removeOrphans">Whether layout completion permits removing detached adorners.</param>
    private static void RefreshWeak(WeakReference<AdornerLayer> weak, bool removeOrphans)
    {
        if (!weak.TryGetTarget(out var layer))
        {
            return;
        }

        layer.RefreshTransforms(removeOrphans);
    }

    /// <summary>Finds where an adorner of a z-order goes: after the last adorner with the same or a lower z-order.</summary>
    /// <param name="order">The z-order.</param>
    /// <returns>The index in the list of adorners.</returns>
    private int FindInsertionIndex(int order)
    {
        var index = _adorners.Count;
        while (index > 0 && _orders[_adorners[index - 1]] > order)
        {
            index--;
        }

        return index;
    }

    /// <summary>Creates weak callbacks after construction and before observation starts.</summary>
    private void EnsureCallbacks()
    {
        if (_layoutCallback is not null)
        {
            return;
        }

        var weak = new WeakReference<AdornerLayer>(this);
        _layoutCallback = () => RefreshWeak(weak, true);
        _visualCallback = (_, _) => RefreshWeak(weak, false);
    }

    /// <summary>Gets the adorned element's affine mapping into the layer's coordinates.</summary>
    /// <param name="adorner">The adorner.</param>
    /// <returns>The element-to-layer matrix.</returns>
    private Matrix ElementMatrix(Adorner adorner)
    {
        var origin = MouseGeometry.Transform(adorner.AdornedElement, default, this);
        var horizontal = MouseGeometry.Transform(adorner.AdornedElement, new(1, 0), this);
        var vertical = MouseGeometry.Transform(adorner.AdornedElement, new(0, 1), this);
        return new(horizontal.X - origin.X, horizontal.Y - origin.Y, vertical.X - origin.X, vertical.Y - origin.Y, origin.X, origin.Y);
    }

    /// <summary>Subscribes to visual invalidations within the decorated subtree.</summary>
    private void ObserveParent()
    {
        if (_observedParent is not null)
        {
            _observedParent.Invalidated -= _visualCallback;
        }

        _observedParent = _adorners.Count == 0 ? null : ParentVisual;
        if (_observedParent is null)
        {
            return;
        }

        _observedParent.Invalidated += _visualCallback;
    }

    /// <summary>Refreshes changed element mappings after layout or rendering changes.</summary>
    /// <param name="removeOrphans">Whether layout completion permits removing detached adorners.</param>
    private void RefreshTransforms(bool removeOrphans)
    {
        if (_refreshingTransforms || ParentVisual is null)
        {
            return;
        }

        _refreshingTransforms = true;
        try
        {
            // Refreshing can remove adorners, so it walks a pooled copy of the list.
            var count = _adorners.Count;
            var adorners = ArrayPool<Adorner>.Shared.Rent(count);
            _adorners.CopyTo(adorners);
            try
            {
                for (var index = 0; index < count; index++)
                {
                    RefreshAdorner(adorners[index], removeOrphans);
                }
            }
            finally
            {
                ArrayPool<Adorner>.Shared.Return(adorners, clearArray: true);
            }
        }
        finally
        {
            _refreshingTransforms = false;
        }
    }

    /// <summary>Refreshes one retained adorner's visibility, size and placement.</summary>
    /// <param name="adorner">The adorner to refresh.</param>
    /// <param name="removeOrphans">Whether layout completion permits removing detached adorners.</param>
    private void RefreshAdorner(Adorner adorner, bool removeOrphans)
    {
        if (!_adorners.Contains(adorner))
        {
            return;
        }

        if (!IsAdornedDescendant(adorner))
        {
            if (removeOrphans)
            {
                Remove(adorner);
            }

            return;
        }

        if (adorner is TemplatedAdorner templated)
        {
            templated.UpdateVisibility();
        }

        if (!adorner.IsArrangeValid)
        {
            return;
        }

        if (_measuredSizes.TryGetValue(adorner, out var measuredSize) && measuredSize != adorner.AdornedElement.RenderSize)
        {
            adorner.InvalidateMeasure();
            InvalidateMeasure();
            return;
        }

        // An unchanged mapping keeps the placement without asking the adorner for another transform.
        var matrix = ElementMatrix(adorner);
        if (_elementTransforms.TryGetValue(adorner, out var previous) && previous == matrix)
        {
            return;
        }

        _elementTransforms[adorner] = matrix;
        adorner.LocalTransform = ToAffineTransform(adorner.GetDesiredTransform(new MatrixTransform(matrix)));
    }

    /// <summary>Checks whether an adorned element remains in the decorated subtree.</summary>
    /// <param name="adorner">The adorner whose element is checked.</param>
    /// <returns>Whether the element is a descendant of the layer's visual parent.</returns>
    private bool IsAdornedDescendant(Adorner adorner)
    {
        for (var visual = adorner.AdornedElement.ParentVisual; visual is not null; visual = visual.ParentVisual)
        {
            if (ReferenceEquals(visual, ParentVisual))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a point lies within an adorner's placed bounds.</summary>
    /// <param name="adorner">The adorner.</param>
    /// <param name="point">The point, in the layer's coordinates.</param>
    /// <returns>Whether the point lies within the adorner.</returns>
    private bool ContainsPoint(Adorner adorner, Point point)
    {
        point = new(point.X - adorner.Bounds.X, point.Y - adorner.Bounds.Y);
        if (adorner.LocalTransform is { } transform &&
            (transform.Inverse is not { } inverse || !inverse.TryTransform(point, out point)))
        {
            return false;
        }

        var size = adorner.RenderSize;

        return point.X >= 0 && point.X <= size.Width && point.Y >= 0 && point.Y <= size.Height;
    }
}

#nullable restore annotations

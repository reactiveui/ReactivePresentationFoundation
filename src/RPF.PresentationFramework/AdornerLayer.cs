// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Places adorners over the elements that they decorate.</summary>
public class AdornerLayer : FrameworkElement
{
    /// <summary>Stores the adorners in visual order, so that the last one is drawn on top.</summary>
    private readonly List<Adorner> _adorners = [];

    /// <summary>Initializes a new instance of the <see cref="AdornerLayer"/> class.</summary>
    internal AdornerLayer()
    {
    }

    /// <summary>Gets the logical children, which are the adorners in visual order.</summary>
    protected internal override IEnumerator LogicalChildren => ((IEnumerable)_adorners).GetEnumerator();

    /// <summary>Gets the number of adorners, which are the visual children of the layer.</summary>
    protected override int VisualChildrenCount => _adorners.Count;

    /// <summary>Gets the adorner layer that places adorners for an element.</summary>
    /// <param name="visual">The element.</param>
    /// <returns>The layer of the nearest adorner decorator that contains the element, or null.</returns>
    public static AdornerLayer GetAdornerLayer(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        for (Visual current = visual; current is not null; current = current.VisualParent)
        {
            if (current is AdornerDecorator decorator)
            {
                return decorator.AdornerLayer;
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
    public void Add(Adorner adorner)
    {
        ArgumentNullException.ThrowIfNull(adorner);
        if (_adorners.Contains(adorner))
        {
            throw new ArgumentException("The adorner is already in the layer.", nameof(adorner));
        }

        _adorners.Add(adorner);
        AddVisualChild(adorner);
        InvalidateArrange();
    }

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

    /// <summary>Measures every adorner against the available size.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The constraint, which the layer fills.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Adorner layer override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Adorner layer override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        for (var index = 0; index < _adorners.Count; index++)
        {
            _adorners[index].Measure(constraint);
        }

        return constraint;
    }

    /// <summary>Places every adorner over the element it decorates.</summary>
    /// <param name="finalSize">The size that the parent allocates to the layer.</param>
    /// <returns>The size that the layer uses.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Adorner layer override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Adorner layer override parameter name.")]
    protected override Size ArrangeOverride(Size finalSize)
    {
        for (var index = 0; index < _adorners.Count; index++)
        {
            var adorner = _adorners[index];
            var origin = LayoutOrigin(adorner);
            var size = adorner.AdornedElement.RenderSize;
            adorner.Arrange(new(origin.X, origin.Y, size.Width, size.Height));
        }

        return finalSize;
    }

    /// <summary>Gets the position of an adorned element's origin in the layer's coordinates.</summary>
    /// <param name="adorner">The adorner.</param>
    /// <returns>The origin.</returns>
    private Point LayoutOrigin(Adorner adorner) => MouseGeometry.Transform(adorner.AdornedElement, default, this);

    /// <summary>Checks whether a point lies within an adorner's placed bounds.</summary>
    /// <param name="adorner">The adorner.</param>
    /// <param name="point">The point, in the layer's coordinates.</param>
    /// <returns>Whether the point lies within the adorner.</returns>
    private bool ContainsPoint(Adorner adorner, Point point)
    {
        var origin = LayoutOrigin(adorner);
        var size = adorner.AdornedElement.RenderSize;

        return point.X >= origin.X && point.X <= origin.X + size.Width && point.Y >= origin.Y && point.Y <= origin.Y + size.Height;
    }
}

#nullable restore annotations

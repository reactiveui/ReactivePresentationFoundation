// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Hosts a validation error template and aligns its placeholder over the adorned element.</summary>
internal sealed class TemplatedAdorner : Adorner
{
    /// <summary>Stores the control that owns the validation template.</summary>
    private Control? _child;

    /// <summary>Initializes a new instance of the <see cref="TemplatedAdorner"/> class.</summary>
    /// <param name="adornedElement">The element receiving validation feedback.</param>
    /// <param name="adornerTemplate">The validation feedback template.</param>
    internal TemplatedAdorner(UIElement adornedElement, ControlTemplate adornerTemplate)
        : base(adornedElement)
    {
        _child = new Control
        {
            DataContext = Validation.GetErrors(adornedElement),
            IsTabStop = false,
            Template = adornerTemplate,
        };
        AddVisualChild(_child);
    }

    /// <summary>Gets or sets the template's first placeholder used for alignment.</summary>
    internal FrameworkElement? ReferenceElement { get; set; }

    /// <summary>Gets the number of retained visual children.</summary>
    protected override int VisualChildrenCount => _child is null ? 0 : 1;

    /// <summary>Offsets the template so its placeholder covers the adorned element.</summary>
    /// <param name="transform">The adorned element's transform into the adorner layer.</param>
    /// <returns>The transform including the placeholder offset.</returns>
    public override GeneralTransform GetDesiredTransform(GeneralTransform transform)
    {
        if (ReferenceElement is null)
        {
            return transform;
        }

        var group = new GeneralTransformGroup();
        if (transform is not null)
        {
            group.Children.Add(transform);
        }

        var referenceToAdorner = GetReferenceTransform();
        if (referenceToAdorner.HasInverse)
        {
            referenceToAdorner.Invert();
            group.Children.Add(new MatrixTransform(referenceToAdorner));
        }

        return group;
    }

    /// <summary>Detaches the hosted template when validation feedback is removed.</summary>
    internal void ClearChild()
    {
        var previous = _child;
        _child = null;
        RemoveVisualChild(previous);
    }

    /// <summary>Synchronizes feedback visibility during an adorner layer update.</summary>
    internal void UpdateVisibility()
    {
        var desired = AdornedElement.IsVisible ? Visibility.Visible : Visibility.Collapsed;
        if (Visibility == desired)
        {
            return;
        }

        Visibility = desired;
    }

    /// <summary>Gets the hosted template control.</summary>
    /// <param name="index">The visual child index.</param>
    /// <returns>The template control.</returns>
    protected override Visual GetVisualChild(int index)
    {
        if (index != 0 || _child is null)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The visual child index is out of range.");
        }

        return _child;
    }

    /// <summary>Measures the template without constraining validation decorations.</summary>
    /// <param name="constraint">The available adorner layer size.</param>
    /// <returns>The hosted template's desired size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (ReferenceElement is { } reference && AdornedElement.IsMeasureValid && !AreClose(reference.DesiredSize, AdornedElement.DesiredSize))
        {
            reference.InvalidateMeasure();
        }

        _child?.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return _child?.DesiredSize ?? default;
    }

    /// <summary>Arranges the hosted template in the adorner's allocated rectangle.</summary>
    /// <param name="finalSize">The allocated adorner size.</param>
    /// <returns>The size occupied by the arranged template control.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _child?.Arrange(new Rect(finalSize));
        return finalSize;
    }

    /// <summary>Compares both dimensions using the canonical WPF layout tolerance.</summary>
    /// <param name="first">The reference element's desired size.</param>
    /// <param name="second">The adorned element's desired size.</param>
    /// <returns>Whether both dimensions are sufficiently close for reference layout reuse.</returns>
    private static bool AreClose(Size first, Size second) => AreClose(first.Width, second.Width) && AreClose(first.Height, second.Height);

    /// <summary>Applies WPF DoubleUtil.AreClose arithmetic without treating matching NaNs as equal.</summary>
    /// <param name="first">The first dimension.</param>
    /// <param name="second">The second dimension.</param>
    /// <returns>Whether the dimensions match exactly or differ by less than the relative tolerance.</returns>
    private static bool AreClose(double first, double second)
    {
        const double ToleranceOffset = 10;
        const double DoubleEpsilon = 2.220_446_049_250_313_1e-016;
        if (!double.IsFinite(first) || !double.IsFinite(second))
        {
            return (double.IsPositiveInfinity(first) && double.IsPositiveInfinity(second)) ||
                (double.IsNegativeInfinity(first) && double.IsNegativeInfinity(second));
        }

        var tolerance = (Math.Abs(first) + Math.Abs(second) + ToleranceOffset) * DoubleEpsilon;
        var difference = first - second;
        return -tolerance < difference && tolerance > difference;
    }

    /// <summary>Composes only the reference subtree's local transforms, excluding the adorner and its ancestors.</summary>
    /// <returns>The reference-to-adorner affine matrix.</returns>
    private Matrix GetReferenceTransform()
    {
        var matrix = Matrix.Identity;
        for (Visual? current = ReferenceElement; !ReferenceEquals(current, this); current = current.ParentVisual)
        {
            if (current is null)
            {
                throw new InvalidOperationException("The reference element is no longer a descendant of the adorner.");
            }

            if (current.LocalTransform is { } transform)
            {
                matrix *= transform.Value;
            }

            matrix.Translate(current.Bounds.X, current.Bounds.Y);
        }

        return matrix;
    }
}

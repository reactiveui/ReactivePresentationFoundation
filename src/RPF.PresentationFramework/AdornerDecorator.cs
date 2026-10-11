// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Decorates its child with an adorner layer that is drawn above the child.</summary>
public class AdornerDecorator : Decorator
{
    /// <summary>Stores the layer that places adorners above the child.</summary>
    private readonly AdornerLayer _adornerLayer;

    /// <summary>Initializes a new instance of the <see cref="AdornerDecorator"/> class.</summary>
    public AdornerDecorator()
    {
        _adornerLayer = new();
        AddVisualChild(_adornerLayer);
    }

    /// <summary>Gets the adorner layer, which is drawn above the child.</summary>
    public AdornerLayer AdornerLayer => _adornerLayer;

    /// <summary>Gets or sets the child, keeping the adorner layer as the topmost visual child.</summary>
    public override UIElement Child
    {
        get => base.Child;
        set
        {
            VerifyAccess();
            var previous = base.Child;
            if (ReferenceEquals(previous, value))
            {
                return;
            }

            ReplaceChild(value, ChildAssignmentVersion);
        }
    }

    /// <summary>Gets the number of visual children, which is the child plus the adorner layer.</summary>
    protected override int VisualChildrenCount => base.VisualChildrenCount + 1;

    /// <summary>Gets a visual child, where the child comes first and the adorner layer last.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The visual child.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF visual parameter name.")]
    protected override Visual GetVisualChild(int index)
    {
        var childCount = base.VisualChildrenCount;
        if (index < childCount)
        {
            return base.GetVisualChild(index);
        }

        if (index == childCount)
        {
            return _adornerLayer;
        }

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>Measures the child and the adorner layer.</summary>
    /// <param name="constraint">The available content size.</param>
    /// <returns>The child's desired size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        var size = base.MeasureOverride(constraint);
        _adornerLayer.Measure(constraint);
        return size;
    }

    /// <summary>Arranges the child and places the adorner layer over the whole content area.</summary>
    /// <param name="arrangeSize">The allocated content size.</param>
    /// <returns>The allocated size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var size = base.ArrangeOverride(arrangeSize);
        _adornerLayer.Arrange(new(0, 0, arrangeSize.Width, arrangeSize.Height));
        return size;
    }

#nullable restore annotations
    /// <summary>Reorders the layer around a child replacement and restores it after a failed replacement.</summary>
    /// <param name="value">The proposed child.</param>
    /// <param name="version">The child assignment authority before layer removal.</param>
    private void ReplaceChild(UIElement? value, ulong version)
    {
        var ownsLayerRemoval = ReferenceEquals(_adornerLayer.ParentVisual, this);
        try
        {
            RemoveVisualChild(_adornerLayer);
            if (ChildAssignmentVersion != version)
            {
                return;
            }

            base.Child = value;
        }
        catch (Exception failure)
        {
            if (ownsLayerRemoval)
            {
                RestoreLayerAfterFailure(failure);
            }

            throw;
        }

        if (ReferenceEquals(_adornerLayer.ParentVisual, this))
        {
            return;
        }

        AddVisualChild(_adornerLayer);
    }

    /// <summary>Retains both exceptions if restoring the previous layer also fails.</summary>
    /// <param name="failure">The original assignment failure.</param>
    private void RestoreLayerAfterFailure(Exception failure)
    {
        if (_adornerLayer.ParentVisual is not null)
        {
            return;
        }

        try
        {
            AddVisualChild(_adornerLayer);
        }
        catch (Exception restorationFailure)
        {
            throw new AggregateException("Child assignment and adorner layer restoration both failed.", failure, restorationFailure);
        }
    }
}

#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Draws over an element, and is placed over that element by an adorner layer.</summary>
[SuppressMessage("Style", "SST1496", Justification = "WPF exposes an abstract adorner base whose contract is supplied by the framework.")]
public abstract class Adorner : FrameworkElement
{
    /// <summary>Stores the element that the adorner decorates.</summary>
    private readonly UIElement _adornedElement;

    /// <summary>Initializes a new instance of the <see cref="Adorner"/> class for an element.</summary>
    /// <param name="adornedElement">The element that the adorner decorates.</param>
    protected Adorner(UIElement adornedElement)
    {
        ArgumentNullException.ThrowIfNull(adornedElement);
        _adornedElement = adornedElement;
    }

    /// <summary>Gets the element that the adorner decorates.</summary>
    public UIElement AdornedElement => _adornedElement;

    /// <summary>Gets or sets a value that indicates whether the adorner is clipped to the layout slot of its element.</summary>
    public bool IsClipEnabled { get; set; }

    /// <summary>Gets the transform that places the adorner, which by default is the transform that the layer supplies.</summary>
    /// <param name="transform">The transform that the layer supplies.</param>
    /// <returns>The transform to use.</returns>
    public virtual GeneralTransform GetDesiredTransform(GeneralTransform transform) => transform;

    /// <summary>Gets the clip that confines the adorner to its layout slot.</summary>
    /// <param name="layoutSlotSize">The size of the layout slot.</param>
    /// <returns>A rectangle clip when clipping is enabled, otherwise null.</returns>
    protected virtual Geometry GetLayoutClip(Size layoutSlotSize) =>
        IsClipEnabled ? new RectangleGeometry(new Rect(0, 0, layoutSlotSize.Width, layoutSlotSize.Height)) : null;

    /// <summary>Sizes the adorner to the element it decorates.</summary>
    /// <param name="constraint">The available size, which the adorner does not use.</param>
    /// <returns>The render size of the adorned element.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Adorner override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Adorner override parameter name.")]
    protected override Size MeasureOverride(Size constraint) => AdornedElement.RenderSize;
}

#nullable restore annotations

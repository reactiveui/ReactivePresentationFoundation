// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides geometry and bounds clipping for presentation elements.</summary>
public partial class UIElement
{
    /// <summary>Identifies the geometry that clips the element's content.</summary>
    public static readonly DependencyProperty ClipProperty = DependencyProperty.Register(
        nameof(Clip),
        typeof(Media.Geometry),
        typeof(UIElement),
        new(null, static (owner, _) => ((UIElement)owner).InvalidateClipLayout()));

    /// <summary>Identifies whether content is clipped to the element's render size.</summary>
    public static readonly DependencyProperty ClipToBoundsProperty = DependencyProperty.Register(
        nameof(ClipToBounds),
        typeof(bool),
        typeof(UIElement),
        new(false, static (owner, _) => ((UIElement)owner).InvalidateClipLayout()));

    /// <summary>Gets or sets the geometry that clips the element's content.</summary>
#nullable disable annotations
    public Media.Geometry Clip
#nullable restore annotations
    {
        get => (Media.Geometry)GetValue(ClipProperty)!;
        set => SetValue(ClipProperty, value);
    }

    /// <summary>Gets or sets whether content is clipped to the element's render size.</summary>
    public bool ClipToBounds
    {
        get => (bool)GetValue(ClipToBoundsProperty)!;
        set => SetValue(ClipToBoundsProperty, value);
    }

    /// <summary>Gets whether a renderer or hit tester is asking for a supplemental provider clip.</summary>
    internal bool IsReadingSupplementalLayoutClip { get; private set; }

    /// <summary>Queries the RPF provider while allowing the framework implementation to omit its legacy rectangle.</summary>
    /// <param name="provider">The provider implemented by this element.</param>
    /// <returns>The custom provider rectangle, if any.</returns>
    internal Rect? ReadSupplementalLayoutClip(RPF.Presentation.IVisualLayoutClipProvider provider)
    {
        var previous = IsReadingSupplementalLayoutClip;
        IsReadingSupplementalLayoutClip = true;
        try
        {
            return provider.LayoutClip;
        }
        finally
        {
            IsReadingSupplementalLayoutClip = previous;
        }
    }

    /// <summary>Queries the layout clip using the last valid arrange slot.</summary>
    /// <returns>The layout geometry, or null if layout is invalid or does not clip.</returns>
    internal Media.Geometry? GetValidLayoutClip() => IsMeasureValid && IsArrangeValid ? GetLayoutClip(_previousFinalRect.Size) : null;

    /// <summary>Gets the geometry supplied by layout for the current render size.</summary>
    /// <param name="layoutSlotSize">The size of the slot assigned by the parent.</param>
    /// <returns>The layout geometry, or null when layout does not clip.</returns>
    /// <remarks>The base implementation returns a frozen rectangle of the render bounds when <see cref="ClipToBounds"/> is true.</remarks>
#nullable disable annotations
    protected virtual Media.Geometry GetLayoutClip(Size layoutSlotSize)
#nullable restore annotations
    {
        if (!ClipToBounds)
        {
            return null;
        }

        var clip = new Media.RectangleGeometry(new Rect(RenderSize));
        clip.Freeze();
        return clip;
    }

    /// <summary>Checks whether two rectangular clips can share the current retained geometry.</summary>
    /// <param name="current">The retained rectangle.</param>
    /// <param name="requested">The requested rectangle.</param>
    /// <returns>Whether the geometry, transform reference and frozen state agree within WPF's tolerance.</returns>
    private static bool AreClipRectanglesClose(Media.RectangleGeometry current, Media.RectangleGeometry requested)
    {
        var currentRect = current.Rect;
        var requestedRect = requested.Rect;
        return AreLayoutCoordinatesClose(currentRect.X, requestedRect.X) &&
            AreLayoutCoordinatesClose(currentRect.Y, requestedRect.Y) &&
            AreLayoutCoordinatesClose(currentRect.Width, requestedRect.Width) &&
            AreLayoutCoordinatesClose(currentRect.Height, requestedRect.Height) &&
            AreLayoutCoordinatesClose(current.RadiusX, requested.RadiusX) &&
            AreLayoutCoordinatesClose(current.RadiusY, requested.RadiusY) &&
            ReferenceEquals(current.Transform, requested.Transform) &&
            current.IsFrozen == requested.IsFrozen;
    }

    /// <summary>Requests arrangement when the effective clip or a mutable subproperty changes.</summary>
    private void InvalidateClipLayout()
    {
        if ((!_hasMeasured && !_hasArranged) || !IsArrangeValid || _arranging)
        {
            return;
        }

        QueueArrangeLayout();
    }

    /// <summary>Publishes the layout and explicit clips after the arrangement callback succeeds.</summary>
    /// <param name="layoutSlotSize">The size of the slot assigned by the parent.</param>
    private void PublishArrangeClip(Size layoutSlotSize)
    {
        var layoutClip = GetLayoutClip(layoutSlotSize);
        var explicitClip = Clip;
        var clip = layoutClip ?? explicitClip;
        if (layoutClip is not null && explicitClip is not null)
        {
            clip = new Media.CombinedGeometry(Media.GeometryCombineMode.Intersect, layoutClip, explicitClip);
        }

        var current = VisualClip;
        if (ReferenceEquals(current, clip) ||
            (current is Media.RectangleGeometry currentRect && clip is Media.RectangleGeometry requestedRect &&
                AreClipRectanglesClose(currentRect, requestedRect)))
        {
            return;
        }

        var clipToBounds = ClipToBounds;
        VisualClip = clip;
        if (ReferenceEquals(Clip, explicitClip) && ClipToBounds == clipToBounds)
        {
            return;
        }

        // A visual invalidation observer may request a different clip during publication.
        QueueArrangeLayout();
    }
}

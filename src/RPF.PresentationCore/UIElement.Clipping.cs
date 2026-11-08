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
        new(false, static (owner, _) => ((UIElement)owner).InvalidateArrange()));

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
        if ((!_hasMeasured && !_hasArranged) || !IsArrangeValid)
        {
            return;
        }

        QueueArrangeLayout();
    }

    /// <summary>Publishes the explicit clip after the arrangement callback succeeds.</summary>
    private void PublishArrangeClip()
    {
        var clip = Clip;
        var current = VisualClip;
        if (ReferenceEquals(current, clip) ||
            (current is Media.RectangleGeometry currentRect && clip is Media.RectangleGeometry requestedRect &&
                AreClipRectanglesClose(currentRect, requestedRect)))
        {
            return;
        }

        VisualClip = clip;
        if (ReferenceEquals(Clip, clip))
        {
            return;
        }

        // A visual invalidation observer may request a different clip during publication.
        QueueArrangeLayout();
    }
}

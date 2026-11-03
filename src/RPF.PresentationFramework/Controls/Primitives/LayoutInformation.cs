// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows.Controls.Primitives;

/// <summary>Provides layout information about elements and dispatchers.</summary>
public static class LayoutInformation
{
    /// <summary>Gets the layout slot assigned to an element by its last arrange.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The layout slot, or the empty rectangle when the element has not been arranged.</returns>
    public static Rect GetLayoutSlot(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.LayoutSlot;
    }

    /// <summary>Gets the clip geometry that layout applied to an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The clip geometry, or null when layout does not clip the element.</returns>
    public static Geometry? GetLayoutClip(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element is IVisualLayoutClipProvider provider && provider.LayoutClip is { } clip ? new RectangleGeometry(clip) : null;
    }

    /// <summary>Gets the element whose layout most recently failed on a dispatcher.</summary>
    /// <param name="dispatcher">The dispatcher.</param>
    /// <returns>The failing element, or null when no layout has failed.</returns>
    public static UIElement? GetLayoutExceptionElement(Threading.Dispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        return UIElement.FindLayoutExceptionElement(dispatcher);
    }
}

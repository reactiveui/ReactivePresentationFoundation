// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/UIElement.cs.
using System.Windows.Media;

namespace System.Windows;

/// <summary>Provides the pixel snapping guidelines that <see cref="SnapsToDevicePixels"/> publishes for the element's own drawing.</summary>
public partial class UIElement
{
    /// <summary>Keeps the collection with the guidelines at zero and at the extent, or creates it.</summary>
    /// <param name="lines">The current guidelines, if any.</param>
    /// <param name="extent">The size of the element along the axis.</param>
    /// <returns>The guidelines to publish.</returns>
    private static DoubleCollection UpdateGuidelines(DoubleCollection? lines, double extent)
    {
        if (lines is null)
        {
            return [0D, extent];
        }

        // Check to avoid dirtying the renderer.
        var last = lines.Count - 1;
        if (!AreLayoutCoordinatesClose(lines[last], extent))
        {
            lines[last] = extent;
        }

        return lines;
    }

    /// <summary>Publishes the guidelines at the left and right edges of the element's own drawing, or none when it does not snap or draws nothing.</summary>
    private void UpdatePixelSnappingGuidelines()
    {
        if (!SnapsToDevicePixels || _renderCommands.Length == 0)
        {
            VisualXSnappingGuidelines = null!;
            VisualYSnappingGuidelines = null!;
            return;
        }

        var size = RenderSize;
        VisualXSnappingGuidelines = UpdateGuidelines(VisualXSnappingGuidelines, size.Width);
        VisualYSnappingGuidelines = UpdateGuidelines(VisualYSnappingGuidelines, size.Height);
    }

    /// <summary>Reacts to a change of <see cref="SnapsToDevicePixels"/>: a measured element is arranged again, as WPF does.</summary>
    private void OnSnapsToDevicePixelsChanged()
    {
        InvalidateVisualResource();
        UpdatePixelSnappingGuidelines();

        // If never measured, then nothing to do: it is measured at some point.
        if (!_hasMeasured && !_hasArranged)
        {
            return;
        }

        InvalidateArrange();
    }
}

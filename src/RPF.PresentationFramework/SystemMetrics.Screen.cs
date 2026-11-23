// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows;

/// <summary>Composes the screen and input metrics that need more than one value.</summary>
internal static partial class SystemMetrics
{
    /// <summary>The longest interval between the clicks of a double click when the source has no setting.</summary>
    private const int DefaultDoubleClickTime = 500;

    /// <summary>The width and height of the rectangle around the first click of a double click when the source has no setting.</summary>
    private const double DefaultDoubleClickSize = 4;

    /// <summary>The factor from the size of the rectangle around the first click to the distance from its center.</summary>
    private const double Half = 0.5;

    /// <summary>Gets the work area of the primary screen.</summary>
    /// <param name="fallback">The portable default, for a source without a work area.</param>
    /// <returns>The work area; the default when the source does not have the width and height.</returns>
    internal static Rect GetWorkArea(Rect fallback)
    {
        if (!TryGet(SystemMetric.WorkAreaWidth, out var width) || !TryGet(SystemMetric.WorkAreaHeight, out var height))
        {
            return fallback;
        }

        _ = TryGet(SystemMetric.WorkAreaLeft, out var left);
        _ = TryGet(SystemMetric.WorkAreaTop, out var top);
        return new(left, top, Math.Max(0, width), Math.Max(0, height));
    }

    /// <summary>Gives the layers below the framework the settings they read without a reference to it: the double click of the mouse.</summary>
    internal static void Apply()
    {
        var milliseconds = GetInt32(SystemMetric.DoubleClickTime, DefaultDoubleClickTime);
        var width = Get(SystemMetric.DoubleClickWidth, DefaultDoubleClickSize);
        var height = Get(SystemMetric.DoubleClickHeight, DefaultDoubleClickSize);

        // The setting is the size of the rectangle around the first click; the tracker compares the distance from its center.
        Input.MouseClickTracker.Configure(Math.Max(0, milliseconds), Math.Max(0, width) * Half, Math.Max(0, height) * Half);
    }
}

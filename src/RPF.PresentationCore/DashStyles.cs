// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides the standard dash styles.</summary>
public static class DashStyles
{
    /// <summary>The standard dash or gap length.</summary>
    private const double DashLength = 2;

    /// <summary>Gets a solid line style.</summary>
    public static DashStyle Solid { get; } = CreateStyle(null, 0);

    /// <summary>Gets a dash pattern with lengths 2, 2 and offset 1.</summary>
    public static DashStyle Dash { get; } = CreateStyle([DashLength, DashLength], 1);

    /// <summary>Gets a dot pattern with lengths 0, 2 and offset 0.</summary>
    public static DashStyle Dot { get; } = CreateStyle([0, DashLength], 0);

    /// <summary>Gets a dash-dot pattern with lengths 2, 2, 0, 2 and offset 1.</summary>
    public static DashStyle DashDot { get; } = CreateStyle([DashLength, DashLength, 0, DashLength], 1);

    /// <summary>Gets a dash-dot-dot pattern with lengths 2, 2, 0, 2, 0, 2 and offset 1.</summary>
    public static DashStyle DashDotDot { get; } = CreateStyle([DashLength, DashLength, 0, DashLength, 0, DashLength], 1);

    /// <summary>Creates a shared immutable dash pattern.</summary>
    /// <param name="dashes">The dash and gap lengths.</param>
    /// <param name="offset">The starting offset.</param>
    /// <returns>The frozen style.</returns>
    private static DashStyle CreateStyle(double[]? dashes, double offset)
    {
        var style = new DashStyle(dashes, offset);
        style.Freeze();
        return style;
    }
}

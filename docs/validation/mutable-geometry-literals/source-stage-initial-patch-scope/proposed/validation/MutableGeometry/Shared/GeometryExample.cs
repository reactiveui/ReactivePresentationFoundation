// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace MutableGeometry.Example;

/// <summary>Shows ordinary WPF geometry values copied and reassigned through a Border.</summary>
public static class GeometryExample
{
    /// <summary>Builds a border using named constructor arguments and mutable local geometry values.</summary>
    /// <returns>The configured border.</returns>
    public static Border CreateBorder()
    {
        const double BorderHorizontal = 2;
        const double BorderVertical = 1;
        const double PaddingDefault = 8;
        const double PaddingLeft = 16;
        const double PaddingRight = 12;
        const double RadiusTop = 8;
        const double RadiusBottom = 3;
        var border = new Border
        {
            BorderThickness = new(left: BorderHorizontal, top: BorderVertical, right: BorderHorizontal, bottom: BorderVertical),
            CornerRadius = new(topLeft: RadiusBottom, topRight: RadiusBottom, bottomRight: RadiusBottom, bottomLeft: RadiusBottom),
        };
        var padding = new Thickness(PaddingDefault);
        padding.Left = PaddingLeft;
        padding.Right = PaddingRight;
        border.Padding = padding;
        var radius = border.CornerRadius;
        radius.TopLeft = RadiusTop;
        radius.TopRight = RadiusTop;
        border.CornerRadius = radius;
        return border;
    }
}

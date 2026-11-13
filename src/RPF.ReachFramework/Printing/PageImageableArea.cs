// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintConfig/PrtCap_Public_Simple.cs.
using System.Globalization;
using System.Text;

namespace System.Printing;

#nullable disable annotations

/// <summary>Describes the area of a page a printer can print on, in units of 1/96 inch.</summary>
public sealed class PageImageableArea
{
    /// <summary>The format of the text form: origin and extent, each as a pair.</summary>
    private static readonly CompositeFormat TextFormat = CompositeFormat.Parse("({0}, {1}), ({2}, {3})");

    /// <summary>Initializes a new instance of the <see cref="PageImageableArea"/> class.</summary>
    /// <param name="originWidth">The distance of the area from the left edge of the page.</param>
    /// <param name="originHeight">The distance of the area from the top edge of the page.</param>
    /// <param name="extentWidth">The width of the area.</param>
    /// <param name="extentHeight">The height of the area.</param>
    internal PageImageableArea(double originWidth, double originHeight, double extentWidth, double extentHeight)
    {
        OriginWidth = originWidth;
        OriginHeight = originHeight;
        ExtentWidth = extentWidth;
        ExtentHeight = extentHeight;
    }

    /// <summary>Gets the height of the area.</summary>
    public double ExtentHeight { get; }

    /// <summary>Gets the width of the area.</summary>
    public double ExtentWidth { get; }

    /// <summary>Gets the distance of the area from the top edge of the page.</summary>
    public double OriginHeight { get; }

    /// <summary>Gets the distance of the area from the left edge of the page.</summary>
    public double OriginWidth { get; }

    /// <summary>Formats the origin and the extent of the area for the current culture.</summary>
    /// <returns>The origin and the extent, each as a pair in parentheses.</returns>
    public override string ToString() => string.Format(CultureInfo.CurrentCulture, TextFormat, OriginWidth, OriginHeight, ExtentWidth, ExtentHeight);
}

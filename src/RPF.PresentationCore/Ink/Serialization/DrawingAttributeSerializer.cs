// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/DrawingAttributeSerializer.cs.
namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Writes and reads the drawing attributes of strokes.</summary>
/// <remarks>
/// The first version of the format stored a pen tip of circle or rectangle, a width and height in HIMETRIC units, a raster
/// operation and a transparency. These values are mapped to the stylus tip, the size, the highlighter flag and the alpha channel.
/// </remarks>
internal static partial class DrawingAttributeSerializer
{
    /// <summary>The raster operation that marks a highlighter.</summary>
    internal const uint RasterOperationMaskPen = 9;

    /// <summary>The raster operation that the first version of the format uses by default.</summary>
    internal const uint RasterOperationDefaultV1 = 13;

    /// <summary>The width that the first version of the format assumes when none is stored.</summary>
    private const double V1PenWidthWhenWidthIsMissing = 25.0;

    /// <summary>The height that the first version of the format assumes when none is stored.</summary>
    private const double V1PenHeightWhenHeightIsMissing = 25.0;

    /// <summary>The transparency that the first version of the format uses by default.</summary>
    private const int TransparencyDefaultV1 = 0;

    /// <summary>The value of an opaque alpha channel.</summary>
    private const int Opaque = 255;

    /// <summary>The pen tip of the first version of the format that draws circles.</summary>
    private const uint PenTipCircle = 0;

    /// <summary>The pen tip of the first version of the format that draws rectangles.</summary>
    private const uint PenTipRectangle = 1;

    /// <summary>Gets a width or height that is limited to the range that drawing attributes allow.</summary>
    /// <param name="heightOrWidth">The size.</param>
    /// <returns>The size, or the nearest limit.</returns>
    internal static double GetCappedHeightOrWidth(double heightOrWidth)
    {
        if (heightOrWidth > DrawingAttributes.MaxHeight)
        {
            return DrawingAttributes.MaxHeight;
        }

        return heightOrWidth < DrawingAttributes.MinHeight ? DrawingAttributes.MinHeight : heightOrWidth;
    }
}

#nullable restore annotations

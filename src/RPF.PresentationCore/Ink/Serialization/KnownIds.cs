// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/System/Windows/Ink/KnownIds.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Holds the GUIDs that the Ink Serialized Format code identifies properties with.</summary>
internal static class KnownIds
{
    /// <summary>The identifier of the X coordinate.</summary>
    internal static readonly Guid X = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.X];

    /// <summary>The identifier of the Y coordinate.</summary>
    internal static readonly Guid Y = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.Y];

    /// <summary>The identifier of the normal pressure.</summary>
    internal static readonly Guid NormalPressure = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.NormalPressure];

    /// <summary>The identifier of the color.</summary>
    internal static readonly Guid Color = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.ColorRef];

    /// <summary>The identifier of the drawing flags.</summary>
    internal static readonly Guid DrawingFlags = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.DrawingFlags];

    /// <summary>The identifier of the transparency.</summary>
    internal static readonly Guid Transparency = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.Transparency];

    /// <summary>The identifier of the curve fitting error.</summary>
    internal static readonly Guid CurveFittingError = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.CurveFittingError];

    /// <summary>The identifier of the raster operation.</summary>
    internal static readonly Guid RasterOperation = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.RasterOperation];

    /// <summary>The identifier of the stylus height.</summary>
    internal static readonly Guid StylusHeight = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.StylusHeight];

    /// <summary>The identifier of the stylus width.</summary>
    internal static readonly Guid StylusWidth = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.StylusWidth];

    /// <summary>The identifier of the pen style.</summary>
    internal static readonly Guid PenStyle = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.PenStyle];

    /// <summary>The identifier of the pen tip.</summary>
    internal static readonly Guid PenTip = KnownIdCache.OriginalISFIdTable[(int)OriginalIsfIdIndex.PenTip];

    /// <summary>The identifier of the stylus tip.</summary>
    internal static readonly Guid StylusTip = new(0x3526_c731, 0xee79, 0x4988, 0xb9, 0x3e, 0x70, 0xd9, 0x2f, 0x89, 0x07, 0xed);

    /// <summary>The identifier of the stylus tip transform.</summary>
    internal static readonly Guid StylusTipTransform = new(0x4b63_bc16, 0x7bc4, 0x4fd2, 0x95, 0xda, 0xac, 0xff, 0x47, 0x75, 0x73, 0x2d);

    /// <summary>The identifier of the highlighter flag.</summary>
    internal static readonly Guid IsHighlighter = new(0xce30_5e1a, 0x0e08, 0x45e3, 0x8c, 0xdc, 0xe4, 0x0b, 0xb4, 0x50, 0x6f, 0x21);
}

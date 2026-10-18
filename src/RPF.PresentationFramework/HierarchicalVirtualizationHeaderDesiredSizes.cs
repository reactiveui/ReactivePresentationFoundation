// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Represents the logical and pixel desired sizes of a hierarchical header.</summary>
[SuppressMessage("Design", "CA1066", Justification = "The canonical WPF struct has a typed Equals overload without implementing IEquatable<T>.")]
[SuppressMessage("Style", "SST1460", Justification = "Preserve canonical WPF members without added readonly metadata.")]
public struct HierarchicalVirtualizationHeaderDesiredSizes
{
    /// <summary>The logical desired size.</summary>
    [SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF field mutability.")]
    [SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF field mutability.")]
    private Size _logicalSize;

    /// <summary>The pixel desired size.</summary>
    [SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF field mutability.")]
    [SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF field mutability.")]
    private Size _pixelSize;

    /// <summary>Initializes a new instance of the <see cref="HierarchicalVirtualizationHeaderDesiredSizes"/> struct.</summary>
    /// <param name="logicalSize">The logical desired size.</param>
    /// <param name="pixelSize">The pixel desired size.</param>
    [SuppressMessage("Style", "SST2241", Justification = "Preserve the canonical WPF constructor and explicit property accessor metadata.")]
    public HierarchicalVirtualizationHeaderDesiredSizes(Size logicalSize, Size pixelSize)
    {
        _logicalSize = logicalSize;
        _pixelSize = pixelSize;
    }

    /// <summary>Gets the logical desired size of the header.</summary>
    public Size LogicalSize
    {
        get => _logicalSize;
    }

    /// <summary>Gets the pixel desired size of the header.</summary>
    public Size PixelSize
    {
        get => _pixelSize;
    }

    /// <summary>Compares the logical and pixel dimensions for equality.</summary>
    /// <param name="headerDesiredSizes1">The first header desired sizes.</param>
    /// <param name="headerDesiredSizes2">The second header desired sizes.</param>
    /// <returns>Whether both desired sizes match using size operator equality.</returns>
    public static bool operator ==(HierarchicalVirtualizationHeaderDesiredSizes headerDesiredSizes1, HierarchicalVirtualizationHeaderDesiredSizes headerDesiredSizes2) =>
        headerDesiredSizes1.LogicalSize == headerDesiredSizes2.LogicalSize && headerDesiredSizes1.PixelSize == headerDesiredSizes2.PixelSize;

    /// <summary>Compares the logical and pixel dimensions for inequality.</summary>
    /// <param name="headerDesiredSizes1">The first header desired sizes.</param>
    /// <param name="headerDesiredSizes2">The second header desired sizes.</param>
    /// <returns>Whether either desired size differs using size operator inequality.</returns>
    public static bool operator !=(HierarchicalVirtualizationHeaderDesiredSizes headerDesiredSizes1, HierarchicalVirtualizationHeaderDesiredSizes headerDesiredSizes2) =>
        headerDesiredSizes1.LogicalSize != headerDesiredSizes2.LogicalSize || headerDesiredSizes1.PixelSize != headerDesiredSizes2.PixelSize;

    /// <summary>Compares an object with this instance using size operator equality.</summary>
    /// <param name="oCompare">The object to compare.</param>
    /// <returns>Whether the object is a header desired sizes value with matching sizes.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF parameter name oCompare.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserve the canonical WPF parameter name oCompare.")]
    [SuppressMessage("Style", "SST1305", Justification = "Preserve the canonical WPF parameter name oCompare.")]
    public override bool Equals(object oCompare) => oCompare is HierarchicalVirtualizationHeaderDesiredSizes headerDesiredSizes && this == headerDesiredSizes;

    /// <summary>Compares another instance using size operator equality.</summary>
    /// <param name="comparisonHeaderSizes">The header desired sizes to compare.</param>
    /// <returns>Whether both desired sizes match.</returns>
    public bool Equals(HierarchicalVirtualizationHeaderDesiredSizes comparisonHeaderSizes) => this == comparisonHeaderSizes;

    /// <summary>Combines the logical and pixel size hash codes with exclusive OR.</summary>
    /// <returns>The combined hash code.</returns>
    [SuppressMessage("Style", "SST1482", Justification = "The canonical WPF struct hashes its stored size components.")]
    public override int GetHashCode() => _logicalSize.GetHashCode() ^ _pixelSize.GetHashCode();
}

#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable
namespace System.Windows.Controls;

/// <summary>Represents the cumulative logical and pixel sizes of hierarchical items.</summary>
[SuppressMessage("Design", "CA1066", Justification = "The canonical public struct provides typed equality without implementing IEquatable<T>.")]
[SuppressMessage("Compatibility", "PSH1014", Justification = "The canonical public struct is not readonly.")]
[SuppressMessage("Compatibility", "PSH1005", Justification = "The canonical type provides equality members without implementing IEquatable<T>.")]
[SuppressMessage("Compatibility", "SST1424", Justification = "Preserve the canonical mutable backing fields.")]
[SuppressMessage("Compatibility", "RCS1169", Justification = "Preserve the canonical mutable backing fields.")]
[SuppressMessage("Compatibility", "SST1460", Justification = "The canonical public members are not readonly.")]
[SuppressMessage("Compatibility", "SST1472", Justification = "Preserve the canonical eight-size constructor.")]
[SuppressMessage("Compatibility", "CA1725", Justification = "Preserve the canonical Equals parameter name.")]
[SuppressMessage("Compatibility", "SST1305", Justification = "Preserve the canonical oCompare parameter name.")]
[SuppressMessage("Compatibility", "SST1318", Justification = "Preserve the canonical Equals parameter name.")]
public struct HierarchicalVirtualizationItemDesiredSizes
{
    /// <summary>The total logical size.</summary>
    private Size _logicalSize;

    /// <summary>The logical size in the viewport.</summary>
    private Size _logicalSizeInViewport;

    /// <summary>The logical size before the viewport.</summary>
    private Size _logicalSizeBeforeViewport;

    /// <summary>The logical size after the viewport.</summary>
    private Size _logicalSizeAfterViewport;

    /// <summary>The total pixel size.</summary>
    private Size _pixelSize;

    /// <summary>The pixel size in the viewport.</summary>
    private Size _pixelSizeInViewport;

    /// <summary>The pixel size before the viewport.</summary>
    private Size _pixelSizeBeforeViewport;

    /// <summary>The pixel size after the viewport.</summary>
    private Size _pixelSizeAfterViewport;

    /// <summary>Initializes a new instance of the <see cref="HierarchicalVirtualizationItemDesiredSizes"/> struct.</summary>
    /// <param name="logicalSize">The total logical size.</param>
    /// <param name="logicalSizeInViewport">The logical size in the viewport.</param>
    /// <param name="logicalSizeBeforeViewport">The logical size before the viewport.</param>
    /// <param name="logicalSizeAfterViewport">The logical size after the viewport.</param>
    /// <param name="pixelSize">The total pixel size.</param>
    /// <param name="pixelSizeInViewport">The pixel size in the viewport.</param>
    /// <param name="pixelSizeBeforeViewport">The pixel size before the viewport.</param>
    /// <param name="pixelSizeAfterViewport">The pixel size after the viewport.</param>
    [SuppressMessage("Style", "SST2241", Justification = "Preserve the canonical WPF constructor and explicit property accessor metadata.")]
    public HierarchicalVirtualizationItemDesiredSizes(
        Size logicalSize,
        Size logicalSizeInViewport,
        Size logicalSizeBeforeViewport,
        Size logicalSizeAfterViewport,
        Size pixelSize,
        Size pixelSizeInViewport,
        Size pixelSizeBeforeViewport,
        Size pixelSizeAfterViewport)
    {
        _logicalSize = logicalSize;
        _logicalSizeInViewport = logicalSizeInViewport;
        _logicalSizeBeforeViewport = logicalSizeBeforeViewport;
        _logicalSizeAfterViewport = logicalSizeAfterViewport;
        _pixelSize = pixelSize;
        _pixelSizeInViewport = pixelSizeInViewport;
        _pixelSizeBeforeViewport = pixelSizeBeforeViewport;
        _pixelSizeAfterViewport = pixelSizeAfterViewport;
    }

    /// <summary>Gets the total item size in logical units.</summary>
    public Size LogicalSize => _logicalSize;

    /// <summary>Gets the item size in the viewport in logical units.</summary>
    public Size LogicalSizeInViewport => _logicalSizeInViewport;

    /// <summary>Gets the cached item size before the viewport in logical units.</summary>
    public Size LogicalSizeBeforeViewport => _logicalSizeBeforeViewport;

    /// <summary>Gets the cached item size after the viewport in logical units.</summary>
    public Size LogicalSizeAfterViewport => _logicalSizeAfterViewport;

    /// <summary>Gets the total item size in pixels.</summary>
    public Size PixelSize => _pixelSize;

    /// <summary>Gets the item size in the viewport in pixels.</summary>
    public Size PixelSizeInViewport => _pixelSizeInViewport;

    /// <summary>Gets the cached item size before the viewport in pixels.</summary>
    public Size PixelSizeBeforeViewport => _pixelSizeBeforeViewport;

    /// <summary>Gets the cached item size after the viewport in pixels.</summary>
    public Size PixelSizeAfterViewport => _pixelSizeAfterViewport;

    /// <summary>Compares all logical and pixel sizes using size equality operators.</summary>
    /// <param name="itemDesiredSizes1">The first value.</param>
    /// <param name="itemDesiredSizes2">The second value.</param>
    /// <returns>Whether every corresponding size compares equal.</returns>
    public static bool operator ==(
        HierarchicalVirtualizationItemDesiredSizes itemDesiredSizes1,
        HierarchicalVirtualizationItemDesiredSizes itemDesiredSizes2) =>
        itemDesiredSizes1.LogicalSize == itemDesiredSizes2.LogicalSize &&
        itemDesiredSizes1.LogicalSizeInViewport == itemDesiredSizes2.LogicalSizeInViewport &&
        itemDesiredSizes1.LogicalSizeBeforeViewport == itemDesiredSizes2.LogicalSizeBeforeViewport &&
        itemDesiredSizes1.LogicalSizeAfterViewport == itemDesiredSizes2.LogicalSizeAfterViewport &&
        itemDesiredSizes1.PixelSize == itemDesiredSizes2.PixelSize &&
        itemDesiredSizes1.PixelSizeInViewport == itemDesiredSizes2.PixelSizeInViewport &&
        itemDesiredSizes1.PixelSizeBeforeViewport == itemDesiredSizes2.PixelSizeBeforeViewport &&
        itemDesiredSizes1.PixelSizeAfterViewport == itemDesiredSizes2.PixelSizeAfterViewport;

    /// <summary>Compares all logical and pixel sizes using size inequality operators.</summary>
    /// <param name="itemDesiredSizes1">The first value.</param>
    /// <param name="itemDesiredSizes2">The second value.</param>
    /// <returns>Whether any corresponding size compares unequal.</returns>
    public static bool operator !=(
        HierarchicalVirtualizationItemDesiredSizes itemDesiredSizes1,
        HierarchicalVirtualizationItemDesiredSizes itemDesiredSizes2) =>
        itemDesiredSizes1.LogicalSize != itemDesiredSizes2.LogicalSize ||
        itemDesiredSizes1.LogicalSizeInViewport != itemDesiredSizes2.LogicalSizeInViewport ||
        itemDesiredSizes1.LogicalSizeBeforeViewport != itemDesiredSizes2.LogicalSizeBeforeViewport ||
        itemDesiredSizes1.LogicalSizeAfterViewport != itemDesiredSizes2.LogicalSizeAfterViewport ||
        itemDesiredSizes1.PixelSize != itemDesiredSizes2.PixelSize ||
        itemDesiredSizes1.PixelSizeInViewport != itemDesiredSizes2.PixelSizeInViewport ||
        itemDesiredSizes1.PixelSizeBeforeViewport != itemDesiredSizes2.PixelSizeBeforeViewport ||
        itemDesiredSizes1.PixelSizeAfterViewport != itemDesiredSizes2.PixelSizeAfterViewport;

    /// <summary>Compares this value with an object using the equality operator.</summary>
    /// <param name="oCompare">The object to compare.</param>
    /// <returns>Whether the object is an equal item desired sizes value.</returns>
    public override bool Equals(object oCompare) =>
        oCompare is HierarchicalVirtualizationItemDesiredSizes itemDesiredSizes && this == itemDesiredSizes;

    /// <summary>Compares this value with another value using the equality operator.</summary>
    /// <param name="comparisonItemSizes">The value to compare.</param>
    /// <returns>Whether every corresponding size compares equal.</returns>
    public bool Equals(HierarchicalVirtualizationItemDesiredSizes comparisonItemSizes) => this == comparisonItemSizes;

    /// <summary>Combines the eight size hash codes with exclusive OR.</summary>
    /// <returns>The combined size hash code.</returns>
    [SuppressMessage("Style", "SST1482", Justification = "The canonical WPF struct hashes its stored mutable fields.")]
    public override int GetHashCode() =>
        _logicalSize.GetHashCode() ^
        _logicalSizeInViewport.GetHashCode() ^
        _logicalSizeBeforeViewport.GetHashCode() ^
        _logicalSizeAfterViewport.GetHashCode() ^
        _pixelSize.GetHashCode() ^
        _pixelSizeInViewport.GetHashCode() ^
        _pixelSizeBeforeViewport.GetHashCode() ^
        _pixelSizeAfterViewport.GetHashCode();
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf at 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Diagnostics.CodeAnalysis;

#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Specifies cache and viewport constraints for hierarchical virtualization.</summary>
[SuppressMessage("Design", "CA1066", Justification = "Pinned WPF declares a typed Equals method without implementing IEquatable.")]
[SuppressMessage("Style", "SST1460", Justification = "Preserve canonical WPF method and getter metadata without readonly attributes.")]
public struct HierarchicalVirtualizationConstraints
{
    /// <summary>The cache lengths before and after the viewport.</summary>
    [SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF mutable field layout.")]
    [SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF mutable field layout.")]
    private VirtualizationCacheLength _cacheLength;

    /// <summary>The units used to measure the cache.</summary>
    [SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF mutable field layout.")]
    [SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF mutable field layout.")]
    private VirtualizationCacheLengthUnit _cacheLengthUnit;

    /// <summary>The constrained viewport.</summary>
    [SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF mutable field layout.")]
    [SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF mutable field layout.")]
    private Rect _viewport;

    /// <summary>The internal scroll generation, independent of value comparison.</summary>
    private long _scrollGeneration;

    /// <summary>Initializes a new instance of the <see cref="HierarchicalVirtualizationConstraints"/> struct.</summary>
    /// <param name="cacheLength">The cache lengths before and after the viewport.</param>
    /// <param name="cacheLengthUnit">The unit used to measure the cache lengths.</param>
    /// <param name="viewport">The constrained viewport.</param>
    [SuppressMessage("Style", "SST2241", Justification = "Preserve the canonical WPF constructor, field storage, and property accessors.")]
    public HierarchicalVirtualizationConstraints(
        VirtualizationCacheLength cacheLength,
        VirtualizationCacheLengthUnit cacheLengthUnit,
        Rect viewport)
    {
        _cacheLength = cacheLength;
        _cacheLengthUnit = cacheLengthUnit;
        _viewport = viewport;
        _scrollGeneration = 0;
    }

    /// <summary>Gets the cache lengths before and after the viewport.</summary>
    public VirtualizationCacheLength CacheLength
    {
        get => _cacheLength;
    }

    /// <summary>Gets the unit used to measure the cache lengths.</summary>
    public VirtualizationCacheLengthUnit CacheLengthUnit
    {
        get => _cacheLengthUnit;
    }

    /// <summary>Gets the constrained viewport.</summary>
    public Rect Viewport
    {
        get => _viewport;
    }

    /// <summary>Gets or sets the internal scroll generation.</summary>
    internal long ScrollGeneration
    {
        get => _scrollGeneration;
        set => _scrollGeneration = value;
    }

    /// <summary>Compares constraints using the canonical WPF equality operation.</summary>
    /// <param name="constraints1">The first constraints value.</param>
    /// <param name="constraints2">The second constraints value.</param>
    /// <returns>Whether the caches and units match and the second viewport equals itself.</returns>
    [SuppressMessage("Style", "SST1474", Justification = "Preserves WPF 10.0.13's second-viewport self-comparison; see pinned authority source line 78.")]
    public static bool operator ==(HierarchicalVirtualizationConstraints constraints1, HierarchicalVirtualizationConstraints constraints2) =>
        constraints1.CacheLength == constraints2.CacheLength &&
        constraints1.CacheLengthUnit == constraints2.CacheLengthUnit &&
        constraints2.Viewport == constraints2.Viewport;

    /// <summary>Determines whether either cache, unit, or viewport differs.</summary>
    /// <param name="constraints1">The first constraints value.</param>
    /// <param name="constraints2">The second constraints value.</param>
    /// <returns>Whether any corresponding value differs.</returns>
    public static bool operator !=(HierarchicalVirtualizationConstraints constraints1, HierarchicalVirtualizationConstraints constraints2) =>
        constraints1.CacheLength != constraints2.CacheLength ||
        constraints1.CacheLengthUnit != constraints2.CacheLengthUnit ||
        constraints1.Viewport != constraints2.Viewport;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF public parameter name oCompare.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical WPF public parameter name oCompare.")]
    [SuppressMessage("Naming", "SST1305", Justification = "Preserve the canonical WPF public parameter name oCompare.")]
    public override bool Equals(object oCompare) => oCompare is HierarchicalVirtualizationConstraints constraints && this == constraints;

    /// <summary>Compares this value with another constraints value using canonical WPF equality.</summary>
    /// <param name="comparisonConstraints">The constraints value to compare.</param>
    /// <returns>The result of the equality operator.</returns>
    public bool Equals(HierarchicalVirtualizationConstraints comparisonConstraints) => this == comparisonConstraints;

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1482", Justification = "The canonical WPF struct hashes its stored mutable fields.")]
    public override int GetHashCode() => _cacheLength.GetHashCode() ^ _cacheLengthUnit.GetHashCode() ^ _viewport.GetHashCode();
}
#nullable restore annotations

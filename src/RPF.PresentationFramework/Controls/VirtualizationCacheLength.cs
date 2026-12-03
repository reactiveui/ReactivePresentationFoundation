// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from validation/COHORTS.md (cohort VirtualizationCacheLengthParityV253); license: third-party/dotnet-wpf/LICENSE.TXT.
// See validation/COHORTS.md (cohort VirtualizationCacheLengthParityV253) and third-party/dotnet-wpf/LICENSE.TXT.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Represents the cache lengths before and after a viewport.</summary>
[TypeConverter(typeof(VirtualizationCacheLengthConverter))]
[SuppressMessage("Style", "PSH1014", Justification = "Preserve the canonical WPF mutable struct metadata without IsReadOnlyAttribute.")]
public struct VirtualizationCacheLength : IEquatable<VirtualizationCacheLength>
{
    /// <summary>The cache before the viewport.</summary>
    private readonly double _cacheBeforeViewport;

    /// <summary>The cache after the viewport.</summary>
    private readonly double _cacheAfterViewport;

    /// <summary>Initializes a new instance of the <see cref="VirtualizationCacheLength"/> struct.</summary>
    /// <param name="cacheBeforeAndAfterViewport">The cache length on both sides.</param>
    public VirtualizationCacheLength(double cacheBeforeAndAfterViewport)
        : this(cacheBeforeAndAfterViewport, cacheBeforeAndAfterViewport)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VirtualizationCacheLength"/> struct.</summary>
    /// <param name="cacheBeforeViewport">The cache before the viewport.</param>
    /// <param name="cacheAfterViewport">The cache after the viewport.</param>
    public VirtualizationCacheLength(double cacheBeforeViewport, double cacheAfterViewport)
    {
        if (double.IsNaN(cacheBeforeViewport))
        {
            throw new ArgumentException("'cacheBeforeViewport' parameter cannot be NaN.");
        }

        if (double.IsNaN(cacheAfterViewport))
        {
            throw new ArgumentException("'cacheAfterViewport' parameter cannot be NaN.");
        }

        _cacheBeforeViewport = cacheBeforeViewport;
        _cacheAfterViewport = cacheAfterViewport;
    }

    /// <summary>Gets the cache before the viewport.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve canonical getter metadata without IsReadOnlyAttribute.")]
    public double CacheBeforeViewport
    {
        get => _cacheBeforeViewport;
    }

    /// <summary>Gets the cache after the viewport.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve canonical getter metadata without IsReadOnlyAttribute.")]
    public double CacheAfterViewport
    {
        get => _cacheAfterViewport;
    }

    /// <summary>Compares two cache lengths for equality.</summary>
    /// <param name="cl1">The first cache length.</param>
    /// <param name="cl2">The second cache length.</param>
    /// <returns>Whether both components match.</returns>
    [SuppressMessage("Style", "SST1473", Justification = "Canonical WPF equality compares double values exactly.")]
    public static bool operator ==(VirtualizationCacheLength cl1, VirtualizationCacheLength cl2) =>
        cl1.CacheBeforeViewport == cl2.CacheBeforeViewport && cl1.CacheAfterViewport == cl2.CacheAfterViewport;

    /// <summary>Compares two cache lengths for inequality.</summary>
    /// <param name="cl1">The first cache length.</param>
    /// <param name="cl2">The second cache length.</param>
    /// <returns>Whether either component differs.</returns>
    [SuppressMessage("Style", "SST1473", Justification = "Canonical WPF inequality compares double values exactly.")]
    public static bool operator !=(VirtualizationCacheLength cl1, VirtualizationCacheLength cl2) =>
        cl1.CacheBeforeViewport != cl2.CacheBeforeViewport || cl1.CacheAfterViewport != cl2.CacheAfterViewport;

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve canonical method metadata without IsReadOnlyAttribute.")]
    [SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical WPF public parameter name oCompare.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserve the canonical WPF public parameter name oCompare.")]
    [SuppressMessage("Style", "SST1305", Justification = "Preserve the canonical WPF public parameter name oCompare.")]
    public override bool Equals(object oCompare) => oCompare is VirtualizationCacheLength length && this == length;

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve canonical method metadata without IsReadOnlyAttribute.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserve the canonical WPF public parameter name cacheLength.")]
    public bool Equals(VirtualizationCacheLength cacheLength) => this == cacheLength;

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve canonical method metadata without IsReadOnlyAttribute.")]
    public override int GetHashCode() => unchecked((int)_cacheBeforeViewport + (int)_cacheAfterViewport);

    /// <inheritdoc/>
    public override string ToString() => VirtualizationCacheLengthConverter.ToString(this, CultureInfo.InvariantCulture);
}
#nullable restore annotations

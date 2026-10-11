// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Globalization;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents page resolution by numeric components, a qualitative label, or both.</summary>
public sealed class PageResolution
{
    /// <summary>Stores the optional horizontal resolution.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF private field metadata.")]
    private int? _x;

    /// <summary>Stores the optional vertical resolution.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF private field metadata.")]
    private int? _y;

    /// <summary>Stores the optional qualitative resolution.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF private field metadata.")]
    private PageQualitativeResolution? _qualitative;

    /// <summary>Initializes a new instance of the <see cref="PageResolution"/> class with numeric components.</summary>
    /// <param name="resolutionX">The horizontal resolution.</param>
    /// <param name="resolutionY">The vertical resolution.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and canonical parameter names.")]
    public PageResolution(int resolutionX, int resolutionY)
    {
        _x = resolutionX;
        _y = resolutionY;
        _qualitative = null;
    }

    /// <summary>Initializes a new instance of the <see cref="PageResolution"/> class with a qualitative label.</summary>
    /// <param name="qualitative">The qualitative resolution.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and canonical parameter name.")]
    public PageResolution(PageQualitativeResolution qualitative)
    {
        _x = null;
        _y = null;
        _qualitative = qualitative;
    }

    /// <summary>Initializes a new instance of the <see cref="PageResolution"/> class with numeric components and a qualitative label.</summary>
    /// <param name="resolutionX">The horizontal resolution.</param>
    /// <param name="resolutionY">The vertical resolution.</param>
    /// <param name="qualitative">The qualitative resolution.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and canonical parameter names.")]
    public PageResolution(int resolutionX, int resolutionY, PageQualitativeResolution qualitative)
    {
        _x = resolutionX;
        _y = resolutionY;
        _qualitative = qualitative;
    }

    /// <summary>Gets the horizontal resolution, or <see langword="null"/> when it was not supplied.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public int? X => _x;

    /// <summary>Gets the vertical resolution, or <see langword="null"/> when it was not supplied.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public int? Y => _y;

    /// <summary>Gets the qualitative resolution, or <see langword="null"/> when it was not supplied.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public PageQualitativeResolution? QualitativeResolution => _qualitative;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1223", Justification = "Preserve WPF composite formatting and current-culture provider dispatch.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1486", Justification = "Preserve the repeated canonical Null markers in WPF's text form.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2249", Justification = "Preserve WPF composite formatting and current-culture provider dispatch.")]
    public override string ToString() =>
        (X is not null ? string.Format(CultureInfo.CurrentCulture, "{0}", X) : "Null") +
        " x " +
        (Y is not null ? string.Format(CultureInfo.CurrentCulture, "{0}", Y) : "Null") +
        " (QualitativeResolution: " +
        (QualitativeResolution is not null ? QualitativeResolution.ToString() : "Null") +
        ")";
}

#nullable restore annotations

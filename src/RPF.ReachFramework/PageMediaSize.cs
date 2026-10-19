// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Globalization;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents a page media size by name, dimensions, or both.</summary>
public sealed class PageMediaSize
{
    /// <summary>Stores the optional canonical media name.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF private field metadata.")]
    private PageMediaSizeName? _mediaSizeName;

    /// <summary>Stores the optional media width in device-independent units.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF private field metadata.")]
    private double? _width;

    /// <summary>Stores the optional media height in device-independent units.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF private field metadata.")]
    private double? _height;

    /// <summary>Initializes a new instance of the <see cref="PageMediaSize"/> class with a name and no dimensions.</summary>
    /// <param name="mediaSizeName">The media size name.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and canonical parameter name.")]
    public PageMediaSize(PageMediaSizeName mediaSizeName)
    {
        _mediaSizeName = mediaSizeName;
        _width = null;
        _height = null;
    }

    /// <summary>Initializes a new instance of the <see cref="PageMediaSize"/> class with the supplied dimensions.</summary>
    /// <param name="width">The media width in device-independent units.</param>
    /// <param name="height">The media height in device-independent units.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and canonical parameter names.")]
    public PageMediaSize(double width, double height)
    {
        _mediaSizeName = null;
        _width = width;
        _height = height;
    }

    /// <summary>Initializes a new instance of the <see cref="PageMediaSize"/> class with a name and the supplied dimensions.</summary>
    /// <param name="mediaSizeName">The media size name.</param>
    /// <param name="width">The media width in device-independent units.</param>
    /// <param name="height">The media height in device-independent units.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and canonical parameter names.")]
    public PageMediaSize(PageMediaSizeName mediaSizeName, double width, double height)
    {
        _mediaSizeName = mediaSizeName;
        _width = width;
        _height = height;
    }

    /// <summary>Gets the media size name, or <see langword="null"/> when it was not supplied.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public PageMediaSizeName? PageMediaSizeName => _mediaSizeName;

    /// <summary>Gets the media width, or <see langword="null"/> when it was not supplied.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public double? Width => _width;

    /// <summary>Gets the media height, or <see langword="null"/> when it was not supplied.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public double? Height => _height;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1223", Justification = "Preserve WPF composite formatting and current-culture provider dispatch.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1486", Justification = "Preserve the repeated canonical Null markers in WPF's text form.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2249", Justification = "Preserve WPF composite formatting and current-culture provider dispatch.")]
    public override string ToString() =>
        (PageMediaSizeName is not null ? string.Format(CultureInfo.CurrentCulture, "{0}", PageMediaSizeName) : "Null") + " (" +
        (Width is not null ? string.Format(CultureInfo.CurrentCulture, "{0}", Width) : "Null") +
        " x " +
        (Height is not null ? string.Format(CultureInfo.CurrentCulture, "{0}", Height) : "Null") +
        ")";
}

#nullable restore annotations

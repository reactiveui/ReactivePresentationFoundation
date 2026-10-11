// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents a page location for displaying an XPS digital signature.</summary>
public class SpotLocation
{
    /// <summary>The URI of the page containing the signature location.</summary>
    private Uri _pageUri;

    /// <summary>The horizontal coordinate of the signature location.</summary>
    private double _startX;

    /// <summary>The vertical coordinate of the signature location.</summary>
    private double _startY;

    /// <summary>Initializes a new instance of the <see cref="SpotLocation"/> class.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1433", Justification = "The explicit constructor preserves the canonical public constructor metadata.")]
    public SpotLocation()
    {
    }

    /// <summary>Gets or sets the URI of the page on which to display the signature.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without CompilerGeneratedAttribute.")]
    public Uri PageUri
    {
        get => _pageUri;

        set => _pageUri = value;
    }

    /// <summary>Gets or sets the horizontal page coordinate for the signature.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without CompilerGeneratedAttribute.")]
    public double StartX
    {
        get => _startX;

        set => _startX = value;
    }

    /// <summary>Gets or sets the vertical page coordinate for the signature.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without CompilerGeneratedAttribute.")]
    public double StartY
    {
        get => _startY;

        set => _startY = value;
    }
}

#nullable restore annotations

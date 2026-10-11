// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort NavigationProgressEventArgsParityV1479); license: third-party/dotnet-wpf/LICENSE.TXT.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Navigation;

#nullable disable annotations

/// <summary>Handles an event reporting navigation download progress.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The progress event data.</param>
[SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical WPF delegate name.")]
[SuppressMessage("Style", "SST1649", Justification = "Preserves the canonical navigation progress delegate beside its event data.")]
public delegate void NavigationProgressEventHandler(object sender, NavigationProgressEventArgs e);

/// <summary>Provides byte counts and the source of a navigation progress event.</summary>
public class NavigationProgressEventArgs : EventArgs
{
    /// <summary>Stores the navigation URI.</summary>
    private readonly Uri _uri;

    /// <summary>Stores the number of bytes read.</summary>
    private readonly long _bytesRead;

    /// <summary>Stores the maximum byte count.</summary>
    private readonly long _maxBytes;

    /// <summary>Stores the navigator raising the event.</summary>
    private readonly object _navigator;

    /// <summary>Initializes a new instance of the <see cref="NavigationProgressEventArgs"/> class.</summary>
    /// <param name="uri">The navigation URI.</param>
    /// <param name="bytesRead">The number of bytes read.</param>
    /// <param name="maxBytes">The maximum byte count.</param>
    /// <param name="Navigator">The navigator raising the event.</param>
    [SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit payload getter metadata.")]
    [SuppressMessage("Naming", "SA1313", Justification = "Preserves the canonical constructor parameter name Navigator.")]
    [SuppressMessage("Naming", "SST1313", Justification = "Preserves the canonical constructor parameter name Navigator.")]
    [SuppressMessage("Naming", "SST1484", Justification = "Preserves the canonical constructor parameter name Navigator.")]
    internal NavigationProgressEventArgs(Uri uri, long bytesRead, long maxBytes, object Navigator)
    {
        _uri = uri;
        _bytesRead = bytesRead;
        _maxBytes = maxBytes;
        _navigator = Navigator;
    }

    /// <summary>Gets the navigation URI.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public Uri Uri => _uri;

    /// <summary>Gets the unmodified number of bytes read.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public long BytesRead => _bytesRead;

    /// <summary>Gets the unmodified maximum byte count.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public long MaxBytes => _maxBytes;

    /// <summary>Gets the navigator that raised the event.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public object Navigator => _navigator;
}

#nullable restore annotations

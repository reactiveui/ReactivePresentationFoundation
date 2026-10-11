// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source and license: validation/COHORTS.md (cohort SimpleEventCarriersParityV3336); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows;

#nullable disable annotations

/// <summary>Contains the new size reported by an automatic resize.</summary>
public class AutoResizedEventArgs : EventArgs
{
    /// <summary>Stores the size snapshot supplied to the constructor.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1456", Justification = "Read-only storage preserves the event payload snapshot.")]
    private readonly Size _size;

    /// <summary>Initializes a new instance of the <see cref="AutoResizedEventArgs"/> class.</summary>
    /// <param name="size">The new size of the HwndSource.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and documented storage layout.")]
    public AutoResizedEventArgs(Size size)
    {
        _size = size;
    }

    /// <summary>Gets the new size of the HwndSource.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public Size Size => _size;
}

#nullable restore annotations

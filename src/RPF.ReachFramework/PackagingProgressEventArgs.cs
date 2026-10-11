// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source and license: validation/COHORTS.md (cohort SimpleEventCarriersParityV3336); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Contains an XPS packaging action and its completed item count.</summary>
public class PackagingProgressEventArgs : EventArgs
{
    /// <summary>Stores the packaging action without restricting enumeration values.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1456", Justification = "Read-only storage preserves the event payload snapshot.")]
    private readonly PackagingAction _action;

    /// <summary>Stores the completed count without restricting its range.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1456", Justification = "Read-only storage preserves the event payload snapshot.")]
    private readonly int _numberCompleted;

    /// <summary>Initializes a new instance of the <see cref="PackagingProgressEventArgs"/> class.</summary>
    /// <param name="action">The packaging action.</param>
    /// <param name="numberCompleted">The number of completed items.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and documented storage layout.")]
    public PackagingProgressEventArgs(PackagingAction action, int numberCompleted)
    {
        _numberCompleted = numberCompleted;
        _action = action;
    }

    /// <summary>Gets the number of completed items.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public int NumberCompleted => _numberCompleted;

    /// <summary>Gets the packaging action.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public PackagingAction Action => _action;
}

#nullable restore annotations

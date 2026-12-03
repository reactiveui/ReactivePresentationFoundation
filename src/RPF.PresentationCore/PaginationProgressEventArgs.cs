// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort PaginationProgressEventArgsParityV1420); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Provides data for the PaginationProgress event.</summary>
public class PaginationProgressEventArgs : EventArgs
{
    /// <summary>The first page paginated.</summary>
    private readonly int _start;

    /// <summary>The number of continuous pages paginated.</summary>
    private readonly int _count;

    /// <summary>Initializes a new instance of the <see cref="PaginationProgressEventArgs"/> class.</summary>
    /// <param name="start">Zero-based page number for the first page paginated.</param>
    /// <param name="count">Number of continuous pages paginated.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves canonical public metadata without synthesized member attributes.")]
    public PaginationProgressEventArgs(int start, int count)
    {
        _start = start;
        _count = count;
    }

    /// <summary>Gets the zero-based number of the first page paginated.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves the canonical public accessor without CompilerGeneratedAttribute.")]
    public int Start
    {
        get => _start;
    }

    /// <summary>Gets the number of continuous pages paginated.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves the canonical public accessor without CompilerGeneratedAttribute.")]
    public int Count
    {
        get => _count;
    }
}

/// <summary>Handles the PaginationProgress event.</summary>
/// <param name="sender">The source of the event.</param>
/// <param name="e">The pagination progress data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The delegate name preserves the canonical WPF public contract.")]
public delegate void PaginationProgressEventHandler(object sender, PaginationProgressEventArgs e);

#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort PagesChangedEventArgsParityV1419); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Provides the range of pages affected by a PagesChanged event.</summary>
public class PagesChangedEventArgs : EventArgs
{
    /// <summary>The zero-based first changed page number.</summary>
    private readonly int _start;

    /// <summary>The number of consecutive changed pages.</summary>
    private readonly int _count;

    /// <summary>Initializes a new instance of the <see cref="PagesChangedEventArgs"/> class.</summary>
    /// <param name="start">The zero-based first changed page number.</param>
    /// <param name="count">The number of consecutive changed pages.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves canonical public metadata without synthesized member attributes.")]
    public PagesChangedEventArgs(int start, int count)
    {
        _start = start;
        _count = count;
    }

    /// <summary>Gets the zero-based first changed page number.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves the canonical public accessor without CompilerGeneratedAttribute.")]
    public int Start
    {
        get => _start;
    }

    /// <summary>Gets the number of consecutive changed pages, or <see cref="int.MaxValue"/> if unknown.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves the canonical public accessor without CompilerGeneratedAttribute.")]
    public int Count
    {
        get => _count;
    }
}

/// <summary>Handles the PagesChanged event.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The changed page range.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The delegate name preserves the canonical WPF public contract.")]
public delegate void PagesChangedEventHandler(object sender, PagesChangedEventArgs e);

#nullable restore annotations

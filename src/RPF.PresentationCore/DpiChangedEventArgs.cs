// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort DpiChangedEventArgsParityV1483); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows;

#nullable disable annotations

/// <summary>The delegate for handlers that receive DPI change event data.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The DPI change event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1649", Justification = "Preserve the canonical WPF delegate alongside its event args in this file.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF DpiChangedEventHandler delegate name.")]
public delegate void DpiChangedEventHandler(object sender, DpiChangedEventArgs e);

/// <summary>Contains the old and new DPI scale for a routed DPI change event.</summary>
public sealed class DpiChangedEventArgs : RoutedEventArgs
{
    /// <summary>Stores the DPI scale before the change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1456", Justification = "Read-only storage preserves the event payload snapshot.")]
    private readonly DpiScale _oldDpi;

    /// <summary>Stores the DPI scale after the change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1456", Justification = "Read-only storage preserves the event payload snapshot.")]
    private readonly DpiScale _newDpi;

    /// <summary>Initializes a new instance of the <see cref="DpiChangedEventArgs"/> class.</summary>
    /// <param name="oldDpi">The scale before the change.</param>
    /// <param name="newDpi">The scale after the change.</param>
    /// <param name="routedEvent">The associated routed event.</param>
    /// <param name="source">The source of the event.</param>
    internal DpiChangedEventArgs(DpiScale oldDpi, DpiScale newDpi, RoutedEvent routedEvent, object source)
        : base(routedEvent, source)
    {
        _oldDpi = oldDpi;
        _newDpi = newDpi;
    }

    /// <summary>Gets the DPI scale before the change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public DpiScale OldDpi => _oldDpi;

    /// <summary>Gets the DPI scale after the change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public DpiScale NewDpi => _newDpi;
}

#nullable restore annotations

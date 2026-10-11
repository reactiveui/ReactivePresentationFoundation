// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort FragmentNavigationEventArgsParityV1478); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Navigation;

#nullable disable annotations

/// <summary>Provides data for navigation to a URI fragment.</summary>
public class FragmentNavigationEventArgs : EventArgs
{
    /// <summary>Stores the fragment supplied by the navigator.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private string _fragment;

    /// <summary>Stores whether the subscriber handled navigation.</summary>
    private bool _handled;

    /// <summary>Stores the navigator that raised the event.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private object _navigator;

    /// <summary>Initializes a new instance of the <see cref="FragmentNavigationEventArgs"/> class.</summary>
    /// <param name="fragment">The fragment being navigated to.</param>
    /// <param name="Navigator">The navigator raising the event.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SA1313", Justification = "Preserves the canonical constructor parameter name Navigator.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Preserves the canonical constructor parameter name Navigator.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit payload getters.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1313", Justification = "Preserves the canonical constructor parameter name Navigator.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1484", Justification = "Preserves the canonical constructor parameter name Navigator.")]
    internal FragmentNavigationEventArgs(string fragment, object Navigator)
    {
        _fragment = fragment;
        _navigator = Navigator;
    }

    /// <summary>Gets the URI fragment, which can be empty to indicate the top of the page.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata.")]
    public string Fragment => _fragment;

    /// <summary>Gets or sets whether a subscriber handled navigation.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata.")]
    public bool Handled
    {
        get => _handled;
        set => _handled = value;
    }

    /// <summary>Gets the navigator that raised the event.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata.")]
    public object Navigator => _navigator;
}

#nullable restore annotations

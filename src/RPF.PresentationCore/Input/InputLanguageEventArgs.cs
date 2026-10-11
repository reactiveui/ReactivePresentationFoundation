// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Globalization;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides the previous and new cultures for an input-language change.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1496", Justification = "Preserve the genuine abstract WPF event-data base class.")]
public abstract class InputLanguageEventArgs : EventArgs
{
    /// <summary>Stores the new input language.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    private CultureInfo _newLanguageId;

    /// <summary>Stores the previous input language.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    private CultureInfo _previousLanguageId;

    /// <summary>Initializes a new instance of the <see cref="InputLanguageEventArgs"/> class.</summary>
    /// <param name="newLanguageId">The new input language.</param>
    /// <param name="previousLanguageId">The previous input language.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and documented storage layout.")]
    protected InputLanguageEventArgs(CultureInfo newLanguageId, CultureInfo previousLanguageId)
    {
        _newLanguageId = newLanguageId;
        _previousLanguageId = previousLanguageId;
    }

    /// <summary>Gets the new input language.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public virtual CultureInfo NewLanguage => _newLanguageId;

    /// <summary>Gets the previous input language.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public virtual CultureInfo PreviousLanguage => _previousLanguageId;
}

/// <summary>Provides data after the input language changes.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1402", Justification = "Preserve the genuine WPF source grouping for this event-data family.")]
public class InputLanguageChangedEventArgs : InputLanguageEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="InputLanguageChangedEventArgs"/> class.</summary>
    /// <param name="newLanguageId">The new input language.</param>
    /// <param name="previousLanguageId">The previous input language.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and documented storage layout.")]
    public InputLanguageChangedEventArgs(CultureInfo newLanguageId, CultureInfo previousLanguageId)
        : base(newLanguageId, previousLanguageId)
    {
    }
}

/// <summary>Provides data before the input language changes.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1402", Justification = "Preserve the genuine WPF source grouping for this event-data family.")]
public class InputLanguageChangingEventArgs : InputLanguageEventArgs
{
    /// <summary>Stores whether the input-language change is rejected.</summary>
    private bool _rejected;

    /// <summary>Initializes a new instance of the <see cref="InputLanguageChangingEventArgs"/> class.</summary>
    /// <param name="newLanguageId">The proposed input language.</param>
    /// <param name="previousLanguageId">The previous input language.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and documented storage layout.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1403", Justification = "Preserve the genuine WPF constructor's explicit false initialization.")]
    public InputLanguageChangingEventArgs(CultureInfo newLanguageId, CultureInfo previousLanguageId)
        : base(newLanguageId, previousLanguageId)
    {
        _rejected = false;
    }

    /// <summary>Gets or sets a value indicating whether the input-language change is rejected.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly accessors without compiler-generated accessor attributes.")]
    public bool Rejected
    {
        get => _rejected;
        set => _rejected = value;
    }
}

#nullable restore annotations

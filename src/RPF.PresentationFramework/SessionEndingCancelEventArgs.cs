// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort SessionEndingCancelEventArgsParityV1572); license: third-party/dotnet-wpf/LICENSE.TXT.
using System.ComponentModel;

namespace System.Windows;

#nullable disable annotations

/// <summary>Provides cancellation data and the reason for a session ending.</summary>
public class SessionEndingCancelEventArgs : CancelEventArgs
{
    /// <summary>Stores the supplied session ending reason.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field.")]
    private ReasonSessionEnding _reasonSessionEnding;

    /// <summary>Initializes a new instance of the <see cref="SessionEndingCancelEventArgs"/> class.</summary>
    /// <param name="reasonSessionEnding">The session ending reason.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit getter metadata.")]
    internal SessionEndingCancelEventArgs(ReasonSessionEnding reasonSessionEnding)
    {
        _reasonSessionEnding = reasonSessionEnding;
    }

    /// <summary>Gets the reason supplied for the session ending.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata.")]
    public ReasonSessionEnding ReasonSessionEnding
    {
        get => _reasonSessionEnding;
    }
}

#nullable restore annotations

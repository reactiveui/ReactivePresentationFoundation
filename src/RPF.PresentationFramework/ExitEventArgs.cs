// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort ExitEventArgsParityV1571); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows;

#nullable disable annotations

/// <summary>Provides the mutable application exit code for an exit event.</summary>
public class ExitEventArgs : EventArgs
{
    /// <summary>Stores the exit code supplied by the application.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SA1401", Justification = "Preserves the canonical internal field.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1307", Justification = "Preserves the canonical internal field name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1401", Justification = "Preserves the canonical internal field accessibility.")]
    internal int _exitCode;

    /// <summary>Initializes a new instance of the <see cref="ExitEventArgs"/> class.</summary>
    /// <param name="exitCode">The initial application exit code.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit property accessors.")]
    internal ExitEventArgs(int exitCode)
    {
        _exitCode = exitCode;
    }

    /// <summary>Gets or sets the exit code returned by the application.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata.")]
    public int ApplicationExitCode
    {
        get => _exitCode;
        set => _exitCode = value;
    }
}

#nullable restore annotations

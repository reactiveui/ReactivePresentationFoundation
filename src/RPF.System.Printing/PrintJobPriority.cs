// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

namespace System.Printing;

/// <summary>Specifies PrintJobPriority values.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1069", Justification = "Canonical WPF PrintJobPriority includes the Minimum and Default numeric aliases.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1234", Justification = "Canonical WPF PrintJobPriority includes the Minimum and Default numeric aliases.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2455", Justification = "Canonical WPF PrintJobPriority includes the Minimum and Default numeric aliases.")]
public enum PrintJobPriority
{
    /// <summary>Specifies None.</summary>
    None = 0,

    /// <summary>Specifies Minimum.</summary>
    Minimum = 1,

    /// <summary>Specifies Default.</summary>
    Default = 1,

    /// <summary>Specifies Maximum.</summary>
    Maximum = 99,
}

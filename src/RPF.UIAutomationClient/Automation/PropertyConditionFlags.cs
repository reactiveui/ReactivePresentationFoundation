// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Automation;

/// <summary>Specifies options for comparing property values in a property condition.</summary>
[System.Flags]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Preserves the canonical WPF PropertyConditionFlags type name.")]
public enum PropertyConditionFlags
{
    /// <summary>Uses the default comparison options.</summary>
    None = 0x00,

    /// <summary>Uses case-insensitive comparison for strings.</summary>
    IgnoreCase = 0x01,
}

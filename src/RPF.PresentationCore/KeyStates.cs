// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Defines the canonical KeyStates input values.</summary>
[Flags]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2313", Justification = "Canonical WPF 10.0.13 KeyStates metadata requires byte storage.")]
public enum KeyStates : byte
{
    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies Down.</summary>
    Down = 1,

    /// <summary>Identifies Toggled.</summary>
    Toggled = 2,
}

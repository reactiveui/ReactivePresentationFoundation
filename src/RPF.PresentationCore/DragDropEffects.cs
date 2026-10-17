// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines the DragDropEffects values.</summary>
[Flags]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2303", Justification = "Canonical WPF uses a signed sign-bit flag and its named composite.")]
public enum DragDropEffects
{
    /// <summary>Identifies Scroll.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2461", Justification = "The canonical Scroll flag occupies the Int32 sign bit.")]
    Scroll = int.MinValue,

    /// <summary>Identifies All.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2461", Justification = "The canonical composite includes the signed Scroll flag.")]
    All = Scroll | Copy | Move,

    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies Copy.</summary>
    Copy = 1,

    /// <summary>Identifies Move.</summary>
    Move = 2,

    /// <summary>Identifies Link.</summary>
    Link = 4,
}

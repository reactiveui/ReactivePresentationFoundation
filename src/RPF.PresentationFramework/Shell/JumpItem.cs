// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shell;

#nullable disable annotations

/// <summary>Strongly types the contents of a jump list. It is not extended outside the framework.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1496", Justification = "WPF JumpItem is abstract with an internal constructor and no abstract members; the WPF API wins.")]
public abstract class JumpItem
{
    /// <summary>Initializes a new instance of the <see cref="JumpItem"/> class.</summary>
    internal JumpItem()
    {
    }

    /// <summary>Gets or sets the category under which the item is shown in the jump list.</summary>
    public string CustomCategory { get; set; }
}

#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>An item of <see cref="SaveContainer"/> with a name and a note.</summary>
public sealed class SaveItem
{
    /// <summary>Gets or sets the name of the item.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the note of the item.</summary>
    [DefaultValue("none")]
    public string Note { get; set; } = "none";
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Text;

/// <summary>Specifies capitalization styles for text.</summary>
[ComVisible(true)]
[Guid("4E33C74B-7848-4f1e-B819-A0D866C2EA1F")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1154", Justification = "Preserve the genuine WPF declaration order, with Other = -1 last.")]
public enum CapStyle
{
    /// <summary>No capitalization style.</summary>
    None = 0,

    /// <summary>Small capitals.</summary>
    SmallCap = 1,

    /// <summary>All capitals.</summary>
    AllCap = 2,

    /// <summary>All petite capitals.</summary>
    AllPetiteCaps = 3,

    /// <summary>Petite capitals.</summary>
    PetiteCaps = 4,

    /// <summary>Unicase text.</summary>
    Unicase = 5,

    /// <summary>Titling capitals.</summary>
    Titling = 6,

    /// <summary>Another capitalization style.</summary>
    Other = -1,
}

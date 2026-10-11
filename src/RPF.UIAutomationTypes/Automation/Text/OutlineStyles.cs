// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Automation.Text;

/// <summary>Values for OutlineStylesAttribute.</summary>
[System.Flags]
[System.Runtime.InteropServices.ComVisible(true)]
[System.Runtime.InteropServices.Guid("1F57B37D-CB59-43f4-95E0-7C9E40DB427E")]
public enum OutlineStyles
{
    /// <summary>No outline style.</summary>
    None = 0,

    /// <summary>An outlined style.</summary>
    Outline = 1,

    /// <summary>A shadowed style.</summary>
    Shadow = 2,

    /// <summary>An engraved style.</summary>
    Engraved = 4,

    /// <summary>An embossed style.</summary>
    Embossed = 8,
}

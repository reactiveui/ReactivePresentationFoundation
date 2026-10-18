// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.Windows.Themes;

/// <summary>Types and orientations of ScrollBar glyphs.</summary>
public enum ScrollGlyph
{
    /// <summary>No glyph.</summary>
    None,

    /// <summary>Arrow pointing left.</summary>
    LeftArrow,

    /// <summary>Arrow pointing right.</summary>
    RightArrow,

    /// <summary>Arrow pointing up.</summary>
    UpArrow,

    /// <summary>Arrow pointing down.</summary>
    DownArrow,

    /// <summary>Vertical gripper.</summary>
    VerticalGripper,

    /// <summary>Horizontal gripper.</summary>
    HorizontalGripper,

    // NOTE: if you add or remove values, update ScrollChrome.IsValidScrollGlyph() in the upstream rendering source.
}

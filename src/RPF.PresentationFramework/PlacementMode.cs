// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Specifies the anchor used to position a transient surface.</summary>
public enum PlacementMode
{
    /// <summary>Uses screen coordinates.</summary>
    Absolute,
    /// <summary>Uses target-relative coordinates.</summary>
    Relative,
    /// <summary>Anchors below the target.</summary>
    Bottom,
    /// <summary>Centers over the target.</summary>
    Center,
    /// <summary>Anchors to the target's right edge.</summary>
    Right,
    /// <summary>Anchors below the pointer.</summary>
    Mouse,
    /// <summary>Uses a target-relative point.</summary>
    RelativePoint,
    /// <summary>Uses an absolute screen point.</summary>
    AbsolutePoint,
    /// <summary>Uses the pointer position.</summary>
    MousePoint,
    /// <summary>Anchors to the target's left edge.</summary>
    Left,
    /// <summary>Anchors above the target.</summary>
    Top,
    /// <summary>Uses a custom placement callback.</summary>
    Custom,
}

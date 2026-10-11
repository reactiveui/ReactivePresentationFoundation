// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Specifies the anchor used to position a transient surface.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum PlacementMode
{
    /// <summary>Uses screen coordinates.</summary>
    Absolute = 0,
    /// <summary>Uses target-relative coordinates.</summary>
    Relative = 1,
    /// <summary>Anchors below the target.</summary>
    Bottom = 2,
    /// <summary>Centers over the target.</summary>
    Center = 3,
    /// <summary>Anchors to the target's right edge.</summary>
    Right = 4,
    /// <summary>Uses an absolute screen point.</summary>
    AbsolutePoint = 5,
    /// <summary>Uses a target-relative point.</summary>
    RelativePoint = 6,
    /// <summary>Anchors below the pointer.</summary>
    Mouse = 7,
    /// <summary>Uses the pointer position.</summary>
    MousePoint = 8,
    /// <summary>Anchors to the target's left edge.</summary>
    Left = 9,
    /// <summary>Anchors above the target.</summary>
    Top = 10,
    /// <summary>Uses a custom placement callback.</summary>
    Custom = 11,
}

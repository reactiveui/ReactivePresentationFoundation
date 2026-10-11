// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shell;

/// <summary>Specifies constants that indicate the direction of the resize grip behavior on an input element.</summary>
public enum ResizeGripDirection
{
    /// <summary>No resize behavior is specified.</summary>
    None = 0,

    /// <summary>The window resizes from its top-left corner.</summary>
    TopLeft = 1,

    /// <summary>The window resizes from its top edge.</summary>
    Top = 2,

    /// <summary>The window resizes from its top-right corner.</summary>
    TopRight = 3,

    /// <summary>The window resizes from its right edge.</summary>
    Right = 4,

    /// <summary>The window resizes from its bottom-right corner.</summary>
    BottomRight = 5,

    /// <summary>The window resizes from its bottom edge.</summary>
    Bottom = 6,

    /// <summary>The window resizes from its bottom-left corner.</summary>
    BottomLeft = 7,

    /// <summary>The windows resizes from its left edge.</summary>
    Left = 8,
}

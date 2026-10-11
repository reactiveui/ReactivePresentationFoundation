// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary> Identifies the various parts of a selection adorner on an <c>System.Windows.Controls.InkCanvas</c> . </summary>
public enum InkCanvasSelectionHitResult
{
    /// <summary> No part of the selection adorner. </summary>
    None = 0,

    /// <summary> The upper left handle of the selection adorner. </summary>
    TopLeft = 1,

    /// <summary> The upper middle handle of the selection adorner. </summary>
    Top = 2,

    /// <summary> The upper right handle of the selection adorner. </summary>
    TopRight = 3,

    /// <summary> The middle handle on the right edge of the selection adorner. </summary>
    Right = 4,

    /// <summary> The lower right handle of the selection adorner. </summary>
    BottomRight = 5,

    /// <summary> The lower middle handle of the selection adorner. </summary>
    Bottom = 6,

    /// <summary> The lower left handle of the selection adorner. </summary>
    BottomLeft = 7,

    /// <summary> The middle handle on the left edge of the selection adorner. </summary>
    Left = 8,

    /// <summary> The area within the bounds of the selection adorner. </summary>
    Selection = 9,
}

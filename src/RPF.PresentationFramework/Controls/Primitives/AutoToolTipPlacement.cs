// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary> Describes the means by which the automatic <c>System.Windows.Controls.ToolTip</c> is positioned on a <c>System.Windows.Controls.Slider</c> control. </summary>
public enum AutoToolTipPlacement
{
    /// <summary> No automatic <c>System.Windows.Controls.ToolTip</c> . </summary>
    None = 0,

    /// <summary> For a horizontal <c>System.Windows.Controls.Slider</c> show the automatic <c>System.Windows.Controls.ToolTip</c> at the top edge of the
    /// <c>System.Windows.Controls.Primitives.Thumb</c> . For a vertical <c>System.Windows.Controls.Slider</c> show the automatic <c>System.Windows.Controls.ToolTip</c> at the left
    /// edge of the <c>System.Windows.Controls.Primitives.Thumb</c> . </summary>
    TopLeft = 1,

    /// <summary> For a horizontal <c>System.Windows.Controls.Slider</c> show the automatic <c>System.Windows.Controls.ToolTip</c> at the bottom edge of the
    /// <c>System.Windows.Controls.Primitives.Thumb</c> . For a vertical <c>System.Windows.Controls.Slider</c> show the automatic <c>System.Windows.Controls.ToolTip</c> at the
    /// right edge of the <c>System.Windows.Controls.Primitives.Thumb</c> . </summary>
    BottomRight = 2,
}

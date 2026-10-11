// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary> Specifies the position of tick marks in a <c>System.Windows.Controls.Slider</c> control with respect to the <c>System.Windows.Controls.Primitives.Track</c> that the
/// control implements. </summary>
public enum TickPlacement
{
    /// <summary> No tick marks appear. </summary>
    None = 0,

    /// <summary> Tick marks appear above the <c>System.Windows.Controls.Primitives.Track</c> for a horizontal <c>System.Windows.Controls.Slider</c> , or to the left of the
    /// <c>System.Windows.Controls.Primitives.Track</c> for a vertical <c>System.Windows.Controls.Slider</c> . </summary>
    TopLeft = 1,

    /// <summary> Tick marks appear below the <c>System.Windows.Controls.Primitives.Track</c> for a horizontal <c>System.Windows.Controls.Slider</c> , or to the right of the
    /// <c>System.Windows.Controls.Primitives.Track</c> for a vertical <c>System.Windows.Controls.Slider</c> . </summary>
    BottomRight = 2,

    /// <summary> Tick marks appear above and below the <c>System.Windows.Controls.Primitives.Track</c> bar for a horizontal <c>System.Windows.Controls.Slider</c> , or to the left
    /// and right of the <c>System.Windows.Controls.Primitives.Track</c> for a vertical <c>System.Windows.Controls.Slider</c> . </summary>
    Both = 3,
}

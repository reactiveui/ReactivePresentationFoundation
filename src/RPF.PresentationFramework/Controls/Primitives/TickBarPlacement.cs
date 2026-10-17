// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary> Specifies the placement of a <c>System.Windows.Controls.Primitives.TickBar</c> with respect to the <c>System.Windows.Controls.Primitives.Track</c> of a
/// <c>System.Windows.Controls.Slider</c> control. </summary>
public enum TickBarPlacement
{
    /// <summary> The tick bar is positioned to the left of the <c>System.Windows.Controls.Primitives.Track</c> of the <c>System.Windows.Controls.Slider</c> . </summary>
    Left = 0,

    /// <summary> The tick bar is positioned above the <c>System.Windows.Controls.Primitives.Track</c> of the <c>System.Windows.Controls.Slider</c> . </summary>
    Top = 1,

    /// <summary> The tick bar is positioned to the right of the <c>System.Windows.Controls.Primitives.Track</c> of the <c>System.Windows.Controls.Slider</c> . </summary>
    Right = 2,

    /// <summary> The tick bar is positioned below the <c>System.Windows.Controls.Primitives.Track</c> of the <c>System.Windows.Controls.Slider</c> . </summary>
    Bottom = 3,
}

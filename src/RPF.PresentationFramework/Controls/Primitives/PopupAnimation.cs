// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary> Describes how a <c>System.Windows.Controls.Primitives.Popup</c> control animates when it opens. </summary>
public enum PopupAnimation
{
    /// <summary> The <c>System.Windows.Controls.Primitives.Popup</c> control appears without animation. </summary>
    None = 0,

    /// <summary> The <c>System.Windows.Controls.Primitives.Popup</c> control gradually appears, or fades in. This effect is created by increasing the opacity of the
    /// <c>System.Windows.Controls.Primitives.Popup</c> window over time. </summary>
    Fade = 1,

    /// <summary> The <c>System.Windows.Controls.Primitives.Popup</c> control slides down or up into place. By default, a <c>System.Windows.Controls.Primitives.Popup</c> slides
    /// down. However, if the screen does not provide enough room for the <c>System.Windows.Controls.Primitives.Popup</c> to slide down, it slides up instead. </summary>
    Slide = 2,

    /// <summary> The <c>System.Windows.Controls.Primitives.Popup</c> control scrolls from the upper-left corner of its parent. If the screen does not provide enough room to allow
    /// the <c>System.Windows.Controls.Primitives.Popup</c> default behavior, the <c>System.Windows.Controls.Primitives.Popup</c> scrolls from the lower-right corner instead.
    /// </summary>
    Scroll = 3,
}

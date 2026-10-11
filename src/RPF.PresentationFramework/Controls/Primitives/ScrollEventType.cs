// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary> Describes the behavior that caused a <c>System.Windows.Controls.Primitives.ScrollBar.Scroll</c> event for a <c>System.Windows.Controls.Primitives.ScrollBar</c>
/// control. </summary>
public enum ScrollEventType
{
    /// <summary> The <c>System.Windows.Controls.Primitives.Thumb</c> was dragged to a new position and is now no longer being dragged by the user. </summary>
    EndScroll = 0,

    /// <summary> The <c>System.Windows.Controls.Primitives.Thumb</c> moved to the <c>System.Windows.Controls.Primitives.RangeBase.Minimum</c> position of the
    /// <c>System.Windows.Controls.Primitives.ScrollBar</c> . For a vertical <c>System.Windows.Controls.Primitives.ScrollBar</c> , this movement occurs when the CTRL+HOME keys are
    /// pressed. This movement corresponds to a <c>System.Windows.Controls.Primitives.ScrollBar.ScrollToTopCommand</c> in a vertical
    /// <c>System.Windows.Controls.Primitives.ScrollBar</c> and a <c>System.Windows.Controls.Primitives.ScrollBar.ScrollToLeftEndCommand</c> in a horizontal
    /// <c>System.Windows.Controls.Primitives.ScrollBar</c> . </summary>
    First = 1,

    /// <summary> The <c>System.Windows.Controls.Primitives.Thumb</c> moved a specified distance, as determined by the value of
    /// <c>System.Windows.Controls.Primitives.RangeBase.LargeChange</c> , to the left for a horizontal <c>System.Windows.Controls.Primitives.ScrollBar</c> or upward for a vertical
    /// <c>System.Windows.Controls.Primitives.ScrollBar</c> . For a vertical <c>System.Windows.Controls.Primitives.ScrollBar</c> , this movement occurs when the page button that is
    /// above the <c>System.Windows.Controls.Primitives.Thumb</c> is pressed, or when the PAGE UP key is pressed, and corresponds to a
    /// <c>System.Windows.Controls.Primitives.ScrollBar.PageUpCommand</c> . For a horizontal <c>System.Windows.Controls.Primitives.ScrollBar</c> , this movement occurs when the
    /// page button to the left of the <c>System.Windows.Controls.Primitives.Thumb</c> is pressed, and corresponds to a
    /// <c>System.Windows.Controls.Primitives.ScrollBar.PageLeftCommand</c> . </summary>
    LargeDecrement = 2,

    /// <summary> The <c>System.Windows.Controls.Primitives.Thumb</c> moved a specified distance, as determined by the value of
    /// <c>System.Windows.Controls.Primitives.RangeBase.LargeChange</c> , to the right for a horizontal <c>System.Windows.Controls.Primitives.ScrollBar</c> or downward for a
    /// vertical <c>System.Windows.Controls.Primitives.ScrollBar</c> . For a vertical <c>System.Windows.Controls.Primitives.ScrollBar</c> , this movement occurs when the page
    /// button that is below the <c>System.Windows.Controls.Primitives.Thumb</c> is pressed, or when the PAGE DOWN key is pressed, and corresponds to a
    /// <c>System.Windows.Controls.Primitives.ScrollBar.PageDownCommand</c> . For a horizontal <c>System.Windows.Controls.Primitives.ScrollBar</c> , this movement occurs when the
    /// page button to the right of the <c>System.Windows.Controls.Primitives.Thumb</c> is pressed, and corresponds to a
    /// <c>System.Windows.Controls.Primitives.ScrollBar.PageRightCommand</c> . </summary>
    LargeIncrement = 3,

    /// <summary> The <c>System.Windows.Controls.Primitives.Thumb</c> moved to the <c>System.Windows.Controls.Primitives.RangeBase.Maximum</c> position of the
    /// <c>System.Windows.Controls.Primitives.ScrollBar</c> . For a vertical <c>System.Windows.Controls.Primitives.ScrollBar</c> , this movement occurs when the CTRL+END keys are
    /// pressed. This movement corresponds to a <c>System.Windows.Controls.Primitives.ScrollBar.ScrollToEndCommand</c> in a vertical
    /// <c>System.Windows.Controls.Primitives.ScrollBar</c> and a <c>System.Windows.Controls.Primitives.ScrollBar.ScrollToRightEndCommand</c> in a horizontal
    /// <c>System.Windows.Controls.Primitives.ScrollBar</c> . </summary>
    Last = 4,

    /// <summary> The <c>System.Windows.Controls.Primitives.Thumb</c> moved a small distance, as determined by the value of
    /// <c>System.Windows.Controls.Primitives.RangeBase.SmallChange</c> , to the left for a horizontal <c>System.Windows.Controls.Primitives.ScrollBar</c> or upward for a vertical
    /// <c>System.Windows.Controls.Primitives.ScrollBar</c> . For a vertical <c>System.Windows.Controls.Primitives.ScrollBar</c> , this movement occurs when the upper
    /// <c>System.Windows.Controls.Primitives.RepeatButton</c> is pressed or when the UP ARROW key is pressed, and corresponds to a
    /// <c>System.Windows.Controls.Primitives.ScrollBar.LineUpCommand</c> . For a horizontal <c>System.Windows.Controls.Primitives.ScrollBar</c> , this movement occurs when the
    /// left <c>System.Windows.Controls.Primitives.RepeatButton</c> is pressed, and corresponds to a <c>System.Windows.Controls.Primitives.ScrollBar.LineLeftCommand</c> .
    /// </summary>
    SmallDecrement = 5,

    /// <summary> The <c>System.Windows.Controls.Primitives.Thumb</c> moved a small distance, as determined by the value of
    /// <c>System.Windows.Controls.Primitives.RangeBase.SmallChange</c> , to the right for a horizontal <c>System.Windows.Controls.Primitives.ScrollBar</c> or downward for a
    /// vertical <c>System.Windows.Controls.Primitives.ScrollBar</c> . For a vertical <c>System.Windows.Controls.Primitives.ScrollBar</c> , this movement occurs when the lower
    /// <c>System.Windows.Controls.Primitives.RepeatButton</c> is pressed or when the DOWN ARROW key is pressed, and corresponds to a
    /// <c>System.Windows.Controls.Primitives.ScrollBar.LineDownCommand</c> . For a horizontal <c>System.Windows.Controls.Primitives.ScrollBar</c> , this movement occurs when the
    /// right <c>System.Windows.Controls.Primitives.RepeatButton</c> is pressed, and corresponds to a <c>System.Windows.Controls.Primitives.ScrollBar.LineRightCommand</c> .
    /// </summary>
    SmallIncrement = 6,

    /// <summary> The <c>System.Windows.Controls.Primitives.Thumb</c> moved to a new position because the user selected Scroll Here in the shortcut menu of the
    /// <c>System.Windows.Controls.Primitives.ScrollBar</c> . This movement corresponds to the <c>System.Windows.Controls.Primitives.ScrollBar.ScrollHereCommand</c> . To view the
    /// shortcut menu, right-click the mouse when the pointer is over the <c>System.Windows.Controls.Primitives.ScrollBar</c> . </summary>
    ThumbPosition = 7,

    /// <summary> The <c>System.Windows.Controls.Primitives.Thumb</c> was dragged and caused a <c>System.Windows.UIElement.MouseMove</c> event. A
    /// <c>System.Windows.Controls.Primitives.ScrollBar.Scroll</c> event of this <c>System.Windows.Controls.Primitives.ScrollEventType</c> may occur more than one time when the
    /// <c>System.Windows.Controls.Primitives.Thumb</c> is dragged in the <c>System.Windows.Controls.Primitives.ScrollBar</c> . </summary>
    ThumbTrack = 8,
}

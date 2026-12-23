// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>
/// Names a numeric setting of the desktop that <see cref="ISystemMetricsSource"/> can supply. Lengths are in device-independent units
/// (1/96 inch), times in milliseconds and switches are 0 (off) or 1 (on).
/// </summary>
public enum SystemMetric
{
    /// <summary>The width of the primary screen.</summary>
    PrimaryScreenWidth,

    /// <summary>The height of the primary screen.</summary>
    PrimaryScreenHeight,

    /// <summary>The left edge of the rectangle that contains all screens.</summary>
    VirtualScreenLeft,

    /// <summary>The top edge of the rectangle that contains all screens.</summary>
    VirtualScreenTop,

    /// <summary>The width of the rectangle that contains all screens.</summary>
    VirtualScreenWidth,

    /// <summary>The height of the rectangle that contains all screens.</summary>
    VirtualScreenHeight,

    /// <summary>The left edge of the work area of the primary screen.</summary>
    WorkAreaLeft,

    /// <summary>The top edge of the work area of the primary screen.</summary>
    WorkAreaTop,

    /// <summary>The width of the work area of the primary screen.</summary>
    WorkAreaWidth,

    /// <summary>The height of the work area of the primary screen.</summary>
    WorkAreaHeight,

    /// <summary>The width of the client area of a full-screen window on the primary screen.</summary>
    FullPrimaryScreenWidth,

    /// <summary>The height of the client area of a full-screen window on the primary screen.</summary>
    FullPrimaryScreenHeight,

    /// <summary>The width of a maximized window on the primary screen.</summary>
    MaximizedPrimaryScreenWidth,

    /// <summary>The height of a maximized window on the primary screen.</summary>
    MaximizedPrimaryScreenHeight,

    /// <summary>The longest time between the clicks of a double click, in milliseconds.</summary>
    DoubleClickTime,

    /// <summary>The width of the area around the first click in which the second click of a double click must land.</summary>
    DoubleClickWidth,

    /// <summary>The height of the area around the first click in which the second click of a double click must land.</summary>
    DoubleClickHeight,

    /// <summary>The time the pointer must rest to hover, in milliseconds.</summary>
    MouseHoverTime,

    /// <summary>The width of the rectangle in which the pointer must rest to hover.</summary>
    MouseHoverWidth,

    /// <summary>The height of the rectangle in which the pointer must rest to hover.</summary>
    MouseHoverHeight,

    /// <summary>The horizontal distance the pointer must move to start a drag.</summary>
    MinimumHorizontalDragDistance,

    /// <summary>The vertical distance the pointer must move to start a drag.</summary>
    MinimumVerticalDragDistance,

    /// <summary>The number of lines one notch of the mouse wheel scrolls.</summary>
    WheelScrollLines,

    /// <summary>The delay before a held key repeats, as the keyboard delay setting of Windows: 0 (250 ms) to 3 (1 s).</summary>
    KeyboardDelay,

    /// <summary>The speed of a repeating key, as the keyboard speed setting of Windows: 0 (about 2.5 per second) to 31 (about 30 per second).</summary>
    KeyboardSpeed,

    /// <summary>Whether the cues of the keyboard, such as the underlined access keys and the focus visual, are always shown.</summary>
    KeyboardCues,

    /// <summary>The width of the text caret.</summary>
    CaretWidth,

    /// <summary>The time the caret takes for one blink, in milliseconds; 0 when the caret does not blink.</summary>
    CaretBlinkTime,

    /// <summary>Whether the functions of the left and right mouse buttons are swapped.</summary>
    SwapButtons,

    /// <summary>Whether a mouse is installed.</summary>
    IsMousePresent,

    /// <summary>Whether the installed mouse has a wheel.</summary>
    IsMouseWheelPresent,

    /// <summary>Whether Windows for Pen Computing is installed.</summary>
    IsPenWindows,

    /// <summary>Whether the computer is a tablet PC.</summary>
    IsTabletPC,

    /// <summary>The time a menu waits before it opens a submenu, in milliseconds.</summary>
    MenuShowDelay,

    /// <summary>Whether the elements of the client area are animated.</summary>
    ClientAreaAnimation,

    /// <summary>Whether menus are animated when they open.</summary>
    MenuAnimation,

    /// <summary>Whether tooltips are animated when they open.</summary>
    ToolTipAnimation,

    /// <summary>Whether the list of a combo box slides open.</summary>
    ComboBoxAnimation,

    /// <summary>Whether menus fade instead of scroll when they are animated.</summary>
    MenuFade,

    /// <summary>Whether tooltips fade when they are animated.</summary>
    ToolTipFade,

    /// <summary>Whether the selected item of a menu fades out after the click.</summary>
    SelectionFade,

    /// <summary>Whether list boxes scroll smoothly.</summary>
    ListBoxSmoothScrolling,

    /// <summary>Whether windows are animated when they are minimized and restored.</summary>
    MinimizeAnimation,

    /// <summary>Whether the user interface effects, such as the animations, are on.</summary>
    UIEffects,

    /// <summary>Whether menus drop down aligned to the right of their anchor, as left-handed settings of Windows ask.</summary>
    MenuDropAlignment,

    /// <summary>The width of the mouse cursor.</summary>
    CursorWidth,

    /// <summary>The height of the mouse cursor.</summary>
    CursorHeight,

    /// <summary>The width of the default icon.</summary>
    IconWidth,

    /// <summary>The height of the default icon.</summary>
    IconHeight,

    /// <summary>The width of the small icon of a title bar or a menu.</summary>
    SmallIconWidth,

    /// <summary>The height of the small icon of a title bar or a menu.</summary>
    SmallIconHeight,

    /// <summary>The WindowCaptionHeight system dimension.</summary>
    WindowCaptionHeight,

    /// <summary>The WindowCaptionButtonWidth system dimension.</summary>
    WindowCaptionButtonWidth,

    /// <summary>The WindowCaptionButtonHeight system dimension.</summary>
    WindowCaptionButtonHeight,

    /// <summary>The SmallWindowCaptionButtonWidth system dimension.</summary>
    SmallWindowCaptionButtonWidth,

    /// <summary>The SmallWindowCaptionButtonHeight system dimension.</summary>
    SmallWindowCaptionButtonHeight,

    /// <summary>The FixedFrameHorizontalBorderHeight system dimension.</summary>
    FixedFrameHorizontalBorderHeight,

    /// <summary>The FixedFrameVerticalBorderWidth system dimension.</summary>
    FixedFrameVerticalBorderWidth,

    /// <summary>The ResizeFrameHorizontalBorderHeight system dimension.</summary>
    ResizeFrameHorizontalBorderHeight,

    /// <summary>The ResizeFrameVerticalBorderWidth system dimension.</summary>
    ResizeFrameVerticalBorderWidth,

    /// <summary>The ThickHorizontalBorderHeight system dimension.</summary>
    ThickHorizontalBorderHeight,

    /// <summary>The ThickVerticalBorderWidth system dimension.</summary>
    ThickVerticalBorderWidth,

    /// <summary>The ThinHorizontalBorderHeight system dimension.</summary>
    ThinHorizontalBorderHeight,

    /// <summary>The ThinVerticalBorderWidth system dimension.</summary>
    ThinVerticalBorderWidth,

    /// <summary>The HorizontalScrollBarButtonWidth system dimension.</summary>
    HorizontalScrollBarButtonWidth,

    /// <summary>The HorizontalScrollBarHeight system dimension.</summary>
    HorizontalScrollBarHeight,

    /// <summary>The HorizontalScrollBarThumbWidth system dimension.</summary>
    HorizontalScrollBarThumbWidth,

    /// <summary>The VerticalScrollBarButtonHeight system dimension.</summary>
    VerticalScrollBarButtonHeight,

    /// <summary>The VerticalScrollBarThumbHeight system dimension.</summary>
    VerticalScrollBarThumbHeight,

    /// <summary>The VerticalScrollBarWidth system dimension.</summary>
    VerticalScrollBarWidth,
    /// <summary>The BorderWidth nonclient dimension.</summary>
    BorderWidth,

    /// <summary>The ScrollWidth nonclient dimension.</summary>
    ScrollWidth,

    /// <summary>The ScrollHeight nonclient dimension.</summary>
    ScrollHeight,

    /// <summary>The CaptionWidth nonclient dimension.</summary>
    CaptionWidth,

    /// <summary>The CaptionHeight nonclient dimension.</summary>
    CaptionHeight,

    /// <summary>The SmallCaptionWidth nonclient dimension.</summary>
    SmallCaptionWidth,

    /// <summary>The SmallCaptionHeight nonclient dimension.</summary>
    SmallCaptionHeight,

    /// <summary>The MenuWidth nonclient dimension.</summary>
    MenuWidth,

    /// <summary>The MenuHeight nonclient dimension.</summary>
    MenuHeight,
}

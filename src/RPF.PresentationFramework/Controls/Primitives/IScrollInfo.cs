// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Controls.Primitives;

/// <summary>Exposes the scrolling state and commands of an element that scrolls its own content, for use by a scroll viewer.</summary>
public interface IScrollInfo
{
    /// <summary>Gets or sets whether the element can scroll horizontally.</summary>
    bool CanHorizontallyScroll { get; set; }

    /// <summary>Gets or sets whether the element can scroll vertically.</summary>
    bool CanVerticallyScroll { get; set; }

    /// <summary>Gets the height of the scrollable content.</summary>
    double ExtentHeight { get; }

    /// <summary>Gets the width of the scrollable content.</summary>
    double ExtentWidth { get; }

    /// <summary>Gets the horizontal offset of the viewport into the content.</summary>
    double HorizontalOffset { get; }

    /// <summary>Gets or sets the scroll viewer that owns the element.</summary>
    ScrollViewer ScrollOwner { get; set; }

    /// <summary>Gets the vertical offset of the viewport into the content.</summary>
    double VerticalOffset { get; }

    /// <summary>Gets the height of the viewport.</summary>
    double ViewportHeight { get; }

    /// <summary>Gets the width of the viewport.</summary>
    double ViewportWidth { get; }

    /// <summary>Scrolls down by one line.</summary>
    void LineDown();

    /// <summary>Scrolls left by one line.</summary>
    void LineLeft();

    /// <summary>Scrolls right by one line.</summary>
    void LineRight();

    /// <summary>Scrolls up by one line.</summary>
    void LineUp();

    /// <summary>Scrolls the viewport so that a rectangle of a visual is visible.</summary>
    /// <param name="visual">The visual that contains the rectangle.</param>
    /// <param name="rectangle">The rectangle to make visible.</param>
    /// <returns>The rectangle that is visible after scrolling.</returns>
    Rect MakeVisible(Visual visual, Rect rectangle);

    /// <summary>Scrolls down in response to a mouse wheel step.</summary>
    void MouseWheelDown();

    /// <summary>Scrolls left in response to a mouse wheel step.</summary>
    void MouseWheelLeft();

    /// <summary>Scrolls right in response to a mouse wheel step.</summary>
    void MouseWheelRight();

    /// <summary>Scrolls up in response to a mouse wheel step.</summary>
    void MouseWheelUp();

    /// <summary>Scrolls down by one page.</summary>
    void PageDown();

    /// <summary>Scrolls left by one page.</summary>
    void PageLeft();

    /// <summary>Scrolls right by one page.</summary>
    void PageRight();

    /// <summary>Scrolls up by one page.</summary>
    void PageUp();

    /// <summary>Sets the horizontal offset of the viewport.</summary>
    /// <param name="offset">The new horizontal offset.</param>
    void SetHorizontalOffset(double offset);

    /// <summary>Sets the vertical offset of the viewport.</summary>
    /// <param name="offset">The new vertical offset.</param>
    void SetVerticalOffset(double offset);
}

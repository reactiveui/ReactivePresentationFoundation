// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Lays out a grid whose content can scroll selectively along one or both axes.</summary>
public class SelectiveScrollingGrid : Grid
{
    /// <summary>Identifies the SelectiveScrollingOrientation attached dependency property.</summary>
    public static readonly DependencyProperty SelectiveScrollingOrientationProperty = DependencyProperty.RegisterAttached(
        nameof(SelectiveScrollingOrientation),
        typeof(SelectiveScrollingOrientation),
        typeof(SelectiveScrollingGrid),
        new FrameworkPropertyMetadata(SelectiveScrollingOrientation.Both));

    /// <summary>Gets the selective scrolling orientation of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The selective scrolling orientation.</returns>
    public static SelectiveScrollingOrientation GetSelectiveScrollingOrientation(DependencyObject element) => (SelectiveScrollingOrientation)element.GetValue(SelectiveScrollingOrientationProperty)!;

    /// <summary>Sets the selective scrolling orientation of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The selective scrolling orientation.</param>
    public static void SetSelectiveScrollingOrientation(DependencyObject element, SelectiveScrollingOrientation value) => element.SetValue(SelectiveScrollingOrientationProperty, value);
}

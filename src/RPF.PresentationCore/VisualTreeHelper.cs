// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides visual tree helper behavior.</summary>
public static class VisualTreeHelper
{
    /// <summary>Performs the get children count operation.</summary>
    /// <param name = "reference">The reference value.</param>
    /// <returns>The operation result.</returns>
    public static int GetChildrenCount(DependencyObject reference) => reference is Visual visual ? visual.VisualChildren.Count : 0;

    /// <summary>Performs the get child operation.</summary>
    /// <param name = "reference">The reference value.</param>
    /// <param name = "childIndex">The childIndex value.</param>
    /// <returns>The operation result.</returns>
    public static DependencyObject GetChild(DependencyObject reference, int childIndex) =>
        reference is Visual visual ? visual.VisualChildren[childIndex] : throw new ArgumentException("The object is not a visual.", nameof(reference));

    /// <summary>Performs the get parent operation.</summary>
    /// <param name = "reference">The reference value.</param>
    /// <returns>The operation result.</returns>
    public static DependencyObject? GetParent(DependencyObject reference) => (reference as Visual)?.VisualParent;
}

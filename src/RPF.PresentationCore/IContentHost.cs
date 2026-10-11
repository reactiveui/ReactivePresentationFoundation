// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows;

#nullable disable annotations

/// <summary>Describes a layout that hosts content elements.</summary>
public interface IContentHost
{
    /// <summary>Finds a hosted input element at the specified point.</summary>
    /// <param name="point">The point relative to this host.</param>
    /// <returns>The element at the point, or null when none is hit.</returns>
    IInputElement InputHitTest(Point point);

    /// <summary>Gets the bounding rectangles of a hosted content element.</summary>
    /// <param name="child">The hosted content element.</param>
    /// <returns>The child's bounding rectangles.</returns>
    ReadOnlyCollection<Rect> GetRectangles(ContentElement child);

    /// <summary>Gets the input elements represented or laid out by this host.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1201", Justification = "Preserve WPF's declared member order.")]
    IEnumerator<IInputElement> HostedElements { get; }

    /// <summary>Notifies the host that a hosted element's desired size changed.</summary>
    /// <param name="child">The hosted element.</param>
    void OnChildDesiredSizeChanged(UIElement child);
}

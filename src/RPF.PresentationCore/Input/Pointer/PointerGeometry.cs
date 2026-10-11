// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Input;

/// <summary>Converts pen and touch positions between the root element and other elements.</summary>
internal static class PointerGeometry
{
    /// <summary>Converts a point of the root element to the coordinates of an element.</summary>
    /// <param name="rootPoint">The point relative to the root element.</param>
    /// <param name="relativeTo">The element to convert to, or null to stay in the coordinates of the root element.</param>
    /// <returns>The point relative to the element.</returns>
    internal static Point FromRoot(Point rootPoint, IInputElement? relativeTo)
    {
        if (relativeTo is ContentElement content)
        {
            relativeTo = MouseGeometry.ContentHost(content);
        }

        return relativeTo is Visual ? MouseGeometry.FromRoot(rootPoint, relativeTo) : rootPoint;
    }

    /// <summary>Converts a point of an element to the coordinates of the root element.</summary>
    /// <param name="element">The element the point is relative to.</param>
    /// <param name="point">The point relative to the element.</param>
    /// <returns>The point relative to the root element.</returns>
    internal static Point ToRoot(IInputElement element, Point point)
    {
        if (element is ContentElement content)
        {
            element = MouseGeometry.ContentHost(content);
        }

        return element is Visual visual ? MouseGeometry.ToRoot(visual, point) : point;
    }
}

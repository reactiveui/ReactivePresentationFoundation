// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/Stroke.cs.
using System.Windows;

namespace MS.Internal.Ink;

/// <summary>Counts and copies the points of an enumerable without enumerating it more often than necessary.</summary>
internal static class IEnumerablePointHelper
{
    /// <summary>Gets the number of points of an enumerable.</summary>
    /// <param name="points">The points.</param>
    /// <returns>The number of points.</returns>
    internal static int GetCount(IEnumerable<Point> points)
    {
        if (points is ICollection<Point> collection)
        {
            return collection.Count;
        }

        var count = 0;
        foreach (var point in points)
        {
            _ = point;
            count++;
        }

        return count;
    }

    /// <summary>Gets the points of an enumerable as an array, which is the enumerable itself when it is an array.</summary>
    /// <param name="points">The points.</param>
    /// <returns>The array of points.</returns>
    internal static Point[] GetPointArray(IEnumerable<Point> points)
    {
        if (points is Point[] array)
        {
            return array;
        }

        var result = new Point[GetCount(points)];
        var index = 0;
        foreach (var point in points)
        {
            result[index] = point;
            index++;
        }

        return result;
    }
}

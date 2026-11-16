// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/VirtualizingStackPanel.cs.
namespace System.Windows.Controls;

/// <summary>
/// Remembers the length along the stack of the container of each item a virtualizing stack panel has measured, and estimates the
/// length of the others from the uniform or average length, as the WPF panel does with its container sizes.
/// </summary>
internal sealed class ItemContainerLengths
{
    /// <summary>The length assumed for a container before any container was measured.</summary>
    private const double DefaultLength = ScrollMetrics.LineDelta;

    /// <summary>The key that stands for a null item.</summary>
    private static readonly object NullItem = new();

    /// <summary>The measured lengths by item.</summary>
    private readonly Dictionary<object, double> _lengths = [];

    /// <summary>The sum of the measured lengths.</summary>
    private double _sum;

    /// <summary>Whether every measured length is the same.</summary>
    private bool _uniform = true;

    /// <summary>The length every measured container has while the lengths are uniform.</summary>
    private double _uniformLength = double.NaN;

    /// <summary>Gets a value indicating whether every container has, or is assumed to have, the same length.</summary>
    internal bool AreUniform => _uniform;

    /// <summary>Gets the uniform length, or the average of the measured lengths, used for containers not measured yet.</summary>
    internal double UniformOrAverage => _lengths.Count == 0 ? DefaultLength : _sum / _lengths.Count;

    /// <summary>Forgets every measured length.</summary>
    internal void Clear()
    {
        _lengths.Clear();
        _sum = 0;
        _uniform = true;
        _uniformLength = double.NaN;
    }

    /// <summary>Gets the measured or estimated length of the container of an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The length.</returns>
    internal double LengthOf(object? item) => _lengths.TryGetValue(item ?? NullItem, out var length) ? length : UniformOrAverage;

    /// <summary>Remembers the measured length of the container of an item.</summary>
    /// <param name="item">The item.</param>
    /// <param name="length">The measured length.</param>
    internal void Store(object? item, double length)
    {
        var key = item ?? NullItem;
        if (_lengths.TryGetValue(key, out var previous))
        {
            _sum -= previous;
        }

        _lengths[key] = length;
        _sum += length;
        if (double.IsNaN(_uniformLength))
        {
            _uniformLength = length;
        }
        else if (Math.Abs(_uniformLength - length) > ScrollMetrics.Tolerance)
        {
            _uniform = false;
        }
    }

    /// <summary>Sums the lengths of the containers of a range of items.</summary>
    /// <param name="items">The item source.</param>
    /// <param name="start">The first item index.</param>
    /// <param name="end">The index after the last item.</param>
    /// <returns>The distance from the start of the first item to the end of the last, negative when the range is reversed.</returns>
    internal double Distance(ItemContainerCoordinator items, int start, int end)
    {
        var sign = end < start ? -1 : 1;
        var low = Math.Min(start, end);
        var high = Math.Max(start, end);
        if (_uniform)
        {
            return sign * (high - low) * UniformOrAverage;
        }

        var distance = 0.0;
        for (var index = low; index < high; index++)
        {
            distance += LengthOf(items.SourceItemAt(index));
        }

        return sign * distance;
    }

    /// <summary>Finds the item whose container spans a distance from the start of the stack.</summary>
    /// <param name="items">The item source.</param>
    /// <param name="offset">The distance from the start of the stack.</param>
    /// <param name="start">The distance from the start of the stack to the start of the item found.</param>
    /// <returns>The index of the item, or the last item when the distance is beyond the stack.</returns>
    internal int ItemAt(ItemContainerCoordinator items, double offset, out double start)
    {
        var count = items.SourceCount;
        start = 0;
        if (count == 0 || offset <= 0)
        {
            return 0;
        }

        if (_uniform)
        {
            var length = UniformOrAverage;
            var index = Math.Min(count - 1, (int)Math.Floor(offset / length));
            start = index * length;
            return index;
        }

        for (var index = 0; index < count; index++)
        {
            var length = LengthOf(items.SourceItemAt(index));
            if (offset < start + length || index == count - 1)
            {
                return index;
            }

            start += length;
        }

        return count - 1;
    }

    /// <summary>Counts the items at the end of the stack whose containers fit in a length.</summary>
    /// <param name="items">The item source.</param>
    /// <param name="available">The length.</param>
    /// <returns>The number of whole items that fit, at least one when there are items.</returns>
    internal int TailCount(ItemContainerCoordinator items, double available)
    {
        var used = 0.0;
        var count = 0;
        for (var index = items.SourceCount - 1; index >= 0; index--)
        {
            used += LengthOf(items.SourceItemAt(index));
            if (count > 0 && used > available)
            {
                break;
            }

            count++;
        }

        return count;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Measures live command ranges in an independent local coordinate space.</summary>
public static class DrawingCommandBounds
{
    /// <summary>Measures enclosed content without inheriting state preceding the range.</summary>
    /// <param name="commands">The retained commands.</param>
    /// <param name="start">The first command in the range.</param>
    /// <param name="count">The number of commands in the range.</param>
    /// <returns>The current geometric ink bounds.</returns>
    public static Rect Measure(IReadOnlyList<DrawCommand> commands, int start, int count)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (start > commands.Count || count > commands.Count - start)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        return DrawingVisual.MeasureCommandBounds(commands, start, count);
    }
}

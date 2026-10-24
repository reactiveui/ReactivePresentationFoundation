// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Resolves text effects into contiguous ranges and their immediate target elements.</summary>
#nullable disable annotations
public static class TextEffectResolver
{
    /// <summary>Creates an independent effect for each contiguous text block in a range.</summary>
    /// <param name="startPosition">The inclusive start of the range.</param>
    /// <param name="endPosition">The exclusive end of the range.</param>
    /// <param name="effect">The effect to clone for each text block.</param>
    /// <returns>The disabled targets in document order.</returns>
    public static TextEffectTarget[] Resolve(TextPointer startPosition, TextPointer endPosition, TextEffect effect)
#nullable enable annotations
    {
        ArgumentNullException.ThrowIfNull(effect);
        ArgumentNullException.ThrowIfNull(startPosition);
        ArgumentNullException.ThrowIfNull(endPosition);
        int order;
        try
        {
            order = startPosition.CompareTo(endPosition);
        }
        catch (ArgumentException)
        {
            throw new ArgumentException("The positions belong to different text containers.");
        }

        if (order > 0)
        {
            throw new ArgumentException("The start position must not follow the end position.");
        }

        List<TextEffectTarget> targets = [];
        TextPointer? position = startPosition;
        while (position?.CompareTo(endPosition) < 0)
        {
            if (position.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text)
            {
                position = position.GetNextContextPosition(LogicalDirection.Forward);
                continue;
            }

            var textEnd = position.GetNextContextPosition(LogicalDirection.Forward)!;
            if (textEnd.CompareTo(endPosition) > 0)
            {
                textEnd = endPosition;
            }

            var copy = effect.Clone();
            copy.PositionStart = position.DocumentStart.GetOffsetToPosition(position);
            copy.PositionCount = position.GetOffsetToPosition(textEnd);
            targets.Add(new(position.Parent!, copy));
            position = textEnd;
        }

        return [.. targets];
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/Bidi.cs.
namespace RPF.Media;

/// <summary>The directional status stack of rules X1 to X7, without isolates.</summary>
internal sealed class BidiEmbeddingStack
{
    /// <summary>The distance between a level and the next level of the same direction.</summary>
    private const int LevelStep = 2;

    /// <summary>The levels of the entries, the paragraph level first.</summary>
    private readonly Stack<(byte Level, DirectionClass? Override)> _entries = new();

    /// <summary>The deepest valid level.</summary>
    private readonly byte _maximumDepth;

    /// <summary>The number of embeddings and overrides that did not fit.</summary>
    private int _overflow;

    /// <summary>Initializes a new instance of the <see cref="BidiEmbeddingStack"/> class.</summary>
    /// <param name="paragraphLevel">The paragraph level.</param>
    /// <param name="maximumDepth">The deepest valid level.</param>
    internal BidiEmbeddingStack(byte paragraphLevel, byte maximumDepth)
    {
        _maximumDepth = maximumDepth;
        _entries.Push((paragraphLevel, null));
    }

    /// <summary>Gets the current embedding level.</summary>
    internal byte Level => _entries.Peek().Level;

    /// <summary>Gets the class forced by the current override, if any.</summary>
    internal DirectionClass? Override => _entries.Peek().Override;

    /// <summary>Applies an explicit control.</summary>
    /// <param name="type">The class of the character.</param>
    /// <returns>Whether the character is an explicit control.</returns>
    internal bool Apply(DirectionClass type)
    {
        if (type == DirectionClass.PopDirectionalFormat)
        {
            Pop();
            return true;
        }

        if (type is not (DirectionClass.RightToLeftEmbedding or DirectionClass.LeftToRightEmbedding or DirectionClass.RightToLeftOverride
            or DirectionClass.LeftToRightOverride))
        {
            return false;
        }

        DirectionClass? overriding = type switch
        {
            DirectionClass.RightToLeftOverride => DirectionClass.Right,
            DirectionClass.LeftToRightOverride => DirectionClass.Left,
            _ => null,
        };
        Push(type is DirectionClass.RightToLeftEmbedding or DirectionClass.RightToLeftOverride, overriding);
        return true;
    }

    /// <summary>Pushes the next odd or even level, or counts an overflow.</summary>
    /// <param name="odd">Whether the new level is odd.</param>
    /// <param name="overriding">The forced class, if any.</param>
    private void Push(bool odd, DirectionClass? overriding)
    {
        var level = Level;
        var next = (byte)(odd ? (level + 1) | 1 : (level + LevelStep) & ~1);
        if (_overflow > 0 || next > _maximumDepth)
        {
            _overflow++;
            return;
        }

        _entries.Push((next, overriding));
    }

    /// <summary>Pops an entry, or an overflow, but never the paragraph level.</summary>
    private void Pop()
    {
        if (_overflow > 0)
        {
            _overflow--;
            return;
        }

        if (_entries.Count <= 1)
        {
            return;
        }

        _ = _entries.Pop();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/Bidi.cs.
namespace RPF.Media;

/// <summary>Resolves the levels of one paragraph: the explicit, weak, neutral and implicit rules of the bidirectional algorithm.</summary>
internal sealed partial class BidiParagraph
{
    /// <summary>The deepest embedding level, as in WPF's <c>BidiStack</c>, whose levels from 62 on are invalid.</summary>
    private const byte MaximumDepth = 61;

    /// <summary>The level increase of a number at an even level (rule I1).</summary>
    private const byte NumberIncrease = 2;

    /// <summary>The working class of each code unit.</summary>
    private readonly DirectionClass[] _types;

    /// <summary>The resolved level of each code unit.</summary>
    private readonly byte[] _levels;

    /// <summary>The paragraph level.</summary>
    private readonly byte _paragraphLevel;

    /// <summary>Initializes a new instance of the <see cref="BidiParagraph"/> class.</summary>
    /// <param name="text">The paragraph text.</param>
    /// <param name="paragraphLevel">The paragraph level.</param>
    internal BidiParagraph(ReadOnlySpan<char> text, byte paragraphLevel)
    {
        _paragraphLevel = paragraphLevel;
        _types = new DirectionClass[text.Length];
        _levels = new byte[text.Length];
        for (var index = 0; index < text.Length; index++)
        {
            _types[index] = Bidi.GetClass(text, index);
        }
    }

    /// <summary>Resolves every level.</summary>
    /// <returns>The level of each code unit.</returns>
    internal byte[] Resolve()
    {
        ResolveExplicitLevels();
        var items = CollectItems();
        var runs = SplitLevelRuns(items);
        for (var index = 0; index < runs.Count; index++)
        {
            var previous = index > 0 ? _levels[items[runs[index - 1].End - 1]] : _paragraphLevel;
            var next = index + 1 < runs.Count ? _levels[items[runs[index + 1].Start]] : _paragraphLevel;
            ResolveRun(items.AsSpan(runs[index].Start, runs[index].Length), previous, next);
        }

        AssignRemovedLevels();
        return _levels;
    }

    /// <summary>Gets whether rule X9 removes a class from the analysis.</summary>
    /// <param name="type">The class.</param>
    /// <returns>Whether the class is an explicit control or a boundary neutral.</returns>
    private static bool IsRemoved(DirectionClass type) => type is DirectionClass.BoundaryNeutral or DirectionClass.LeftToRightEmbedding
        or DirectionClass.LeftToRightOverride or DirectionClass.RightToLeftEmbedding or DirectionClass.RightToLeftOverride or DirectionClass.PopDirectionalFormat;

    /// <summary>Gets the strong class of a level's direction.</summary>
    /// <param name="level">The level.</param>
    /// <returns>Right for odd levels, otherwise left.</returns>
    private static DirectionClass DirectionOf(byte level) => Bidi.IsRightToLeft(level) ? DirectionClass.Right : DirectionClass.Left;

    /// <summary>Applies rules X1 to X8 with a level stack and the overflow counter of the algorithm.</summary>
    private void ResolveExplicitLevels()
    {
        var stack = new BidiEmbeddingStack(_paragraphLevel, MaximumDepth);
        for (var index = 0; index < _types.Length; index++)
        {
            var type = _types[index];
            _levels[index] = stack.Level;
            if (stack.Apply(type) || IsRemoved(type))
            {
                continue;
            }

            if (type == DirectionClass.ParagraphSeparator)
            {
                _levels[index] = _paragraphLevel;
                continue;
            }

            _types[index] = stack.Override ?? type;
        }
    }

    /// <summary>Collects the code units that rule X9 keeps.</summary>
    /// <returns>Their indexes in logical order.</returns>
    private int[] CollectItems()
    {
        var count = 0;
        foreach (var type in _types)
        {
            count += IsRemoved(type) ? 0 : 1;
        }

        var items = new int[count];
        var next = 0;
        for (var index = 0; index < _types.Length; index++)
        {
            if (!IsRemoved(_types[index]))
            {
                items[next] = index;
                next++;
            }
        }

        return items;
    }

    /// <summary>Splits the kept code units into level runs (rule X10).</summary>
    /// <param name="items">The kept code units.</param>
    /// <returns>The runs, as ranges of the item array.</returns>
    private List<BidiRun> SplitLevelRuns(int[] items)
    {
        var levels = new byte[items.Length];
        for (var index = 0; index < items.Length; index++)
        {
            levels[index] = _levels[items[index]];
        }

        return Bidi.GetRuns(levels);
    }

    /// <summary>Resolves the weak, neutral and implicit rules of one level run.</summary>
    /// <param name="run">The code units of the run.</param>
    /// <param name="previousLevel">The level before the run.</param>
    /// <param name="nextLevel">The level after the run.</param>
    private void ResolveRun(ReadOnlySpan<int> run, byte previousLevel, byte nextLevel)
    {
        var level = _levels[run[0]];
        var start = DirectionOf(Math.Max(level, previousLevel));
        var end = DirectionOf(Math.Max(level, nextLevel));
        ResolveNonSpacingMarks(run, start);
        ResolveEuropeanNumbers(run, start);
        ResolveSeparators(run);
        ResolveTerminators(run);
        ResolveRemainingWeakTypes(run, start);
        ResolveNeutrals(run, start, end, DirectionOf(level));
        ResolveImplicitLevels(run);
    }

    /// <summary>Gives every removed code unit the level of the code unit before it, or the paragraph level at the start.</summary>
    private void AssignRemovedLevels()
    {
        var previous = _paragraphLevel;
        for (var index = 0; index < _types.Length; index++)
        {
            if (IsRemoved(_types[index]))
            {
                _levels[index] = previous;
            }

            previous = _levels[index];
        }
    }
}

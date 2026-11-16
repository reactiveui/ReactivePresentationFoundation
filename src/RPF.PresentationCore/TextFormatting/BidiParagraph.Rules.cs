// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/Bidi.cs.
namespace RPF.Media;

/// <content>The weak (W1 to W7), neutral (N1, N2) and implicit (I1, I2) rules of one level run.</content>
internal sealed partial class BidiParagraph
{
    /// <summary>Gets whether a class is strong for rules W2 and W7.</summary>
    /// <param name="type">The class.</param>
    /// <returns>Whether the class is left, right or an Arabic letter.</returns>
    private static bool IsStrong(DirectionClass type) => type is DirectionClass.Left or DirectionClass.Right or DirectionClass.ArabicLetter;

    /// <summary>Gets whether a class is neutral for rules N1 and N2.</summary>
    /// <param name="type">The class after the weak rules.</param>
    /// <returns>Whether the class is a separator, white space or another neutral.</returns>
    private static bool IsNeutral(DirectionClass type) => type is DirectionClass.ParagraphSeparator or DirectionClass.SegmentSeparator
        or DirectionClass.WhiteSpace or DirectionClass.OtherNeutral or DirectionClass.GenericNeutral;

    /// <summary>Gets the direction a class gives the neutrals next to it: numbers count as right to left (rule N1).</summary>
    /// <param name="type">The resolved class.</param>
    /// <returns>Left or right.</returns>
    private static DirectionClass NeutralContext(DirectionClass type) => type == DirectionClass.Left ? DirectionClass.Left : DirectionClass.Right;

    /// <summary>Gets whether a class is a number for rule W4.</summary>
    /// <param name="type">The class.</param>
    /// <returns>Whether the class is a European or Arabic number.</returns>
    private static bool IsNumber(DirectionClass type) => type is DirectionClass.EuropeanNumber or DirectionClass.ArabicNumber;

    /// <summary>Gets the level increase of rules I1 and I2.</summary>
    /// <param name="type">The resolved class.</param>
    /// <param name="level">The embedding level.</param>
    /// <returns>The number of levels to add.</returns>
    private static int GetImplicitIncrease(DirectionClass type, byte level) => (Bidi.IsRightToLeft(level), type) switch
    {
        (false, DirectionClass.EuropeanNumber or DirectionClass.ArabicNumber) => NumberIncrease,
        (false, DirectionClass.Right) or (true, DirectionClass.Left or DirectionClass.EuropeanNumber or DirectionClass.ArabicNumber) => 1,
        _ => 0,
    };

    /// <summary>Rule W1: a nonspacing mark takes the class of the character before it.</summary>
    /// <param name="run">The code units of the run.</param>
    /// <param name="start">The class at the start of the run.</param>
    private void ResolveNonSpacingMarks(ReadOnlySpan<int> run, DirectionClass start)
    {
        var previous = start;
        foreach (var index in run)
        {
            if (_types[index] == DirectionClass.NonSpacingMark)
            {
                _types[index] = previous;
            }

            previous = _types[index];
        }
    }

    /// <summary>Rules W2 and W3: a European number after an Arabic letter becomes an Arabic number, and Arabic letters become right to left.</summary>
    /// <param name="run">The code units of the run.</param>
    /// <param name="start">The class at the start of the run.</param>
    private void ResolveEuropeanNumbers(ReadOnlySpan<int> run, DirectionClass start)
    {
        var lastStrong = start;
        foreach (var index in run)
        {
            var type = _types[index];
            if (IsStrong(type))
            {
                lastStrong = type;
            }
            else if (type == DirectionClass.EuropeanNumber && lastStrong == DirectionClass.ArabicLetter)
            {
                _types[index] = DirectionClass.ArabicNumber;
            }
        }

        foreach (var index in run)
        {
            if (_types[index] == DirectionClass.ArabicLetter)
            {
                _types[index] = DirectionClass.Right;
            }
        }
    }

    /// <summary>Rule W4: a single separator between two numbers of the same kind takes their class.</summary>
    /// <param name="run">The code units of the run.</param>
    private void ResolveSeparators(ReadOnlySpan<int> run)
    {
        for (var position = 1; position + 1 < run.Length; position++)
        {
            var before = _types[run[position - 1]];
            var after = _types[run[position + 1]];
            var type = _types[run[position]];
            var european = type == DirectionClass.EuropeanSeparator && before == DirectionClass.EuropeanNumber && after == DirectionClass.EuropeanNumber;
            var common = type == DirectionClass.CommonSeparator && before == after && IsNumber(before);
            if (european || common)
            {
                _types[run[position]] = before;
            }
        }
    }

    /// <summary>Rule W5: a sequence of European terminators next to a European number becomes European numbers.</summary>
    /// <param name="run">The code units of the run.</param>
    private void ResolveTerminators(ReadOnlySpan<int> run)
    {
        var position = 0;
        while (position < run.Length)
        {
            if (_types[run[position]] != DirectionClass.EuropeanTerminator)
            {
                position++;
                continue;
            }

            var end = position;
            while (end < run.Length && _types[run[end]] == DirectionClass.EuropeanTerminator)
            {
                end++;
            }

            var adjacent = (position > 0 && _types[run[position - 1]] == DirectionClass.EuropeanNumber)
                || (end < run.Length && _types[run[end]] == DirectionClass.EuropeanNumber);
            for (var index = position; adjacent && index < end; index++)
            {
                _types[run[index]] = DirectionClass.EuropeanNumber;
            }

            position = end;
        }
    }

    /// <summary>Rules W6 and W7: remaining separators and terminators become neutral, and European numbers after a left-to-right character become left to right.</summary>
    /// <param name="run">The code units of the run.</param>
    /// <param name="start">The class at the start of the run.</param>
    private void ResolveRemainingWeakTypes(ReadOnlySpan<int> run, DirectionClass start)
    {
        var lastStrong = start;
        foreach (var index in run)
        {
            var type = _types[index];
            if (type is DirectionClass.EuropeanSeparator or DirectionClass.EuropeanTerminator or DirectionClass.CommonSeparator)
            {
                _types[index] = DirectionClass.OtherNeutral;
            }
            else if (type is DirectionClass.Left or DirectionClass.Right)
            {
                lastStrong = type;
            }
            else if (type == DirectionClass.EuropeanNumber && lastStrong == DirectionClass.Left)
            {
                _types[index] = DirectionClass.Left;
            }
        }
    }

    /// <summary>Rules N1 and N2: neutrals between characters of one direction take it, other neutrals take the embedding direction.</summary>
    /// <param name="run">The code units of the run.</param>
    /// <param name="start">The class at the start of the run.</param>
    /// <param name="end">The class at the end of the run.</param>
    /// <param name="embedding">The direction of the run's level.</param>
    private void ResolveNeutrals(ReadOnlySpan<int> run, DirectionClass start, DirectionClass end, DirectionClass embedding)
    {
        var position = 0;
        while (position < run.Length)
        {
            if (!IsNeutral(_types[run[position]]))
            {
                position++;
                continue;
            }

            var last = position;
            while (last < run.Length && IsNeutral(_types[run[last]]))
            {
                last++;
            }

            var leading = position == 0 ? start : NeutralContext(_types[run[position - 1]]);
            var trailing = last == run.Length ? end : NeutralContext(_types[run[last]]);
            var resolved = leading == trailing ? leading : embedding;
            for (var index = position; index < last; index++)
            {
                _types[run[index]] = resolved;
            }

            position = last;
        }
    }

    /// <summary>Rules I1 and I2: raises the levels of characters whose direction differs from their level.</summary>
    /// <param name="run">The code units of the run.</param>
    private void ResolveImplicitLevels(ReadOnlySpan<int> run)
    {
        foreach (var index in run)
        {
            _levels[index] = (byte)(_levels[index] + GetImplicitIncrease(_types[index], _levels[index]));
        }
    }
}

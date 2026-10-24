// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Combines a member name with the current-item policy of its preceding separator.</summary>
/// <param name="Name">The CLR property name, or an empty string for a direct step.</param>
/// <param name="DrillIn">The current-item selection policy.</param>
internal readonly record struct BindingPathStep(string Name, PathDrillIn DrillIn)
{
    /// <summary>Parses dot and slash separators without discarding their distinct meanings.</summary>
    /// <param name="path">The property path.</param>
    /// <returns>The ordered property and direct steps.</returns>
    internal static BindingPathStep[] Parse(string? path)
    {
        var normalized = path?.Trim() ?? string.Empty;
        if (normalized is "" or ".")
        {
            return [new(string.Empty, PathDrillIn.Never)];
        }

        if (normalized == "/")
        {
            return [new(string.Empty, PathDrillIn.Always)];
        }

        var steps = new List<BindingPathStep>();
        var (start, drillIn) = GetInitialStep(normalized);

        var parentheses = 0;
        for (var index = start; index < normalized.Length; index++)
        {
            parentheses = GetParenthesisBalance(normalized[index], parentheses);

            if (parentheses != 0 || !IsSeparator(normalized[index]))
            {
                continue;
            }

            var name = normalized[start..index].Trim();
            if (name.Length == 0)
            {
                throw new InvalidOperationException($"Property path '{path}' contains consecutive separators.");
            }

            steps.Add(new(name, drillIn));
            drillIn = GetDrillIn(normalized[index]);
            start = index + 1;
        }

        steps.Add(new(normalized[start..].Trim(), drillIn));
        return [.. steps];
    }

    /// <summary>Tracks nested property references so their internal separators remain part of the name.</summary>
    /// <param name="character">The current path character.</param>
    /// <param name="balance">The preceding parenthesis balance.</param>
    /// <returns>The balance after the current character.</returns>
    private static int GetParenthesisBalance(char character, int balance) => character switch
    {
        '(' => balance + 1,
        ')' => balance - 1,
        _ => balance,
    };

    /// <summary>Finds the first member offset and its implicit or explicit drill policy.</summary>
    /// <param name="path">The non-empty property path.</param>
    /// <returns>The first member offset and drill policy.</returns>
    private static (int Start, PathDrillIn DrillIn) GetInitialStep(string path) =>
        IsSeparator(path[0]) ? (1, GetDrillIn(path[0])) : (0, PathDrillIn.IfNeeded);

    /// <summary>Determines whether a character separates path members.</summary>
    /// <param name="value">The candidate separator.</param>
    /// <returns>Whether the character is a dot or slash.</returns>
    private static bool IsSeparator(char value) => value is '.' or '/';

    /// <summary>Maps an explicit separator to its current-item policy.</summary>
    /// <param name="separator">The dot or slash separator.</param>
    /// <returns>The corresponding drill policy.</returns>
    private static PathDrillIn GetDrillIn(char separator) => separator == '/' ? PathDrillIn.Always : PathDrillIn.Never;
}

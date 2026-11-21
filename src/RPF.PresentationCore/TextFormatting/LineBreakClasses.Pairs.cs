// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The pair rules of the line breaking algorithm.</summary>
internal static partial class LineBreakClasses
{
    /// <summary>The number of line breaking classes.</summary>
    private static readonly int ClassCount = Enum.GetValues<LineBreakClass>().Length;

    /// <summary>The pairs of classes between which no break is allowed whatever precedes the first one: rules LB11, LB12, LB12a and LB13.</summary>
    private static readonly bool[][] NoBreakAlways = CreateNoBreakAlways();

    /// <summary>The pairs of classes between which no break is allowed when only spaces separate them: rules LB14 to LB17.</summary>
    private static readonly bool[][] NoBreakAcrossSpaces = CreateNoBreakAcrossSpaces();

    /// <summary>The pairs of adjacent classes between which no break is allowed after the rules for spaces: rules LB19 to LB30.</summary>
    private static readonly bool[][] NoBreakAdjacent = CreateNoBreakAdjacent();

    /// <summary>
    /// Decides whether a line may break between two clusters, following rules LB7 to LB31 of Unicode Standard Annex 14 for the classes the formatter distinguishes.
    /// </summary>
    /// <param name="before">The class of the cluster before the position.</param>
    /// <param name="after">The class of the cluster after the position.</param>
    /// <param name="anchor">The class of the last cluster before the run of spaces that ends with the cluster before the position; used when that cluster is a space.</param>
    /// <returns>Whether a break is allowed.</returns>
    internal static bool CanBreak(LineBreakClass before, LineBreakClass after, LineBreakClass anchor)
    {
        var through = before == LineBreakClass.Space ? anchor : before;
        if (after is LineBreakClass.Space or LineBreakClass.Tab or LineBreakClass.ZeroWidthSpace)
        {
            return false;
        }

        if (through == LineBreakClass.ZeroWidthSpace)
        {
            return true;
        }

        if (NoBreakAlways[(int)before][(int)after] || NoBreakAcrossSpaces[(int)through][(int)after])
        {
            return false;
        }

        return before is LineBreakClass.Space or LineBreakClass.Tab || !NoBreakAdjacent[(int)before][(int)after];
    }

    /// <summary>Creates an empty table of pairs of classes.</summary>
    /// <returns>The table by first and second class.</returns>
    private static bool[][] CreateTable()
    {
        var table = new bool[ClassCount][];
        for (var index = 0; index < table.Length; index++)
        {
            table[index] = new bool[ClassCount];
        }

        return table;
    }

    /// <summary>Creates the table of the rules that hold whatever precedes the first class.</summary>
    /// <returns>The table by class before and class after.</returns>
    private static bool[][] CreateNoBreakAlways()
    {
        var table = CreateTable();
        var all = Enum.GetValues<LineBreakClass>();
        var spaceLike = new[] { LineBreakClass.Space, LineBreakClass.Tab, LineBreakClass.BreakAfter, LineBreakClass.Hyphen };
        Forbid(table, all, [LineBreakClass.WordJoiner]);
        Forbid(table, [LineBreakClass.WordJoiner, LineBreakClass.Glue], all);
        Forbid(table, Array.FindAll(all, candidate => Array.IndexOf(spaceLike, candidate) < 0), [LineBreakClass.Glue]);
        Forbid(table, all, [LineBreakClass.Closing, LineBreakClass.CloseParenthesis, LineBreakClass.Exclamation, LineBreakClass.InfixSeparator, LineBreakClass.SymbolBreak]);
        return table;
    }

    /// <summary>Creates the table of the rules that hold across spaces.</summary>
    /// <returns>The table by class before the spaces and class after.</returns>
    private static bool[][] CreateNoBreakAcrossSpaces()
    {
        var table = CreateTable();
        Forbid(table, [LineBreakClass.Opening], Enum.GetValues<LineBreakClass>());
        Forbid(table, [LineBreakClass.Quotation], [LineBreakClass.Opening]);
        Forbid(table, [LineBreakClass.Closing, LineBreakClass.CloseParenthesis], [LineBreakClass.Nonstarter]);
        Forbid(table, [LineBreakClass.BreakBoth], [LineBreakClass.BreakBoth]);
        return table;
    }

    /// <summary>Creates the table of the rules for adjacent classes.</summary>
    /// <returns>The table by class before and class after.</returns>
    private static bool[][] CreateNoBreakAdjacent()
    {
        var table = CreateTable();
        var all = Enum.GetValues<LineBreakClass>();
        ForbidQuotationAndBreakRules(table, all);
        ForbidNumberRules(table);
        ForbidLetterRules(table);
        return table;
    }

    /// <summary>Adds the rules for quotation marks, break classes and leaders: LB19, LB21 and LB22.</summary>
    /// <param name="table">The table.</param>
    /// <param name="all">All classes.</param>
    private static void ForbidQuotationAndBreakRules(bool[][] table, LineBreakClass[] all)
    {
        Forbid(table, [LineBreakClass.Quotation], all);
        Forbid(table, all, [LineBreakClass.Quotation]);
        Forbid(table, all, [LineBreakClass.BreakAfter, LineBreakClass.Hyphen, LineBreakClass.Nonstarter]);
        Forbid(table, [LineBreakClass.BreakBefore], all);
        Forbid(table, all, [LineBreakClass.Inseparable]);
    }

    /// <summary>Adds the rules for numbers: LB23, LB23a, LB24 and LB25.</summary>
    /// <param name="table">The table.</param>
    private static void ForbidNumberRules(bool[][] table)
    {
        Forbid(table, [LineBreakClass.Other], [LineBreakClass.Digit]);
        Forbid(table, [LineBreakClass.Digit], [LineBreakClass.Other]);
        Forbid(table, [LineBreakClass.Prefix], [LineBreakClass.Ideograph]);
        Forbid(table, [LineBreakClass.Ideograph], [LineBreakClass.Postfix]);
        Forbid(table, [LineBreakClass.Prefix, LineBreakClass.Postfix], [LineBreakClass.Other]);
        Forbid(table, [LineBreakClass.Other], [LineBreakClass.Prefix, LineBreakClass.Postfix]);
        Forbid(table, [LineBreakClass.Closing, LineBreakClass.CloseParenthesis, LineBreakClass.Digit], [LineBreakClass.Postfix, LineBreakClass.Prefix]);
        Forbid(table, [LineBreakClass.Postfix, LineBreakClass.Prefix], [LineBreakClass.Opening, LineBreakClass.Digit]);
        Forbid(table, [LineBreakClass.Hyphen, LineBreakClass.InfixSeparator, LineBreakClass.SymbolBreak, LineBreakClass.Digit], [LineBreakClass.Digit]);
    }

    /// <summary>Adds the rules for letters and parentheses: LB28, LB29 and LB30.</summary>
    /// <param name="table">The table.</param>
    private static void ForbidLetterRules(bool[][] table)
    {
        Forbid(table, [LineBreakClass.Other], [LineBreakClass.Other]);
        Forbid(table, [LineBreakClass.InfixSeparator], [LineBreakClass.Other]);
        Forbid(table, [LineBreakClass.Other, LineBreakClass.Digit], [LineBreakClass.Opening]);
        Forbid(table, [LineBreakClass.CloseParenthesis], [LineBreakClass.Other, LineBreakClass.Digit]);
    }

    /// <summary>Marks every pair of a class before and a class after as having no break.</summary>
    /// <param name="table">The table.</param>
    /// <param name="before">The classes before the position.</param>
    /// <param name="after">The classes after the position.</param>
    private static void Forbid(bool[][] table, LineBreakClass[] before, LineBreakClass[] after)
    {
        foreach (var first in before)
        {
            foreach (var second in after)
            {
                table[(int)first][(int)second] = true;
            }
        }
    }
}

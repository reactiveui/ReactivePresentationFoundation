// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Public-contract probes shared by candidate tests and a genuine reference caller.</summary>
[SuppressMessage(
    "StyleSharp",
    "SST1471",
    Justification = "Literal endpoints are independent boundary, mutation, equality, boxing, and formatting test vectors; preserving their values keeps the shared contract probes explicit.")]
public static class PageRangeReferenceCaller
{
    /// <summary>Checks page range construction, endpoint mutation, and independent value copies.</summary>
    [SuppressMessage(
        "StyleSharp",
        "SST1129",
        Justification = "The explicit parameterless construction probe is retained alongside the separate default-value probe to verify both caller expressions.")]
    public static void VerifyConstructionAndMutation()
    {
        CheckBounds(default, 0, 0);
        CheckBounds(new(), 0, 0);
        foreach (int page in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            CheckBounds(new(page), page, page);
            foreach (int end in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
            {
                var range = new PageRange(pageFrom: page, pageTo: end);
                CheckBounds(range, page, end);
                range.PageFrom = end;
                range.PageTo = page;
                CheckBounds(range, end, page);
            }
        }

        var original = new PageRange(page: 17);
        var copy = original;
        copy.PageFrom = -4;
        copy.PageTo = int.MaxValue;
        CheckBounds(original, 17, 17);
        CheckBounds(copy, -4, int.MaxValue);
        copy.PageFrom = int.MaxValue;
        CheckBounds(copy, int.MaxValue, int.MaxValue);
    }

    /// <summary>Checks equality, operators, hash consistency, nullable operands, and boxing.</summary>
    [SuppressMessage(
        "Maintainability",
        "CA1508:Avoid dead conditional code",
        Justification = "Intentional runtime contract probes exercise lifted nullable equality operators and nullable boxing, including canonical empty operands.")]
    public static void VerifyEqualityOperatorsAndHash()
    {
        var same = new PageRange(7, 11);
        var equal = new PageRange(7, 11);
        var differentFirst = new PageRange(8, 11);
        var differentSecond = new PageRange(7, 12);
        var differentBoth = new PageRange(8, 12);
        Check(same.Equals(equal), "Typed equal bounds");
        Check(!same.Equals(differentFirst), "Different first bound");
        Check(!same.Equals(differentSecond), "Different second bound");
        Check(!same.Equals(differentBoth), "Different both bounds");
        Check(same == equal, "Equal operators");
        Equal(false, same != equal, "Equal operators");
        foreach (PageRange other in new[] { differentFirst, differentSecond, differentBoth })
        {
            Equal(false, same == other, "Unequal operators");
            Check(same != other, "Unequal operators");
            Equal(false, other == same, "Symmetric unequal operators");
            Check(other != same, "Symmetric unequal operators");
            Check(!same.Equals((object)other), "Unequal boxing");
        }

        Check(same.Equals((object)equal), "Equal boxing");
        Check(!same.Equals((object)null!), "Null object");
        Check(!same.Equals((object)7), "Wrong value type");
        Check(!same.Equals((object)"7-11"), "Wrong reference type");
        Equal(same.GetHashCode(), equal.GetHashCode(), "Equal hashes in the same runtime");
        Equal(same.GetHashCode(), same.GetHashCode(), "Stable hash in the same runtime");
        foreach (PageRange range in new[] { default(PageRange), new PageRange(int.MinValue, int.MaxValue), new PageRange(-9), new PageRange(10, -2) })
        {
            var rebuilt = new PageRange(range.PageFrom, range.PageTo);
            Check(range.Equals(rebuilt), "Rebuilt equal range");
            Equal(range.GetHashCode(), rebuilt.GetHashCode(), "Rebuilt equal hash");
            Equal(range.GetHashCode(), ((object)range).GetHashCode(), "Boxed hash dispatch");
        }

        Check(new PageRange(7).Equals(new(7, 7)), "Constructor equivalence");
        PageRange? empty = null;
        PageRange? secondEmpty = null;
        PageRange? filled = same;
        PageRange? secondFilled = equal;
        Check(empty == secondEmpty, "Two empty nullable operands");
        Equal(false, empty != secondEmpty, "Two empty nullable operands");
        Check(empty != filled, "Empty and filled nullable operands");
        Equal(false, empty == filled, "Empty and filled nullable operands");
        Check(filled != empty, "Filled and empty nullable operands");
        Equal(false, filled == empty, "Filled and empty nullable operands");
        Check(filled == secondFilled, "Filled nullable equal operands");
        Equal(false, filled != secondFilled, "Filled nullable equal operands");
        Check(!same.Equals((object)empty!), "Empty nullable boxes to null");
        Check(same.Equals((object)filled), "Filled nullable boxes to the value");
        object boxed = same;
        PageRange unboxed = (PageRange)boxed;
        unboxed.PageFrom = 99;
        CheckBounds((PageRange)boxed, 7, 11);
        CheckBounds(unboxed, 99, 11);
    }

    /// <summary>Checks invariant endpoint formatting and resource templates selected by UI culture.</summary>
    [SuppressMessage(
        "Maintainability",
        "SST1523",
        Justification = "Preserves all canonical UI-culture vectors within one culture-restoring scope.")]
    public static void VerifyInvariantNumbersAndLocalizedTemplates()
    {
        const string invariantRangeText = "-2147483648-2147483647";
        const string englishCulture = "en-US";
        const string czechCulture = "cs-CZ";
        CultureInfo previousCulture = CultureInfo.CurrentCulture;
        CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            var customCulture = (CultureInfo)CultureInfo.GetCultureInfo("ar-SA").Clone();
            customCulture.NumberFormat.NegativeSign = "NEG";
            customCulture.NumberFormat.PositiveSign = "POS";
            CultureInfo.CurrentCulture = customCulture;
            var templates = new (string Culture, string Text)[]
            {
                (string.Empty, invariantRangeText),
                (englishCulture, invariantRangeText),
                ("cs", "-2147483648–2147483647"),
                (czechCulture, "-2147483648–2147483647"),
                ("de", invariantRangeText),
                ("es", invariantRangeText),
                ("fr", invariantRangeText),
                ("it", invariantRangeText),
                ("ja", invariantRangeText),
                ("ko", invariantRangeText),
                ("pl", invariantRangeText),
                ("pt-BR", invariantRangeText),
                ("ru", invariantRangeText),
                ("tr", invariantRangeText),
                ("zh-Hans", invariantRangeText),
                ("zh-Hant", invariantRangeText),
                ("zh-CN", invariantRangeText),
                ("zh-TW", invariantRangeText),
                ("ar-SA", invariantRangeText),
            };
            foreach (var test in templates)
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(test.Culture);
                Equal(test.Text, new PageRange(int.MinValue, int.MaxValue).ToString(), $"Localized template {test.Culture}");
                Equal("-2147483648", new PageRange(int.MinValue).ToString(), $"Invariant singleton {test.Culture}");
                Equal("2147483647", new PageRange(int.MaxValue).ToString(), $"Maximum singleton {test.Culture}");
                Equal("0", default(PageRange).ToString(), $"Default singleton {test.Culture}");
            }

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(englishCulture);
            Equal("9-3", new PageRange(9, 3).ToString(), "Reversed range retained");
            Equal("-2--9", new PageRange(-2, -9).ToString(), "Negative reversed range retained");
            Equal("0--1", new PageRange(0, -1).ToString(), "Zero and negative endpoint retained");
            Equal("-1", new PageRange(-1, -1).ToString(), "Equal negative endpoints use singleton");
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(czechCulture);
            Equal("1-2", new PageRange(1, 2).ToString(), "Formatting culture does not select the template");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(czechCulture);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(englishCulture);
            Equal("1–2", new PageRange(1, 2).ToString(), "UI culture selects the Czech en dash");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(englishCulture);
            Equal("1-2", new PageRange(1, 2).ToString(), "Resource selection follows subsequent UI culture changes");
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }

    /// <summary>Checks both stored page range endpoints against the supplied values.</summary>
    /// <param name="range">The range to inspect.</param>
    /// <param name="from">The expected first endpoint.</param>
    /// <param name="to">The expected last endpoint.</param>
    private static void CheckBounds(PageRange range, int from, int to)
    {
        Equal(from, range.PageFrom, "PageFrom");
        Equal(to, range.PageTo, "PageTo");
    }

    /// <summary>Checks values through their default equality comparer.</summary>
    /// <typeparam name="T">The type of the compared values.</typeparam>
    /// <param name="expected">The expected value.</param>
    /// <param name="actual">The observed value.</param>
    /// <param name="context">The assertion context to include in a failure.</param>
    /// <exception cref="InvalidOperationException">The values are unequal.</exception>
    private static void Equal<T>(T expected, T actual, string context)
    {
        if (EqualityComparer<T>.Default.Equals(expected, actual))
        {
            return;
        }

        throw new InvalidOperationException($"{context}: expected {expected}, actual {actual}");
    }

    /// <summary>Checks a public-contract condition.</summary>
    /// <param name="condition">The condition that must hold.</param>
    /// <param name="context">The assertion context to include in a failure.</param>
    /// <exception cref="InvalidOperationException">The condition is false.</exception>
    private static void Check(bool condition, string context)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(context);
    }
}

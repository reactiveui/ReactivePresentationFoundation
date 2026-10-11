// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 FamilyMap.cs and CompositeFontParser.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace System.Windows.Media;

#nullable disable

/// <summary>Maps Unicode ranges and a language to a target font family and scale.</summary>
[SuppressMessage("Design", "RCS1225", Justification = "The canonical WPF class supports public derivation.")]
public class FontFamilyMap
{
    /// <summary>The largest Unicode code point used by the canonical parser.</summary>
    internal const int LastUnicodeScalar = 0x10FFFF;

    /// <summary>The hexadecimal radix.</summary>
    private const int HexadecimalRadix = 16;

    /// <summary>The ASCII case folding mask.</summary>
    private const int LowercaseMask = 0x20;

    /// <summary>The first hexadecimal letter's value.</summary>
    private const int FirstHexadecimalLetterValue = 10;

    /// <summary>The maximum digit added by a wildcard.</summary>
    private const int WildcardDigit = 0x0F;

    /// <summary>The initial range list capacity retained from WPF.</summary>
    private const int InitialRangeCapacity = 3;

    /// <summary>The maximum positive font multiplier.</summary>
    private const double GreatestMultiplierOfEm = 100;

    /// <summary>The shared default range representation.</summary>
    private static readonly Range[] _defaultRanges = [new(0, LastUnicodeScalar)];

    /// <summary>The canonical internal default map.</summary>
    [SuppressMessage("Ordering", "SST1202", Justification = "Canonical initializer order lets Default share _defaultRanges without changing beforefieldinit metadata.")]
    internal static readonly FontFamilyMap Default = new(0, LastUnicodeScalar, null, null, 1);

    /// <summary>The current range representation.</summary>
    private Range[] _ranges;

    /// <summary>The language reference as assigned.</summary>
    private XmlLanguage _language;

    /// <summary>The multiplier in em units.</summary>
    private double _scaleInEm;

    /// <summary>The target family reference as assigned.</summary>
    private string _targetFamilyName;

    /// <summary>Initializes a new instance of the <see cref="FontFamilyMap"/> class.</summary>
    public FontFamilyMap()
        : this(0, LastUnicodeScalar, null, null, 1)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FontFamilyMap"/> class with a range.</summary>
    /// <param name="firstChar">The inclusive first character.</param>
    /// <param name="lastChar">The inclusive last character.</param>
    /// <param name="language">The language reference.</param>
    /// <param name="targetFamilyName">The target family reference.</param>
    /// <param name="scaleInEm">The initial multiplier.</param>
    internal FontFamilyMap(
        int firstChar,
        int lastChar,
        XmlLanguage language,
        string targetFamilyName,
        double scaleInEm)
    {
        if (firstChar == 0 && lastChar == LastUnicodeScalar)
        {
            _ranges = _defaultRanges;
        }
        else
        {
            _ranges = [new(firstChar, lastChar)];
        }

        _language = language;
        _scaleInEm = scaleInEm;
        _targetFamilyName = targetFamilyName;
    }

    /// <summary>Gets or sets the comma separated inclusive Unicode ranges.</summary>
    [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
    public string Unicode
    {
        get
        {
            var builder = new StringBuilder();
            for (var index = 0; index < _ranges.Length; ++index)
            {
                if (index != 0)
                {
                    _ = builder.Append(',');
                }

                _ = builder.AppendFormat(NumberFormatInfo.InvariantInfo, "{0:x4}-{1:x4}", _ranges[index].First, _ranges[index].Last);
            }

            return builder.ToString();
        }

        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _ranges = ParseUnicodeRanges(value);
        }
    }

    /// <summary>Gets or sets the target font family name.</summary>
    [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
    public string Target
    {
        get => GetTarget();
        set => SetTarget(value);
    }

    /// <summary>Gets or sets the positive font scaling factor relative to em.</summary>
    public double Scale
    {
        get => _scaleInEm;
        set
        {
            VerifyPositiveMultiplierOfEm(nameof(Scale), ref value);
            _scaleInEm = value;
        }
    }

    /// <summary>Gets or sets the language to which the map applies.</summary>
    public XmlLanguage Language
    {
        get => _language;
        set
        {
            // Both assignments are present upstream; evaluating Empty is observable.
            _language = value == XmlLanguage.Empty ? null : value;
            _language = value;
        }
    }

    /// <summary>Gets whether language, scaling and the range representation are default.</summary>
    [SuppressMessage("Maintainability", "SST1473", Justification = "The canonical WPF simple-map test compares the scale exactly to one.")]
    internal bool IsSimpleFamilyMap => _language is null && _scaleInEm == 1 && _ranges == _defaultRanges;

    /// <summary>Gets the canonical range representation.</summary>
    internal Range[] Ranges => _ranges;

    /// <summary>Reads hexadecimal digits and surrounding ASCII spaces using unchecked arithmetic.</summary>
    /// <param name="numString">The input text.</param>
    /// <param name="index">The current cursor.</param>
    /// <param name="number">The parsed signed integer.</param>
    /// <returns>Whether at least one digit was consumed.</returns>
    internal static bool ParseHexNumber(
        string numString,
        ref int index,
        out int number)
    {
        while (index < numString.Length && numString[index] == ' ')
        {
            ++index;
        }

        var startIndex = index;
        number = 0;
        while (index < numString.Length)
        {
            var digit = (int)numString[index];
            if (digit is >= '0' and <= '9')
            {
                number = unchecked((number * HexadecimalRadix) + (digit - '0'));
                ++index;
            }
            else
            {
                digit |= LowercaseMask;
                if (digit is >= 'a' and <= 'f')
                {
                    number = unchecked((number * HexadecimalRadix) + (digit - ('a' - FirstHexadecimalLetterValue)));
                    ++index;
                }
                else
                {
                    break;
                }
            }
        }

        var result = index > startIndex;
        while (index < numString.Length && numString[index] == ' ')
        {
            ++index;
        }

        return result;
    }

    /// <summary>Checks membership in any stored inclusive range.</summary>
    /// <param name="ch">The character code.</param>
    /// <returns>Whether a range contains the code.</returns>
    internal bool InRange(int ch)
    {
        for (var index = 0; index < _ranges.Length; ++index)
        {
            var range = _ranges[index];
            if (range.InRange(ch))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Throws the canonical localized range diagnostic.</summary>
    private static void ThrowInvalidUnicodeRange() => throw new FormatException(FontFamilyMapResources.CompositeFontInvalidUnicodeRange);

    /// <summary>Parses the canonical range grammar without normalizing its quirks.</summary>
    /// <param name="unicodeRanges">The input text.</param>
    /// <returns>The ranges in input order.</returns>
    private static Range[] ParseUnicodeRanges(string unicodeRanges)
    {
        var ranges = new List<Range>(InitialRangeCapacity);
        var index = 0;
        while (index < unicodeRanges.Length)
        {
            if (!ParseHexNumber(unicodeRanges, ref index, out var firstNum))
            {
                ThrowInvalidUnicodeRange();
            }

            var lastNum = ParseUnicodeRangeEnd(unicodeRanges, ref index, ref firstNum);

            if (firstNum > lastNum || lastNum > LastUnicodeScalar || (index < unicodeRanges.Length && unicodeRanges[index] != ','))
            {
                ThrowInvalidUnicodeRange();
            }

            ranges.Add(new(firstNum, lastNum));
            ++index;
        }

        return ranges.ToArray();
    }

    /// <summary>Reads a wildcard suffix or explicit last endpoint in canonical order.</summary>
    /// <param name="unicodeRanges">The input text.</param>
    /// <param name="index">The current cursor.</param>
    /// <param name="firstNum">The first endpoint, expanded by any wildcard suffix.</param>
    /// <returns>The inclusive last endpoint.</returns>
    private static int ParseUnicodeRangeEnd(string unicodeRanges, ref int index, ref int firstNum)
    {
        var lastNum = firstNum;
        if (index >= unicodeRanges.Length)
        {
            return lastNum;
        }

        if (unicodeRanges[index] == '?')
        {
            do
            {
                firstNum = unchecked(firstNum * HexadecimalRadix);
                lastNum = unchecked((lastNum * HexadecimalRadix) + WildcardDigit);
                ++index;
            }
            while (index < unicodeRanges.Length && unicodeRanges[index] == '?' && lastNum <= LastUnicodeScalar);
        }
        else if (unicodeRanges[index] == '-')
        {
            ++index;
            if (!ParseHexNumber(unicodeRanges, ref index, out lastNum))
            {
                ThrowInvalidUnicodeRange();
            }
        }

        return lastNum;
    }

    /// <summary>Validates and clamps the genuine positive multiplier in canonical order.</summary>
    /// <param name="propertyName">The property used in diagnostics.</param>
    /// <param name="value">The multiplier to validate.</param>
    private static void VerifyPositiveMultiplierOfEm(
        string propertyName,
        ref double value)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException(FontFamilyMapResources.Format(FontFamilyMapResources.PropertyValueCannotBeNaN, propertyName));
        }

        if (value > GreatestMultiplierOfEm)
        {
            value = GreatestMultiplierOfEm;
        }
        else if (value <= 0)
        {
            throw new ArgumentException(FontFamilyMapResources.Format(FontFamilyMapResources.PropertyMustBeGreaterThanZero, propertyName));
        }
    }

    /// <summary>Reads the target reference through an explicit metadata preserving accessor.</summary>
    /// <returns>The stored target reference.</returns>
    private string GetTarget() => _targetFamilyName;

    /// <summary>Stores the target reference without font resolution or validation.</summary>
    /// <param name="value">The new target reference.</param>
    private void SetTarget(string value) => _targetFamilyName = value;

    /// <summary>Represents an inclusive range using the canonical unsigned delta arithmetic.</summary>
    [SuppressMessage("Performance", "PSH1411", Justification = "Preserves the canonical extensible internal range declaration.")]
    [SuppressMessage("Design", "RCS1225", Justification = "Preserves the canonical extensible internal range declaration.")]
    internal class Range
    {
        /// <summary>The first signed endpoint.</summary>
        private readonly int _first;

        /// <summary>The unsigned endpoint difference.</summary>
        private readonly uint _delta;

        /// <summary>Initializes a new instance of the <see cref="Range"/> class.</summary>
        /// <param name="first">The first endpoint.</param>
        /// <param name="last">The last endpoint.</param>
        internal Range(
            int first,
            int last)
        {
            _first = first;
            _delta = unchecked((uint)(last - _first));
        }

        /// <summary>Gets the first endpoint.</summary>
        internal int First => _first;

        /// <summary>Gets the last endpoint.</summary>
        internal int Last => unchecked(_first + (int)_delta);

        /// <summary>Gets the unsigned endpoint difference.</summary>
        internal uint Delta => _delta;

        /// <summary>Checks the canonical unsigned difference against the stored delta.</summary>
        /// <param name="ch">The code to check.</param>
        /// <returns>Whether the code lies in the inclusive interval.</returns>
        internal bool InRange(int ch) => unchecked((uint)(ch - _first)) <= _delta;
    }
}

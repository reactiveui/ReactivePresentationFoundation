// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 CharacterMetrics.cs and CompositeFontParser.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace System.Windows.Media;

#nullable disable

/// <summary>Provides metrics used to lay out a character in a device font.</summary>
[SuppressMessage("Design", "RCS1225", Justification = "The canonical WPF class supports public derivation.")]
public class CharacterMetrics
{
    /// <summary>The number of fields accepted by the canonical comma-separated representation.</summary>
    private const int NumFields = (int)FieldIndex.BottomSideBearing + 1;

    /// <summary>The number of fields that must contain a value.</summary>
    private const int NumRequiredFields = (int)FieldIndex.BlackBoxHeight + 1;

    /// <summary>The canonical multiplicative factor used to accumulate the hash.</summary>
    private const int HashMultiplier = 101;

    /// <summary>The canonical LineServices conversion from real units to ideal units.</summary>
    private const double DefaultRealToIdeal = 28_800.0 / 96;

    /// <summary>The largest absolute multiplier accepted by CompositeFontParser.</summary>
    private const double GreatestMultiplierOfEm = 100;

    /// <summary>Stores the character black box width.</summary>
    private double _blackBoxWidth;

    /// <summary>Stores the character black box height.</summary>
    private double _blackBoxHeight;

    /// <summary>Stores the baseline offset from the black box bottom.</summary>
    private double _baseline;

    /// <summary>Stores the white space to the left of the black box.</summary>
    private double _leftSideBearing;

    /// <summary>Stores the white space to the right of the black box.</summary>
    private double _rightSideBearing;

    /// <summary>Stores the white space above the black box.</summary>
    private double _topSideBearing;

    /// <summary>Stores the white space below the black box.</summary>
    private double _bottomSideBearing;

    /// <summary>Initializes a new instance of the <see cref="CharacterMetrics"/> class with default values.</summary>
    public CharacterMetrics()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CharacterMetrics"/> class with the specified metrics.</summary>
    /// <param name="metrics">The comma-separated metric values.</param>
    public CharacterMetrics(string metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        Metrics = metrics;
    }

    /// <summary>Identifies the canonical positions in the metrics representation.</summary>
    private enum FieldIndex
    {
        /// <summary>The required black box width.</summary>
        BlackBoxWidth,

        /// <summary>The required black box height.</summary>
        BlackBoxHeight,

        /// <summary>The optional baseline offset.</summary>
        Baseline,

        /// <summary>The optional left side bearing.</summary>
        LeftSideBearing,

        /// <summary>The optional right side bearing.</summary>
        RightSideBearing,

        /// <summary>The optional top side bearing.</summary>
        TopSideBearing,

        /// <summary>The optional bottom side bearing.</summary>
        BottomSideBearing,
    }

    /// <summary>
    /// Gets or sets the comma-separated width, height, baseline and left, right, top and bottom side bearings.
    /// Width and height are required; omitted optional fields default to zero.
    /// </summary>
    public string Metrics
    {
        get
        {
            var builder = new StringBuilder();
            _ = builder.Append(_blackBoxWidth.ToString(CultureInfo.InvariantCulture))
                .Append(',')
                .Append(_blackBoxHeight.ToString(CultureInfo.InvariantCulture));
            var lastIndex = (int)FieldIndex.BlackBoxHeight;
            AppendField(_baseline, FieldIndex.Baseline, ref lastIndex, builder);
            AppendField(_leftSideBearing, FieldIndex.LeftSideBearing, ref lastIndex, builder);
            AppendField(_rightSideBearing, FieldIndex.RightSideBearing, ref lastIndex, builder);
            AppendField(_topSideBearing, FieldIndex.TopSideBearing, ref lastIndex, builder);
            AppendField(_bottomSideBearing, FieldIndex.BottomSideBearing, ref lastIndex, builder);
            return builder.ToString();
        }

        set
        {
            var metrics = ParseMetrics(value);
            ValidateMetrics(metrics);
            _blackBoxWidth = metrics[(int)FieldIndex.BlackBoxWidth];
            _blackBoxHeight = metrics[(int)FieldIndex.BlackBoxHeight];
            _baseline = metrics[(int)FieldIndex.Baseline];
            _leftSideBearing = metrics[(int)FieldIndex.LeftSideBearing];
            _rightSideBearing = metrics[(int)FieldIndex.RightSideBearing];
            _topSideBearing = metrics[(int)FieldIndex.TopSideBearing];
            _bottomSideBearing = metrics[(int)FieldIndex.BottomSideBearing];
        }
    }

    /// <summary>Gets the width of the black box for the character.</summary>
    public double BlackBoxWidth => _blackBoxWidth;

    /// <summary>Gets the height of the black box for the character.</summary>
    public double BlackBoxHeight => _blackBoxHeight;

    /// <summary>Gets the vertical offset from the bottom of the black box to the baseline.</summary>
    public double Baseline => _baseline;

    /// <summary>Gets the recommended white space to the left of the black box.</summary>
    public double LeftSideBearing => _leftSideBearing;

    /// <summary>Gets the recommended white space to the right of the black box.</summary>
    public double RightSideBearing => _rightSideBearing;

    /// <summary>Gets the recommended white space above the black box.</summary>
    public double TopSideBearing => _topSideBearing;

    /// <summary>Gets the recommended white space below the black box.</summary>
    public double BottomSideBearing => _bottomSideBearing;

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1473", Justification = "Canonical WPF equality compares the six non-baseline values exactly.")]
    public override bool Equals(object obj) =>
        obj is CharacterMetrics other &&
        other._blackBoxWidth == _blackBoxWidth &&
        other._blackBoxHeight == _blackBoxHeight &&
        other._leftSideBearing == _leftSideBearing &&
        other._rightSideBearing == _rightSideBearing &&
        other._topSideBearing == _topSideBearing &&
        other._bottomSideBearing == _bottomSideBearing;

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1482", Justification = "Preserves the canonical mutable hash, which includes baseline even though equality omits it.")]
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = (int)(_blackBoxWidth * DefaultRealToIdeal);
            hash = (hash * HashMultiplier) + (int)(_blackBoxHeight * DefaultRealToIdeal);
            hash = (hash * HashMultiplier) + (int)(_baseline * DefaultRealToIdeal);
            hash = (hash * HashMultiplier) + (int)(_leftSideBearing * DefaultRealToIdeal);
            hash = (hash * HashMultiplier) + (int)(_rightSideBearing * DefaultRealToIdeal);
            hash = (hash * HashMultiplier) + (int)(_topSideBearing * DefaultRealToIdeal);
            hash = (hash * HashMultiplier) + (int)(_bottomSideBearing * DefaultRealToIdeal);
            return hash;
        }
    }

    /// <summary>Appends a nonzero optional field and its preceding separators.</summary>
    /// <param name="value">The field value.</param>
    /// <param name="fieldIndex">The field position.</param>
    /// <param name="lastIndex">The last position already written.</param>
    /// <param name="builder">The destination builder.</param>
    private static void AppendField(double value, FieldIndex fieldIndex, ref int lastIndex, StringBuilder builder)
    {
        if (value == 0)
        {
            return;
        }

        _ = builder.Append(',', (int)fieldIndex - lastIndex);
        lastIndex = (int)fieldIndex;
        _ = builder.Append(value.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Parses all fields without modifying the current metrics.</summary>
    /// <param name="text">The comma-separated representation.</param>
    /// <returns>The seven parsed values, with zero for omitted optional fields.</returns>
    private static double[] ParseMetrics(string text)
    {
        var metrics = new double[NumFields];
        var position = 0;
        var fieldIndex = 0;
        while (true)
        {
            var start = FindFieldStart(text, position);
            var separator = FindSeparator(text, start);
            var end = FindFieldEnd(text, start, separator);
            metrics[fieldIndex] = ParseField(text, start, end, fieldIndex);
            ++fieldIndex;
            if (separator >= text.Length)
            {
                if (fieldIndex < NumRequiredFields)
                {
                    throw new ArgumentException(CharacterMetricsResources.CharacterMetrics_MissingRequiredField);
                }

                break;
            }

            if (fieldIndex == NumFields)
            {
                throw new ArgumentException(CharacterMetricsResources.CharacterMetrics_TooManyFields);
            }

            position = separator + 1;
        }

        return metrics;
    }

    /// <summary>Skips only the ASCII spaces accepted before a field by the canonical parser.</summary>
    /// <param name="text">The representation being parsed.</param>
    /// <param name="position">The first position to inspect.</param>
    /// <returns>The first non-space position, or the string length.</returns>
    private static int FindFieldStart(string text, int position)
    {
        while (position < text.Length && text[position] == ' ')
        {
            ++position;
        }

        return position;
    }

    /// <summary>Finds the next comma or end of the representation.</summary>
    /// <param name="text">The representation being parsed.</param>
    /// <param name="position">The first position to inspect.</param>
    /// <returns>The separator position, or the string length.</returns>
    private static int FindSeparator(string text, int position)
    {
        while (position < text.Length && text[position] != ',')
        {
            ++position;
        }

        return position;
    }

    /// <summary>Removes only trailing ASCII spaces from a field.</summary>
    /// <param name="text">The representation being parsed.</param>
    /// <param name="start">The field start.</param>
    /// <param name="end">The position immediately after the field.</param>
    /// <returns>The position immediately after its final non-space character.</returns>
    private static int FindFieldEnd(string text, int start, int end)
    {
        while (end > start && text[end - 1] == ' ')
        {
            --end;
        }

        return end;
    }

    /// <summary>Parses one nonempty field or supplies an optional zero value.</summary>
    /// <param name="text">The representation being parsed.</param>
    /// <param name="start">The field start after leading spaces.</param>
    /// <param name="end">The field end before trailing spaces.</param>
    /// <param name="fieldIndex">The field position.</param>
    /// <returns>The parsed value.</returns>
    private static double ParseField(string text, int start, int end, int fieldIndex)
    {
        if (end <= start)
        {
            if (fieldIndex < NumRequiredFields)
            {
                throw new ArgumentException(CharacterMetricsResources.CharacterMetrics_MissingRequiredField);
            }

            return 0;
        }

        var field = text.AsSpan(start, end - start);
        if (!double.TryParse(field, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
        {
            throw new ArgumentException(CharacterMetricsResources.Format(CharacterMetricsResources.CannotConvertStringToType, field.ToString(), "double"));
        }

        return value;
    }

    /// <summary>Validates and clamps every value before any instance state changes.</summary>
    /// <param name="metrics">The proposed values, which may be clamped in place.</param>
    private static void ValidateMetrics(double[] metrics)
    {
        VerifyNonNegativeMultiplierOfEm(nameof(BlackBoxWidth), ref metrics[(int)FieldIndex.BlackBoxWidth]);
        VerifyNonNegativeMultiplierOfEm(nameof(BlackBoxHeight), ref metrics[(int)FieldIndex.BlackBoxHeight]);
        VerifyMultiplierOfEm(nameof(Baseline), ref metrics[(int)FieldIndex.Baseline]);
        VerifyMultiplierOfEm(nameof(LeftSideBearing), ref metrics[(int)FieldIndex.LeftSideBearing]);
        VerifyMultiplierOfEm(nameof(RightSideBearing), ref metrics[(int)FieldIndex.RightSideBearing]);
        VerifyMultiplierOfEm(nameof(TopSideBearing), ref metrics[(int)FieldIndex.TopSideBearing]);
        VerifyMultiplierOfEm(nameof(BottomSideBearing), ref metrics[(int)FieldIndex.BottomSideBearing]);
        var horizontalAdvance = metrics[(int)FieldIndex.BlackBoxWidth] + metrics[(int)FieldIndex.LeftSideBearing] + metrics[(int)FieldIndex.RightSideBearing];
        if (horizontalAdvance < 0)
        {
            throw new ArgumentException(CharacterMetricsResources.CharacterMetrics_NegativeHorizontalAdvance);
        }

        var verticalAdvance = metrics[(int)FieldIndex.BlackBoxHeight] + metrics[(int)FieldIndex.TopSideBearing] + metrics[(int)FieldIndex.BottomSideBearing];
        if (!(verticalAdvance < 0))
        {
            return;
        }

        throw new ArgumentException(CharacterMetricsResources.CharacterMetrics_NegativeVerticalAdvance);
    }

    /// <summary>Applies the reachable canonical signed em-multiplier validation.</summary>
    /// <param name="propertyName">The property named in a diagnostic.</param>
    /// <param name="value">The proposed value, which may be clamped in place.</param>
    private static void VerifyMultiplierOfEm(string propertyName, ref double value)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException(CharacterMetricsResources.Format(CharacterMetricsResources.PropertyValueCannotBeNaN, propertyName));
        }

        if (value > GreatestMultiplierOfEm)
        {
            value = GreatestMultiplierOfEm;
        }
        else if (value < -GreatestMultiplierOfEm)
        {
            value = -GreatestMultiplierOfEm;
        }
    }

    /// <summary>Applies the reachable canonical nonnegative em-multiplier validation.</summary>
    /// <param name="propertyName">The property named in a diagnostic.</param>
    /// <param name="value">The proposed value, which may be clamped in place.</param>
    private static void VerifyNonNegativeMultiplierOfEm(string propertyName, ref double value)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException(CharacterMetricsResources.Format(CharacterMetricsResources.PropertyValueCannotBeNaN, propertyName));
        }

        if (value > GreatestMultiplierOfEm)
        {
            value = GreatestMultiplierOfEm;
        }
        else if (value < 0)
        {
            throw new ArgumentException(CharacterMetricsResources.Format(CharacterMetricsResources.PropertyCannotBeNegative, propertyName));
        }
    }
}

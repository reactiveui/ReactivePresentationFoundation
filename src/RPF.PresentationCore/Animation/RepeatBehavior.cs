// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace System.Windows.Media.Animation;

#nullable disable

/// <summary>Describes repetitions by count, elapsed duration, or an infinite interval.</summary>
[TypeConverter(typeof(RepeatBehaviorConverter))]
[SuppressMessage("Design", "CA1066", Justification = "Canonical WPF implements IFormattable and exposes typed Equals without IEquatable.")]
public readonly struct RepeatBehavior : IFormattable
{
    /// <summary>Stores the finite iteration count.</summary>
    private readonly double _iterationCount;

    /// <summary>Stores the finite repeat interval.</summary>
    private readonly TimeSpan _repeatDuration;

    /// <summary>Stores the repetition mode.</summary>
    private readonly RepeatBehaviorType _type;

    /// <summary>Initializes a new instance of the <see cref="RepeatBehavior"/> struct.</summary>
    /// <param name="count">The nonnegative finite iteration count.</param>
    [SuppressMessage("Performance", "PSH1223", Justification = "Preserves canonical resource formatting with the current culture and its custom formatter callbacks.")]
    public RepeatBehavior(double count)
    {
        if (!double.IsFinite(count) || count < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(count),
                string.Format(
                    CultureInfo.CurrentCulture,
                    "'{0}' is not a valid IterationCount value for a RepeatBehavior structure. " +
                    "An IterationCount value must represent a number that is greater than or equal to zero but not infinite.",
                    count));
        }

        _repeatDuration = TimeSpan.Zero;
        _iterationCount = count;
        _type = RepeatBehaviorType.IterationCount;
    }

    /// <summary>Initializes a new instance of the <see cref="RepeatBehavior"/> struct.</summary>
    /// <param name="duration">The nonnegative total active duration.</param>
    [SuppressMessage("Performance", "PSH1223", Justification = "Preserves canonical resource formatting with the current culture and its custom formatter callbacks.")]
    public RepeatBehavior(TimeSpan duration)
    {
        if (duration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(duration),
                string.Format(
                    CultureInfo.CurrentCulture,
                    "'{0}' is not a valid RepeatDuration value for a RepeatBehavior structure. A RepeatDuration value must be a TimeSpan value greater than or equal to zero ticks.",
                    duration));
        }

        _iterationCount = 0;
        _repeatDuration = duration;
        _type = RepeatBehaviorType.RepeatDuration;
    }

    /// <summary>Initializes a new instance of the <see cref="RepeatBehavior"/> struct.</summary>
    /// <param name="behaviorType">The infinite repetition mode.</param>
    private RepeatBehavior(RepeatBehaviorType behaviorType) => _type = behaviorType;

    /// <summary>Identifies the repetition mode.</summary>
    private enum RepeatBehaviorType
    {
        /// <summary>A finite iteration count.</summary>
        IterationCount,
        /// <summary>A finite repeat interval.</summary>
        RepeatDuration,
        /// <summary>An infinite interval.</summary>
        Forever,
    }

    /// <summary>Gets an unbounded repetition interval.</summary>
    public static RepeatBehavior Forever => new(RepeatBehaviorType.Forever);

    /// <summary>Gets whether a repetition count is available.</summary>
    public bool HasCount => _type == RepeatBehaviorType.IterationCount;

    /// <summary>Gets whether a repetition duration is available.</summary>
    public bool HasDuration => _type == RepeatBehaviorType.RepeatDuration;

    /// <summary>Gets the finite iteration count.</summary>
    [SuppressMessage("Performance", "PSH1223", Justification = "Preserves canonical resource formatting with the current culture and its custom formatter callbacks.")]
    public double Count => HasCount ? _iterationCount : throw new InvalidOperationException(
        string.Format(CultureInfo.CurrentCulture, "'{0}' RepeatBehavior does not represent an iteration count and does not have an IterationCount value.", this));

    /// <summary>Gets the finite repeat interval.</summary>
    [SuppressMessage("Performance", "PSH1223", Justification = "Preserves canonical resource formatting with the current culture and its custom formatter callbacks.")]
    public TimeSpan Duration => HasDuration ? _repeatDuration : throw new InvalidOperationException(
        string.Format(CultureInfo.CurrentCulture, "'{0}' RepeatBehavior does not represent a repeat duration and does not have a RepeatDuration value.", this));

    /// <summary>Compares two repeat behaviors.</summary>
    /// <param name="repeatBehavior1">The first repeat behavior.</param>
    /// <param name="repeatBehavior2">The second repeat behavior.</param>
    /// <returns>Whether the values differ.</returns>
    public static bool operator !=(RepeatBehavior repeatBehavior1, RepeatBehavior repeatBehavior2) => !repeatBehavior1.Equals(repeatBehavior2);

    /// <summary>Compares two repeat behaviors.</summary>
    /// <param name="repeatBehavior1">The first repeat behavior.</param>
    /// <param name="repeatBehavior2">The second repeat behavior.</param>
    /// <returns>Whether the values match.</returns>
    public static bool operator ==(RepeatBehavior repeatBehavior1, RepeatBehavior repeatBehavior2) => repeatBehavior1.Equals(repeatBehavior2);

    /// <summary>Compares two repeat behaviors.</summary>
    /// <param name="repeatBehavior1">The first repeat behavior.</param>
    /// <param name="repeatBehavior2">The second repeat behavior.</param>
    /// <returns>Whether the values match.</returns>
    public static bool Equals(RepeatBehavior repeatBehavior1, RepeatBehavior repeatBehavior2) => repeatBehavior1.Equals(repeatBehavior2);

    /// <summary>Compares repetition mode and value.</summary>
    /// <param name="repeatBehavior">The other repetition.</param>
    /// <returns>Whether the values match.</returns>
    [SuppressMessage("Style", "SST1473", Justification = "Canonical WPF compares iteration counts exactly, including signed zero.")]
    public bool Equals(RepeatBehavior repeatBehavior)
    {
        if (_type != repeatBehavior._type)
        {
            return false;
        }

        return _type switch
        {
            RepeatBehaviorType.Forever => true,
            RepeatBehaviorType.IterationCount => _iterationCount == repeatBehavior._iterationCount,
            RepeatBehaviorType.RepeatDuration => _repeatDuration == repeatBehavior._repeatDuration,
            _ => false,
        };
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Canonical WPF names this argument value.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Canonical WPF names this argument value.")]
    public override bool Equals(object value) => value is RepeatBehavior other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => _type switch
    {
        RepeatBehaviorType.IterationCount => _iterationCount.GetHashCode(),
        RepeatBehaviorType.RepeatDuration => _repeatDuration.GetHashCode(),
        RepeatBehaviorType.Forever => int.MaxValue - 42,
        _ => base.GetHashCode(),
    };

    /// <inheritdoc/>
    public override string ToString() => InternalToString(null, null);

    /// <summary>Formats a repetition count, duration, or Forever.</summary>
    /// <param name="formatProvider">The formatting provider.</param>
    /// <returns>The formatted repetition.</returns>
    public string ToString(IFormatProvider formatProvider) => InternalToString(null, formatProvider);

    /// <inheritdoc/>
    string IFormattable.ToString(string format, IFormatProvider formatProvider) => InternalToString(format, formatProvider);

    /// <summary>Formats this value using the canonical composite count format.</summary>
    /// <param name="format">The count format.</param>
    /// <param name="formatProvider">The formatting provider.</param>
    /// <returns>The formatted repetition.</returns>
    internal string InternalToString(string format, IFormatProvider formatProvider) =>
        _type switch
        {
            RepeatBehaviorType.Forever => "Forever",
            RepeatBehaviorType.IterationCount => new StringBuilder().AppendFormat(formatProvider, $"{{0:{format}}}x", _iterationCount).ToString(),
            RepeatBehaviorType.RepeatDuration => _repeatDuration.ToString(),
            _ => null,
        };
}

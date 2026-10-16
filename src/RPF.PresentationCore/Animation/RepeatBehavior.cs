// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media.Animation;

/// <summary>Describes repetitions by count, elapsed duration, or an infinite interval.</summary>
[SuppressMessage(
    "Design",
    "CA1066",
    Justification = "Verified WPF RepeatBehavior metadata declares only IFormattable; adding IEquatable would change the reference contract, while its public typed Equals method is retained.")]
public readonly struct RepeatBehavior : IFormattable
{
    /// <summary>Identifies an infinite repetition interval.</summary>
    private const byte ForeverKind = 2;

    /// <summary>Stores count, duration, or infinite repetition mode.</summary>
    private readonly byte _kind;

    /// <summary>Stores the finite repetition count.</summary>
    private readonly double _count;

    /// <summary>Stores the finite repetition interval.</summary>
    private readonly TimeSpan _duration;

    /// <summary>Initializes a new instance of the <see cref="RepeatBehavior"/> struct.</summary>
    /// <param name="count">The nonnegative finite count.</param>
    public RepeatBehavior(double count)
    {
        if (!double.IsFinite(count) || count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        _kind = 0;
        _count = count;
        _duration = default;
    }

    /// <summary>Initializes a new instance of the <see cref="RepeatBehavior"/> struct.</summary>
    /// <param name="duration">The nonnegative total active duration.</param>
    public RepeatBehavior(TimeSpan duration)
    {
        if (duration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        _kind = 1;
        _duration = duration;
        _count = 0;
    }

    /// <summary>Initializes a new instance of the <see cref="RepeatBehavior"/> struct.</summary>
    /// <param name="kind">The kind value.</param>
    private RepeatBehavior(byte kind)
    {
        _kind = kind;
        _duration = default;
        _count = 0;
    }

    /// <summary>Gets an unbounded repetition interval.</summary>
    public static RepeatBehavior Forever => new(ForeverKind);

    /// <summary>Gets whether a repetition count is available.</summary>
    public bool HasCount => _kind == 0;

    /// <summary>Gets whether a repetition duration is available.</summary>
    public bool HasDuration => _kind == 1;

    /// <summary>Gets the finite repetition count.</summary>
    public double Count => HasCount ? _count : throw new InvalidOperationException("The repeat behavior does not specify a count.");

    /// <summary>Gets the finite repetition duration.</summary>
    public TimeSpan Duration => HasDuration ? _duration : throw new InvalidOperationException("The repeat behavior does not specify a duration.");

    /// <summary>Compares two repeat behaviors.</summary>
    /// <param name="repeatBehavior1">The first repeat behavior.</param>
    /// <param name="repeatBehavior2">The second repeat behavior.</param>
    /// <returns>The comparison result.</returns>
    public static bool operator !=(RepeatBehavior repeatBehavior1, RepeatBehavior repeatBehavior2) => !repeatBehavior1.Equals(repeatBehavior2);

    /// <summary>Compares two repeat behaviors.</summary>
    /// <param name="repeatBehavior1">The first repeat behavior.</param>
    /// <param name="repeatBehavior2">The second repeat behavior.</param>
    /// <returns>The comparison result.</returns>
    public static bool operator ==(RepeatBehavior repeatBehavior1, RepeatBehavior repeatBehavior2) => repeatBehavior1.Equals(repeatBehavior2);

    /// <summary>Compares two repeat behaviors.</summary>
    /// <param name="repeatBehavior1">The first repeat behavior.</param>
    /// <param name="repeatBehavior2">The second repeat behavior.</param>
    /// <returns>Whether the repetition values match.</returns>
    public static bool Equals(RepeatBehavior repeatBehavior1, RepeatBehavior repeatBehavior2) => repeatBehavior1.Equals(repeatBehavior2);

    /// <summary>Compares repetition mode and value.</summary>
    /// <param name="repeatBehavior">The other repetition.</param>
    /// <returns>Whether the values match.</returns>
    public bool Equals(RepeatBehavior repeatBehavior) => _kind == repeatBehavior._kind && _count.CompareTo(repeatBehavior._count) == 0 && _duration == repeatBehavior._duration;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF names this argument value.")]
    [SuppressMessage("StyleSharp", "SST1318", Justification = "Canonical WPF metadata names this argument value.")]
    public override bool Equals(object? value) => value is RepeatBehavior other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_kind, _count, _duration);

    /// <inheritdoc/>
    public override string ToString() => Format(null, CultureInfo.CurrentCulture);

    /// <summary>Formats a repetition count, duration, or Forever.</summary>
    /// <param name="formatProvider">The culture.</param>
    /// <returns>The formatted value.</returns>
    public string ToString(IFormatProvider? formatProvider) => Format(null, formatProvider);

    /// <summary>Formats the repetition mode and its value.</summary>
    /// <param name="format">The requested numeric or duration format.</param>
    /// <param name="formatProvider">The formatting culture.</param>
    /// <returns>The formatted repetition.</returns>
    private string Format(string? format, IFormatProvider? formatProvider)
    {
        if (HasCount)
        {
            return $"{_count.ToString(format, formatProvider)}x";
        }

        return HasDuration ? _duration.ToString(format, formatProvider) : "Forever";
    }

    /// <inheritdoc/>
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => Format(format, formatProvider);
}

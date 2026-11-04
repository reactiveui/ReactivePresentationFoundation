// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

#nullable disable

namespace System.Windows;

/// <summary>Represents an automatically determined, finite, or unbounded duration.</summary>
[TypeConverter(typeof(DurationConverter))]
[SuppressMessage("Design", "CA1066", Justification = "Verified WPF Duration reference metadata declares no interfaces; its typed Equals method is preserved without adding IEquatable.")]
[SuppressMessage("StyleSharp", "SST2302", Justification = "Verified WPF Duration exposes relational operators and static Compare, with no IComparable interface or CompareTo member.")]
public readonly struct Duration
{
    /// <summary>The finite duration kind.</summary>
    private const byte FiniteKind = 1;

    /// <summary>The unbounded duration kind.</summary>
    private const byte ForeverKind = 2;

    /// <summary>The finite tick value; symbolic kinds use zero.</summary>
    private readonly TimeSpan _timeSpan;

    /// <summary>The automatic, finite or unbounded representation discriminator.</summary>
    private readonly byte _kind;

    /// <summary>Initializes a new instance of the <see cref="Duration"/> struct.</summary>
    /// <param name="timeSpan">The duration.</param>
    public Duration(TimeSpan timeSpan)
    {
        if (timeSpan < TimeSpan.Zero)
        {
            throw new ArgumentException("Property value must be greater than or equal to zero or indefinite.", nameof(timeSpan));
        }

        _timeSpan = timeSpan;
        _kind = FiniteKind;
    }

    /// <summary>Initializes a new instance of the <see cref="Duration"/> struct with a symbolic kind.</summary>
    /// <param name="kind">The representation discriminator.</param>
    private Duration(byte kind) => _kind = kind;

    /// <summary>Gets a duration determined by its owner.</summary>
    public static Duration Automatic => default;

    /// <summary>Gets an unbounded duration.</summary>
    public static Duration Forever => new(ForeverKind);

    /// <summary>Gets whether this value contains a finite time span.</summary>
    public bool HasTimeSpan => _kind == FiniteKind;

    /// <summary>Gets the finite time span.</summary>
    /// <exception cref="InvalidOperationException">This duration is automatic or unbounded.</exception>
    public TimeSpan TimeSpan => HasTimeSpan ? _timeSpan : throw new InvalidOperationException(
        $"Unable to return a TimeSpan property value for a Duration value of '{this}'. Check the HasTimeSpan property before requesting the TimeSpan property value from a Duration.");

    /// <summary>Adds two durations.</summary>
    /// <param name="t1">The first duration.</param>
    /// <param name="t2">The second duration.</param>
    /// <returns>The sum, or Automatic when either duration is Automatic.</returns>
    public static Duration operator +(Duration t1, Duration t2)
    {
        if (t1._kind == 0 || t2._kind == 0)
        {
            return Automatic;
        }

        return t1._kind == ForeverKind || t2._kind == ForeverKind ? Forever : new(t1._timeSpan + t2._timeSpan);
    }

    /// <summary>Subtracts two durations.</summary>
    /// <param name="t1">The initial duration.</param>
    /// <param name="t2">The amount to subtract.</param>
    /// <returns>The difference, or Automatic for an indeterminate result.</returns>
    public static Duration operator -(Duration t1, Duration t2)
    {
        if (t1._kind == 0 || t2._kind == 0 || t2._kind == ForeverKind)
        {
            return Automatic;
        }

        return t1._kind == ForeverKind ? Forever : new(t1._timeSpan - t2._timeSpan);
    }

    /// <summary>Returns the unchanged duration.</summary>
    /// <param name="duration">The duration.</param>
    /// <returns>The unchanged duration.</returns>
    public static Duration operator +(Duration duration) => duration;

    /// <summary>Converts a time span to a finite duration.</summary>
    /// <param name="timeSpan">A nonnegative time span.</param>
    /// <returns>The finite duration.</returns>
    [SuppressMessage("Usage", "CA2225", Justification = "The verified WPF surface uses the TimeSpan constructor and implicit conversion; an extra public named conversion changes that contract.")]
    public static implicit operator Duration(TimeSpan timeSpan) => new(timeSpan);

    /// <summary>Tests value equality.</summary>
    /// <param name="t1">The first value.</param>
    /// <param name="t2">The second value.</param>
    /// <returns>Whether both values are equal.</returns>
    public static bool operator ==(Duration t1, Duration t2) => t1.Equals(t2);

    /// <summary>Tests value inequality.</summary>
    /// <param name="t1">The first value.</param>
    /// <param name="t2">The second value.</param>
    /// <returns>Whether the values differ.</returns>
    public static bool operator !=(Duration t1, Duration t2) => !t1.Equals(t2);

    /// <summary>Tests whether two known durations are in ascending order.</summary>
    /// <param name="t1">The first value.</param>
    /// <param name="t2">The second value.</param>
    /// <returns>False when either value is Automatic; otherwise the comparison.</returns>
    public static bool operator <(Duration t1, Duration t2) => t1._kind != 0 && t2._kind != 0 && Compare(t1, t2) < 0;

    /// <summary>Tests whether two known durations are in descending order.</summary>
    /// <param name="t1">The first value.</param>
    /// <param name="t2">The second value.</param>
    /// <returns>False when either value is Automatic; otherwise the comparison.</returns>
    public static bool operator >(Duration t1, Duration t2) => t2 < t1;

    /// <summary>Tests equality or ascending order.</summary>
    /// <param name="t1">The first value.</param>
    /// <param name="t2">The second value.</param>
    /// <returns>Whether the values are equal or known and ordered.</returns>
    public static bool operator <=(Duration t1, Duration t2) => t1 == t2 || t1 < t2;

    /// <summary>Tests equality or descending order.</summary>
    /// <param name="t1">The first value.</param>
    /// <param name="t2">The second value.</param>
    /// <returns>Whether the values are equal or known and ordered.</returns>
    public static bool operator >=(Duration t1, Duration t2) => t1 == t2 || t1 > t2;

    /// <summary>Orders Automatic before finite durations and Forever after them.</summary>
    /// <param name="t1">The first value.</param>
    /// <param name="t2">The second value.</param>
    /// <returns>A negative, zero, or positive comparison result.</returns>
    public static int Compare(Duration t1, Duration t2) => t1._kind == t2._kind ? t1._timeSpan.CompareTo(t2._timeSpan) : Math.Sign(t1._kind.CompareTo(t2._kind));

    /// <summary>Tests duration equality.</summary>
    /// <param name="t1">The first value.</param>
    /// <param name="t2">The second value.</param>
    /// <returns>Whether the values are equal.</returns>
    public static bool Equals(Duration t1, Duration t2) => t1.Equals(t2);

    /// <summary>Returns the unchanged duration.</summary>
    /// <param name="duration">The duration.</param>
    /// <returns>The unchanged duration.</returns>
    public static Duration Plus(Duration duration) => duration;

    /// <summary>Adds a duration.</summary>
    /// <param name="duration">The duration to add.</param>
    /// <returns>The sum.</returns>
    public Duration Add(Duration duration) => this + duration;

    /// <summary>Subtracts a duration.</summary>
    /// <param name="duration">The duration to subtract.</param>
    /// <returns>The difference.</returns>
    public Duration Subtract(Duration duration) => this - duration;

    /// <summary>Tests the kind and finite time-span value.</summary>
    /// <param name="duration">The other duration.</param>
    /// <returns>Whether the duration values are equal.</returns>
    public bool Equals(Duration duration) => _kind == duration._kind && _timeSpan == duration._timeSpan;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF names this argument value.")]
    [SuppressMessage("StyleSharp", "SST1318", Justification = "Canonical WPF metadata names this argument value.")]
    public override bool Equals(object value) => value is Duration duration && Equals(duration);

    /// <inheritdoc/>
    public override int GetHashCode() => HasTimeSpan ? _timeSpan.GetHashCode() : _kind + 17;

    /// <inheritdoc/>
    public override string ToString()
    {
        if (HasTimeSpan)
        {
            return RPF.RuntimeTypeRegistry.GetConverterForInstance(_timeSpan).ConvertToString(_timeSpan);
        }

        return _kind == 0 ? "Automatic" : "Forever";
    }
}

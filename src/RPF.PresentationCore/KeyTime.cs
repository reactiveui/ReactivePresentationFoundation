// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media.Animation;

#nullable disable

/// <summary>Specifies when a key frame takes place within an animation.</summary>
[TypeConverter(typeof(KeyTimeConverter))]
[SuppressMessage(
    "Performance",
    "PSH1014",
    Justification = "Canonical WPF metadata declares a nonreadonly struct.")]
[SuppressMessage(
    "Style",
    "SST1460",
    Justification = "Preserves canonical nonreadonly member metadata without IsReadOnly attributes.")]
public struct KeyTime : IEquatable<KeyTime>
{
    /// <summary>Stores the boxed percent or elapsed interval, when present.</summary>
    private object _value;

    /// <summary>Stores how this key frame's time is specified.</summary>
    private KeyTimeType _type;

    /// <summary>Gets a key time that divides the available time equally.</summary>
    public static KeyTime Uniform => default;

    /// <summary>Gets a key time that maintains a constant pace between key frames.</summary>
    public static KeyTime Paced => new()
    {
        _type = KeyTimeType.Paced,
    };

    /// <summary>Gets the elapsed interval for a time span key time.</summary>
    /// <exception cref="InvalidOperationException">This key time does not specify a time span.</exception>
    public TimeSpan TimeSpan => _type == KeyTimeType.TimeSpan ? (TimeSpan)_value : throw new InvalidOperationException();

    /// <summary>Gets the fraction of the animation's duration for a percent key time.</summary>
    /// <exception cref="InvalidOperationException">This key time does not specify a percent.</exception>
    public double Percent => _type == KeyTimeType.Percent ? (double)_value : throw new InvalidOperationException();

    /// <summary>Gets how this key frame's time is specified.</summary>
    public KeyTimeType Type => _type;

    /// <summary>Compares two key times for equality.</summary>
    /// <param name="keyTime1">The first key time.</param>
    /// <param name="keyTime2">The second key time.</param>
    /// <returns>Whether the key times match.</returns>
    public static bool operator ==(
        KeyTime keyTime1,
        KeyTime keyTime2) => Equals(
            keyTime1,
            keyTime2);

    /// <summary>Compares two key times for inequality.</summary>
    /// <param name="keyTime1">The first key time.</param>
    /// <param name="keyTime2">The second key time.</param>
    /// <returns>Whether the key times differ.</returns>
    public static bool operator !=(
        KeyTime keyTime1,
        KeyTime keyTime2) => !Equals(
            keyTime1,
            keyTime2);

    /// <summary>Creates a key time from an elapsed interval.</summary>
    /// <param name="timeSpan">The nonnegative elapsed interval.</param>
    /// <returns>A key time containing the interval.</returns>
    public static implicit operator KeyTime(TimeSpan timeSpan) => FromTimeSpan(timeSpan);

    /// <summary>Creates a key time from a fraction of the animation's duration.</summary>
    /// <param name="percent">A fraction between zero and one.</param>
    /// <returns>A key time containing the fraction.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The fraction is below zero or above one.</exception>
    [SuppressMessage(
        "Performance",
        "PSH1223",
        Justification = "Preserves source-guided resource formatting with the current culture and custom formatter callbacks.")]
    [SuppressMessage(
        "Style",
        "SST2249",
        Justification = "Preserves the source-guided composite resource format and custom formatter callbacks.")]
    public static KeyTime FromPercent(double percent)
    {
        if (percent < 0.0 || percent > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(percent),
                string.Format(
                    CultureInfo.CurrentCulture,
                    "'{0}' is not a valid Percent value for a KeyTime. The Percent value must be a number from 0.0 to 1.0.",
                    percent));
        }

        return new()
        {
            _value = percent,
            _type = KeyTimeType.Percent,
        };
    }

    /// <summary>Creates a key time from an elapsed interval.</summary>
    /// <param name="timeSpan">The nonnegative elapsed interval.</param>
    /// <returns>A key time containing the interval.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The interval is negative.</exception>
    [SuppressMessage(
        "Performance",
        "PSH1223",
        Justification = "Preserves source-guided resource formatting with the current culture and custom formatter callbacks.")]
    [SuppressMessage(
        "Style",
        "SST2249",
        Justification = "Preserves the source-guided composite resource format and custom formatter callbacks.")]
    public static KeyTime FromTimeSpan(TimeSpan timeSpan)
    {
        if (timeSpan < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timeSpan),
                string.Format(
                    CultureInfo.CurrentCulture,
                    "Cannot create a KeyTime with the value '{0}' because it is less than zero.",
                    timeSpan));
        }

        return new()
        {
            _value = timeSpan,
            _type = KeyTimeType.TimeSpan,
        };
    }

    /// <summary>Compares the modes and payloads of two key times.</summary>
    /// <param name="keyTime1">The first key time.</param>
    /// <param name="keyTime2">The second key time.</param>
    /// <returns>Whether the key times match.</returns>
    [SuppressMessage(
        "Style",
        "SST1473",
        Justification = "Source-guided floating-point equality deliberately makes NaN key times nonreflexive.")]
    public static bool Equals(
        KeyTime keyTime1,
        KeyTime keyTime2)
    {
        if (keyTime1._type != keyTime2._type)
        {
            return false;
        }

        return keyTime1._type == KeyTimeType.Percent
            ? (double)keyTime1._value == (double)keyTime2._value
            : keyTime1._type != KeyTimeType.TimeSpan || (TimeSpan)keyTime1._value == (TimeSpan)keyTime2._value;
    }

    /// <summary>Compares this key time with another key time.</summary>
    /// <param name="value">The other key time.</param>
    /// <returns>Whether the key times match.</returns>
    [SuppressMessage(
        "Naming",
        "CA1725",
        Justification = "Canonical WPF metadata names this argument value.")]
    [SuppressMessage(
        "Naming",
        "SST1318",
        Justification = "Canonical WPF metadata names this argument value.")]
    public bool Equals(KeyTime value) => Equals(
        this,
        value);

    /// <inheritdoc/>
    [SuppressMessage(
        "Naming",
        "CA1725",
        Justification = "Canonical WPF metadata names this argument value.")]
    [SuppressMessage(
        "Naming",
        "SST1318",
        Justification = "Canonical WPF metadata names this argument value.")]
    public override bool Equals(object value) => value is KeyTime other && Equals(
        this,
        other);

    /// <inheritdoc/>
    [SuppressMessage(
        "Design",
        "SST1482",
        Justification = "The canonical nonreadonly struct exposes no mutators; hashing follows its source-guided boxed payload or byte tag.")]
    public override int GetHashCode() => _value is null ? _type.GetHashCode() : _value.GetHashCode();

    /// <inheritdoc/>
    public override string ToString() => new KeyTimeConverter().ConvertToString(this);
}

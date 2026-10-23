// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>An FFmpeg rational number (AVRational): a numerator and a denominator.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct AvRational
{
    /// <summary>Initializes a new instance of the <see cref="AvRational"/> struct.</summary>
    /// <param name="numerator">The numerator.</param>
    /// <param name="denominator">The denominator.</param>
    internal AvRational(int numerator, int denominator)
    {
        Numerator = numerator;
        Denominator = denominator;
    }

    /// <summary>Gets the numerator.</summary>
    internal int Numerator { get; }

    /// <summary>Gets the denominator.</summary>
    internal int Denominator { get; }

    /// <summary>Converts a timestamp in this time base to 100-nanosecond ticks.</summary>
    /// <param name="value">The timestamp.</param>
    /// <returns>The ticks, or null when the time base is invalid or the result overflows.</returns>
    internal long? ToTicks(long value)
    {
        if (Denominator <= 0)
        {
            return null;
        }

        var ticks = (Int128)value * Numerator * MediaTicks.PerSecond / Denominator;
        return ticks >= long.MinValue && ticks <= long.MaxValue ? (long)ticks : null;
    }
}

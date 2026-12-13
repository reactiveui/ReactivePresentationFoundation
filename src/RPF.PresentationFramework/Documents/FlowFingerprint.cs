// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows.Documents;

/// <summary>A 64 bit hash of a sequence of values, which tells whether what a page of a flow document shows changed; equal sequences give equal hashes within one process.</summary>
internal ref struct FlowFingerprint
{
    /// <summary>The number of steps a coordinate is divided into per pixel before it is compared, so that rounding noise of layouts that are shifted does not count as a change.</summary>
    private const double CoordinateSteps = 256;

    /// <summary>The prime that FNV-1a multiplies with.</summary>
    private const ulong Prime = 0x100000001B3;

    /// <summary>The offset basis of FNV-1a.</summary>
    private const ulong Basis = 0xCBF29CE484222325;

    /// <summary>The first multiplier of the finishing mix.</summary>
    private const ulong MixOne = 0xBF58476D1CE4E5B9;

    /// <summary>The second multiplier of the finishing mix.</summary>
    private const ulong MixTwo = 0x94D049BB133111EB;

    /// <summary>The shift of the first finishing step.</summary>
    private const int ShiftOne = 30;

    /// <summary>The shift of the second finishing step.</summary>
    private const int ShiftTwo = 27;

    /// <summary>The shift of the last finishing step.</summary>
    private const int ShiftThree = 31;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The state of the hash.</summary>
    private ulong _state;

    /// <summary>Gets the hash of the values added so far.</summary>
    internal readonly ulong Value => Finish(_state);

    /// <summary>Starts a new sequence.</summary>
    /// <returns>The empty sequence.</returns>
    internal static FlowFingerprint Start() => new() { _state = Basis };

    /// <summary>Spreads the bits of a value so that nearby values hash far apart.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The spread value.</returns>
    internal static ulong Finish(ulong value)
    {
        value = (value ^ (value >> ShiftOne)) * MixOne;
        value = (value ^ (value >> ShiftTwo)) * MixTwo;
        return value ^ (value >> ShiftThree);
    }

    /// <summary>Adds an integer.</summary>
    /// <param name="value">The value.</param>
    internal void Add(long value) => _state = Finish(_state ^ (ulong)value) * Prime;

    /// <summary>Adds a coordinate or size, rounded to a 256th of a pixel.</summary>
    /// <param name="value">The value.</param>
    internal void Add(double value) => Add(double.IsFinite(value) ? (long)Math.Round(value * CoordinateSteps) : BitConverter.DoubleToInt64Bits(value));

    /// <summary>Adds the characters of a text.</summary>
    /// <param name="text">The text, or null.</param>
    internal void Add(string? text)
    {
        if (text is null)
        {
            Add(-1L);
            return;
        }

        var state = _state;
        foreach (var character in text)
        {
            state = (state ^ character) * Prime;
        }

        _state = state;
        Add(text.Length);
    }

    /// <summary>Adds a brush: a solid brush by its color and opacity, any other brush by identity.</summary>
    /// <param name="brush">The brush, or null.</param>
    internal void Add(Brush? brush)
    {
        if (brush is null)
        {
            Add(0L);
            return;
        }

        if (brush is SolidColorBrush solid)
        {
            var color = solid.Color;
            Add(((((((long)color.A << ByteBits) | color.R) << ByteBits) | color.G) << ByteBits) | color.B);
            Add(solid.Opacity);
            return;
        }

        Add(RuntimeHelpers.GetHashCode(brush));
    }

    /// <summary>Adds the four sides of a thickness.</summary>
    /// <param name="thickness">The thickness.</param>
    internal void Add(Thickness thickness)
    {
        Add(thickness.Left);
        Add(thickness.Top);
        Add(thickness.Right);
        Add(thickness.Bottom);
    }
}

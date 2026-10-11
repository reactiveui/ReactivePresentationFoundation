// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A deterministic sequence of numbers for the tests that edit random documents; the same seed gives the same numbers on every platform.</summary>
/// <param name="seed">The seed.</param>
internal sealed class EditRandom(int seed)
{
    /// <summary>The factor of the linear congruential generator.</summary>
    private const uint Factor = 1_664_525;

    /// <summary>The increment of the linear congruential generator.</summary>
    private const uint Increment = 1_013_904_223;

    /// <summary>The number of low bits that are dropped, because they repeat with a short period.</summary>
    private const int DroppedBits = 8;

    /// <summary>The number of sides of a coin.</summary>
    private const int Sides = 2;

    /// <summary>The state of the generator.</summary>
    private uint _state = unchecked((uint)seed * Factor) + Increment;

    /// <summary>Gets the next number.</summary>
    /// <param name="max">The exclusive upper bound.</param>
    /// <returns>A number from zero up to but not including the bound.</returns>
    internal int Next(int max)
    {
        _state = unchecked((_state * Factor) + Increment);
        return (int)((_state >> DroppedBits) % (uint)max);
    }

    /// <summary>Gets the next number in a range.</summary>
    /// <param name="min">The inclusive lower bound.</param>
    /// <param name="max">The exclusive upper bound.</param>
    /// <returns>A number from the lower bound up to but not including the upper bound.</returns>
    internal int Next(int min, int max) => min + Next(max - min);

    /// <summary>Gets a decision that is true for one in a number of calls.</summary>
    /// <param name="denominator">The number of calls.</param>
    /// <returns>Whether the chance came up.</returns>
    internal bool Chance(int denominator) => Next(denominator) == 0;

    /// <summary>Gets a decision that is true for one in two calls.</summary>
    /// <returns>Whether the coin came up heads.</returns>
    internal bool Flip() => Chance(Sides);
}

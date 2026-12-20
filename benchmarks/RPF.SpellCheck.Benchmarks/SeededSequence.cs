// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.SpellCheck.Benchmarks;

/// <summary>A fixed sequence of numbers from a seed (xorshift), so that every run and runtime generates the same words.</summary>
internal sealed class SeededSequence
{
    /// <summary>The first shift of the step.</summary>
    private const int FirstShift = 13;

    /// <summary>The second shift of the step.</summary>
    private const int SecondShift = 17;

    /// <summary>The third shift of the step.</summary>
    private const int ThirdShift = 5;

    /// <summary>The state.</summary>
    private uint _state;

    /// <summary>Initializes a new instance of the <see cref="SeededSequence"/> class.</summary>
    /// <param name="seed">The seed; zero is replaced by one.</param>
    internal SeededSequence(uint seed) => _state = seed == 0 ? 1 : seed;

    /// <summary>Gets the next number below a bound.</summary>
    /// <param name="bound">The bound, above zero.</param>
    /// <returns>A number from zero to one below the bound.</returns>
    internal int Next(int bound)
    {
        _state ^= _state << FirstShift;
        _state ^= _state >> SecondShift;
        _state ^= _state << ThirdShift;
        return (int)(_state % (uint)bound);
    }

    /// <summary>Gets the next number in a range.</summary>
    /// <param name="lowest">The lowest number.</param>
    /// <param name="bound">The bound, above the lowest number.</param>
    /// <returns>A number from the lowest number to one below the bound.</returns>
    internal int Next(int lowest, int bound) => lowest + Next(bound - lowest);
}

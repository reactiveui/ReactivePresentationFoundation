// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Frozen baseline guidelines, shared by the lines drawn at the same baseline.</summary>
internal static class BaselineGuidelines
{
    /// <summary>The number of baselines whose guidelines are kept.</summary>
    private const int SlotCount = 8;

    /// <summary>The shift that keeps the top bits of a mixed baseline, one per slot index bit.</summary>
    private const int SlotShift = 61;

    /// <summary>The Fibonacci hashing multiplier, which spreads baselines that differ only in their high bits.</summary>
    private const ulong Mixer = 0x9E3779B97F4A7C15UL;

    /// <summary>The kept guidelines, in slots chosen by the baseline; a slot is replaced when another baseline needs it.</summary>
    private static readonly Entry?[] Slots = new Entry?[SlotCount];

    /// <summary>Gets frozen guidelines at a baseline.</summary>
    /// <param name="baselineY">The baseline.</param>
    /// <returns>The dynamic guideline pair at the baseline.</returns>
    /// <remarks>The guidelines are frozen, so the recordings that keep them and other threads can share them.</remarks>
    internal static GuidelineSet Get(double baselineY)
    {
        var bits = BitConverter.DoubleToInt64Bits(baselineY);
        ref var slot = ref Slots[(int)(unchecked((ulong)bits * Mixer) >> SlotShift)];
        if (Volatile.Read(ref slot) is { } kept && kept.BaselineBits == bits)
        {
            return kept.Guidelines;
        }

        var guidelines = new GuidelineSet(null, [baselineY, 0], true);
        guidelines.Freeze();
        Volatile.Write(ref slot, new(bits, guidelines));
        return guidelines;
    }

    /// <summary>Frozen guidelines and the baseline they were made for.</summary>
    /// <param name="BaselineBits">The bits of the baseline, which is matched exactly.</param>
    /// <param name="Guidelines">The frozen guidelines.</param>
    private sealed record Entry(long BaselineBits, GuidelineSet Guidelines);
}

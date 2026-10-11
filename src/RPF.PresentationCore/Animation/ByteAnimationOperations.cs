// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Preserves the WPF byte arithmetic and cast ordering shared by animations.</summary>
internal static class ByteAnimationOperations
{
    /// <summary>The displacement rounding offset applied before progress scaling.</summary>
    private const double Half = .5;

    /// <summary>Adds values with byte narrowing.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>The narrowed sum.</returns>
    internal static byte Add(byte left, byte right) => unchecked((byte)(left + right));

    /// <summary>Subtracts values with byte narrowing.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>The narrowed difference.</returns>
    internal static byte Subtract(byte left, byte right) => unchecked((byte)(left - right));

    /// <summary>Scales before narrowing the double product.</summary>
    /// <param name="value">The value.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The narrowed product.</returns>
    internal static byte Scale(byte value, double factor) => unchecked((byte)(value * factor));

    /// <summary>Applies the canonical byte displacement offset before multiplying by progress.</summary>
    /// <param name="from">The origin.</param>
    /// <param name="to">The destination.</param>
    /// <param name="progress">The interpolation progress.</param>
    /// <returns>The interpolated byte.</returns>
    internal static byte Interpolate(byte from, byte to, double progress) => unchecked((byte)(from + (int)((to - from + Half) * progress)));
}

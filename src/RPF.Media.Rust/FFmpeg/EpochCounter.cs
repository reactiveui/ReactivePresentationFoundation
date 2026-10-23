// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>A counter that interrupts blocking media work when it changes.</summary>
internal sealed class EpochCounter
{
    /// <summary>The current value.</summary>
    private long _value;

    /// <summary>Gets the current value.</summary>
    internal long Value => Volatile.Read(ref _value);

    /// <summary>Advances the counter, which interrupts work started under the old value.</summary>
    /// <returns>The value before the change.</returns>
    internal long Advance() => Interlocked.Increment(ref _value) - 1;
}

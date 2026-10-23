// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Engine;

/// <summary>A thread-safe count of bytes.</summary>
internal sealed class ByteCounter
{
    /// <summary>The count.</summary>
    private long _value;

    /// <summary>Gets the current count.</summary>
    internal long Value => Volatile.Read(ref _value);

    /// <summary>Changes the count.</summary>
    /// <param name="delta">The change, which may be negative.</param>
    internal void Add(long delta) => _ = Interlocked.Add(ref _value, delta);
}

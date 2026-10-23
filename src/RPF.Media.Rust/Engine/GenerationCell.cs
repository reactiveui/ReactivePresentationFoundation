// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Engine;

/// <summary>Holds a source generation that one thread writes and the worker thread reads.</summary>
internal sealed class GenerationCell
{
    /// <summary>The stored generation.</summary>
    private long _value;

    /// <summary>Reads the generation.</summary>
    /// <returns>The stored generation.</returns>
    internal ulong Read() => (ulong)Volatile.Read(ref _value);

    /// <summary>Stores a generation.</summary>
    /// <param name="generation">The new generation.</param>
    internal void Write(ulong generation) => Volatile.Write(ref _value, (long)generation);
}

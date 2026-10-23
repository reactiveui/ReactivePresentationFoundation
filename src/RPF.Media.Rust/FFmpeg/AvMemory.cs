// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>Reads and writes fields of FFmpeg structures at known byte offsets.</summary>
internal static unsafe class AvMemory
{
    /// <summary>Reads a 32-bit integer field.</summary>
    /// <param name="structure">The structure address.</param>
    /// <param name="offset">The field offset.</param>
    /// <returns>The value.</returns>
    internal static int ReadInt32(nint structure, int offset) => *(int*)(structure + offset);

    /// <summary>Reads a 64-bit integer field.</summary>
    /// <param name="structure">The structure address.</param>
    /// <param name="offset">The field offset.</param>
    /// <returns>The value.</returns>
    internal static long ReadInt64(nint structure, int offset) => *(long*)(structure + offset);

    /// <summary>Reads a pointer field.</summary>
    /// <param name="structure">The structure address.</param>
    /// <param name="offset">The field offset.</param>
    /// <returns>The value.</returns>
    internal static nint ReadPointer(nint structure, int offset) => *(nint*)(structure + offset);

    /// <summary>Reads an AVRational field.</summary>
    /// <param name="structure">The structure address.</param>
    /// <param name="offset">The field offset.</param>
    /// <returns>The value.</returns>
    internal static AvRational ReadRational(nint structure, int offset) => new(ReadInt32(structure, offset), ReadInt32(structure, offset + sizeof(int)));

    /// <summary>Writes a 32-bit integer field.</summary>
    /// <param name="structure">The structure address.</param>
    /// <param name="offset">The field offset.</param>
    /// <param name="value">The value.</param>
    internal static void WriteInt32(nint structure, int offset, int value) => *(int*)(structure + offset) = value;

    /// <summary>Writes a 64-bit integer field.</summary>
    /// <param name="structure">The structure address.</param>
    /// <param name="offset">The field offset.</param>
    /// <param name="value">The value.</param>
    internal static void WriteInt64(nint structure, int offset, long value) => *(long*)(structure + offset) = value;

    /// <summary>Writes a pointer field.</summary>
    /// <param name="structure">The structure address.</param>
    /// <param name="offset">The field offset.</param>
    /// <param name="value">The value.</param>
    internal static void WritePointer(nint structure, int offset, nint value) => *(nint*)(structure + offset) = value;
}

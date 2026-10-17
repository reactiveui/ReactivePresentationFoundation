// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.Diagnostics.CodeAnalysis;
using MS.Internal;

namespace System.Windows.Media.TextFormatting;

#nullable disable

/// <summary>Identifies a character buffer and an offset within it.</summary>
[SuppressMessage("Performance", "PSH1014", Justification = "Canonical WPF metadata declares a nonreadonly struct.")]
[SuppressMessage("Style", "SST1460", Justification = "Preserves canonical nonreadonly member metadata without IsReadOnly attributes.")]
public struct CharacterBufferReference : IEquatable<CharacterBufferReference>
{
    /// <summary>Stores the character buffer wrapper.</summary>
    private readonly CharacterBuffer _charBuffer;

    /// <summary>Stores the offset of the first character.</summary>
    private readonly int _offsetToFirstChar;

    /// <summary>Initializes a reference to a character array.</summary>
    /// <param name="characterArray">The character array.</param>
    /// <param name="offsetToFirstChar">The offset of the first character.</param>
    public CharacterBufferReference(char[] characterArray, int offsetToFirstChar)
        : this(new CharArrayCharacterBuffer(characterArray), offsetToFirstChar)
    {
    }

    /// <summary>Initializes a reference to a string.</summary>
    /// <param name="characterString">The character string.</param>
    /// <param name="offsetToFirstChar">The offset of the first character.</param>
    public CharacterBufferReference(string characterString, int offsetToFirstChar)
        : this(new StringCharacterBuffer(characterString), offsetToFirstChar)
    {
    }

    /// <summary>Initializes a reference to an unmanaged character buffer.</summary>
    /// <param name="unsafeCharacterString">The pointer to the character buffer.</param>
    /// <param name="characterLength">The number of characters in the buffer.</param>
    [CLSCompliant(false)]
    public unsafe CharacterBufferReference(char* unsafeCharacterString, int characterLength)
        : this(new UnsafeStringCharacterBuffer(unsafeCharacterString, characterLength), 0)
    {
    }

    /// <summary>Initializes a reference to an existing character buffer wrapper.</summary>
    /// <param name="charBuffer">The character buffer wrapper.</param>
    /// <param name="offsetToFirstChar">The offset of the first character.</param>
    private CharacterBufferReference(CharacterBuffer charBuffer, int offsetToFirstChar)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offsetToFirstChar);
        var maxOffset = Math.Max(0, charBuffer.Count - 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offsetToFirstChar, maxOffset);
        _charBuffer = charBuffer;
        _offsetToFirstChar = offsetToFirstChar;
    }

    /// <summary>Gets the character buffer wrapper.</summary>
    internal CharacterBuffer CharacterBuffer => _charBuffer;

    /// <summary>Gets the offset of the first character.</summary>
    internal int OffsetToFirstChar => _offsetToFirstChar;

    /// <summary>Compares two character buffer references for equality.</summary>
    /// <param name="left">The first reference.</param>
    /// <param name="right">The second reference.</param>
    /// <returns>Whether the references identify the same wrapper and offset.</returns>
    public static bool operator ==(CharacterBufferReference left, CharacterBufferReference right) => left.Equals(right);

    /// <summary>Compares two character buffer references for inequality.</summary>
    /// <param name="left">The first reference.</param>
    /// <param name="right">The second reference.</param>
    /// <returns>Whether the references identify different wrappers or offsets.</returns>
    public static bool operator !=(CharacterBufferReference left, CharacterBufferReference right) => !(left == right);

    /// <inheritdoc/>
    public override int GetHashCode() => _charBuffer != null ? _charBuffer.GetHashCode() ^ _offsetToFirstChar : 0;

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is CharacterBufferReference other && Equals(other);

    /// <summary>Determines whether another reference identifies the same wrapper and offset.</summary>
    /// <param name="value">The reference to compare.</param>
    /// <returns>Whether the references are equal.</returns>
    public bool Equals(CharacterBufferReference value) => (_charBuffer == value._charBuffer) & (_offsetToFirstChar == value._offsetToFirstChar);
}

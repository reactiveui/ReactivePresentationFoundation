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

    /// <summary>Initializes a new instance of the <see cref="CharacterBufferReference"/> struct.</summary>
    /// <param name="characterArray">The character array.</param>
    /// <param name="offsetToFirstChar">The offset of the first character.</param>
    public CharacterBufferReference(char[] characterArray, int offsetToFirstChar)
        : this(new CharacterBuffer.CharArrayCharacterBuffer(characterArray), offsetToFirstChar)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CharacterBufferReference"/> struct.</summary>
    /// <param name="characterString">The character string.</param>
    /// <param name="offsetToFirstChar">The offset of the first character.</param>
    public CharacterBufferReference(string characterString, int offsetToFirstChar)
        : this(new CharacterBuffer.StringCharacterBuffer(characterString), offsetToFirstChar)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CharacterBufferReference"/> struct.</summary>
    /// <param name="unsafeCharacterString">The pointer to the character buffer.</param>
    /// <param name="characterLength">The number of characters in the buffer.</param>
#pragma warning disable CS3021 // Preserve the canonical pointer constructor's CLSCompliant(false) metadata.
    [CLSCompliant(false)]
    public unsafe CharacterBufferReference(char* unsafeCharacterString, int characterLength)
#pragma warning restore CS3021
        : this(new CharacterBuffer.UnsafeStringCharacterBuffer(unsafeCharacterString, characterLength), 0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CharacterBufferReference"/> struct.</summary>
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
    public static bool operator !=(CharacterBufferReference left, CharacterBufferReference right) => !left.Equals(right);

    /// <inheritdoc/>
    public override int GetHashCode() => _charBuffer is not null ? _charBuffer.GetHashCode() ^ _offsetToFirstChar : 0;

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is CharacterBufferReference other && Equals(other);

    /// <summary>Determines whether another reference identifies the same wrapper and offset.</summary>
    /// <param name="value">The reference to compare.</param>
    /// <returns>Whether the references are equal.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical public parameter name value.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the canonical public parameter name value.")]
    [SuppressMessage("Style", "SST1468", Justification = "Both independent field comparisons are pure and have no observable evaluation-order effects.")]
    public bool Equals(CharacterBufferReference value) => (_charBuffer == value._charBuffer) & (_offsetToFirstChar == value._offsetToFirstChar);
}

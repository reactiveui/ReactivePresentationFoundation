// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable

/// <summary>Identifies a range of characters in a buffer.</summary>
[SuppressMessage("Performance", "PSH1014", Justification = "Canonical WPF metadata declares a nonreadonly struct.")]
[SuppressMessage("Style", "SST1460", Justification = "Preserves canonical nonreadonly member metadata without IsReadOnly attributes.")]
public struct CharacterBufferRange : IEquatable<CharacterBufferRange>
{
    /// <summary>Stores the reference to the first character.</summary>
    [SuppressMessage("Performance", "SST1456", Justification = "The field is immutable after construction; the public value type retains canonical nonreadonly struct metadata.")]
    private readonly CharacterBufferReference _charBufferRef;

    /// <summary>Stores the number of characters.</summary>
    private readonly int _length;

    /// <summary>Initializes a new instance of the <see cref="CharacterBufferRange"/> struct.</summary>
    /// <param name="characterArray">The character array.</param>
    /// <param name="offsetToFirstChar">The offset of the first character.</param>
    /// <param name="characterLength">The number of characters in the range.</param>
    public CharacterBufferRange(char[] characterArray, int offsetToFirstChar, int characterLength)
        : this(new CharacterBufferReference(characterArray, offsetToFirstChar), characterLength)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CharacterBufferRange"/> struct.</summary>
    /// <param name="characterString">The character string.</param>
    /// <param name="offsetToFirstChar">The offset of the first character.</param>
    /// <param name="characterLength">The number of characters in the range.</param>
    public CharacterBufferRange(string characterString, int offsetToFirstChar, int characterLength)
        : this(new CharacterBufferReference(characterString, offsetToFirstChar), characterLength)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CharacterBufferRange"/> struct.</summary>
    /// <param name="unsafeCharacterString">The pointer to the character buffer.</param>
    /// <param name="characterLength">The number of characters in the buffer.</param>
#pragma warning disable CS3021 // Preserve the canonical pointer constructor's CLSCompliant(false) metadata.
    [CLSCompliant(false)]
    public unsafe CharacterBufferRange(char* unsafeCharacterString, int characterLength)
#pragma warning restore CS3021
        : this(new CharacterBufferReference(unsafeCharacterString, characterLength), characterLength)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CharacterBufferRange"/> struct.</summary>
    /// <param name="characterBufferReference">The reference to the first character.</param>
    /// <param name="characterLength">The number of characters in the range.</param>
    private CharacterBufferRange(CharacterBufferReference characterBufferReference, int characterLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(characterLength);
        var maxLength = characterBufferReference.CharacterBuffer.Count - characterBufferReference.OffsetToFirstChar;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(characterLength, maxLength);
        _charBufferRef = characterBufferReference;
        _length = characterLength;
    }

    /// <summary>Gets an empty character range.</summary>
    public static CharacterBufferRange Empty => default;

    /// <summary>Gets the reference to the first character.</summary>
    public CharacterBufferReference CharacterBufferReference => _charBufferRef;

    /// <summary>Gets the number of characters in the range.</summary>
    public int Length => _length;

    /// <summary>Compares two character ranges for equality.</summary>
    /// <param name="left">The first range.</param>
    /// <param name="right">The second range.</param>
    /// <returns>Whether the ranges identify the same wrapper, offset, and length.</returns>
    public static bool operator ==(CharacterBufferRange left, CharacterBufferRange right) => left.Equals(right);

    /// <summary>Compares two character ranges for inequality.</summary>
    /// <param name="left">The first range.</param>
    /// <param name="right">The second range.</param>
    /// <returns>Whether the ranges identify different wrappers, offsets, or lengths.</returns>
    public static bool operator !=(CharacterBufferRange left, CharacterBufferRange right) => !left.Equals(right);

    /// <inheritdoc/>
    public override int GetHashCode() => _charBufferRef.GetHashCode() ^ _length;

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is CharacterBufferRange other && Equals(other);

    /// <summary>Determines whether another range identifies the same wrapper, offset, and length.</summary>
    /// <param name="value">The range to compare.</param>
    /// <returns>Whether the ranges are equal.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical public parameter name value.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the canonical public parameter name value.")]
    [SuppressMessage("Style", "SST1468", Justification = "Both independent field comparisons are pure and have no observable evaluation-order effects.")]
    public bool Equals(CharacterBufferRange value) => _charBufferRef.Equals(value._charBufferRef) & (_length == value._length);
}

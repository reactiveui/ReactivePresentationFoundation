// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace MS.Internal;

#nullable disable

/// <summary>Retains a character store and exposes its length.</summary>
[SuppressMessage("Design", "SST2323", Justification = "Preserves the canonical internal character-buffer storage hierarchy and wrapper identity.")]
internal abstract class CharacterBuffer
{
    /// <summary>Gets the number of characters in the store.</summary>
    public abstract int Count { get; }

    /// <summary>Gets a read-only view of a range of the store.</summary>
    /// <param name="offset">The first character.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>The characters.</returns>
    internal abstract ReadOnlySpan<char> GetSpan(int offset, int length);

    /// <summary>Retains a managed character array.</summary>
    internal sealed class CharArrayCharacterBuffer : CharacterBuffer
    {
        /// <summary>Stores the underlying array.</summary>
        private readonly char[] _characterArray;

        /// <summary>Initializes a new instance of the <see cref="CharArrayCharacterBuffer"/> class.</summary>
        /// <param name="characterArray">The underlying array.</param>
        public CharArrayCharacterBuffer(char[] characterArray)
        {
            ArgumentNullException.ThrowIfNull(characterArray);
            _characterArray = characterArray;
        }

        /// <inheritdoc/>
        public override int Count => _characterArray.Length;

        /// <inheritdoc/>
        internal override ReadOnlySpan<char> GetSpan(int offset, int length) => new(_characterArray, offset, length);
    }

    /// <summary>Retains a managed character string.</summary>
    internal sealed class StringCharacterBuffer : CharacterBuffer
    {
        /// <summary>Stores the underlying string.</summary>
        private readonly string _string;

        /// <summary>Initializes a new instance of the <see cref="StringCharacterBuffer"/> class.</summary>
        /// <param name="characterString">The underlying string.</param>
        public StringCharacterBuffer(string characterString)
        {
            ArgumentNullException.ThrowIfNull(characterString);
            _string = characterString;
        }

        /// <inheritdoc/>
        public override int Count => _string.Length;

        /// <inheritdoc/>
        internal override ReadOnlySpan<char> GetSpan(int offset, int length) => _string.AsSpan(offset, length);
    }

    /// <summary>Retains a borrowed pointer to unmanaged characters.</summary>
    internal sealed unsafe class UnsafeStringCharacterBuffer : CharacterBuffer
    {
        /// <summary>Stores the borrowed pointer.</summary>
        [SuppressMessage("Usage", "SST1441", Justification = "Retains canonical borrowed pointer storage and wrapper identity without adding pointer reads or changing ownership.")]
        private readonly char* _unsafeString;

        /// <summary>Stores the number of available characters.</summary>
        private readonly int _length;

        /// <summary>Initializes a new instance of the <see cref="UnsafeStringCharacterBuffer"/> class.</summary>
        /// <param name="characterString">The borrowed pointer.</param>
        /// <param name="length">The number of available characters.</param>
        public UnsafeStringCharacterBuffer(char* characterString, int length)
        {
            if (characterString is null)
            {
                throw new ArgumentNullException(nameof(characterString));
            }

            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
            _unsafeString = characterString;
            _length = length;
        }

        /// <inheritdoc/>
        public override int Count => _length;

        /// <inheritdoc/>
        internal override ReadOnlySpan<char> GetSpan(int offset, int length) => new(_unsafeString + offset, length);
    }
}

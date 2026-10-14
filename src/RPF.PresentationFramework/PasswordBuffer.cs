// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Retains one mutable secret buffer without immutable editing or history copies.</summary>
internal sealed class PasswordBuffer
{
    /// <summary>The maximum length supported by a secure-string snapshot.</summary>
    internal const int MaximumLength = 65_536;

    /// <summary>The minimum allocation when input first arrives.</summary>
    private const int InitialCapacity = 16;

    /// <summary>The growth multiplier for retained storage.</summary>
    private const int CapacityGrowth = 2;

    /// <summary>The retained character storage.</summary>
    private char[] _characters = [];

    /// <summary>Gets the active UTF-16 length.</summary>
    internal int Length { get; private set; }

    /// <summary>Gets a transient view of the active characters.</summary>
    internal ReadOnlySpan<char> Characters => _characters.AsSpan(0, Length);

    /// <summary>Erases a mutable character region.</summary>
    /// <param name="characters">The discarded region.</param>
    internal static void Wipe(Span<char> characters) => Security.Cryptography.CryptographicOperations.ZeroMemory(Runtime.InteropServices.MemoryMarshal.AsBytes(characters));

    /// <summary>Replaces a range and wipes vacated or retired storage.</summary>
    /// <param name="start">The first replaced offset.</param>
    /// <param name="length">The replaced length.</param>
    /// <param name="value">The incoming characters, never retained by reference.</param>
    /// <returns>Whether the characters changed.</returns>
    internal bool Replace(int start, int length, ReadOnlySpan<char> value)
    {
        if (Characters.Slice(start, length).SequenceEqual(value))
        {
            return false;
        }

        var updatedLength = Length - length + value.Length;
        if (updatedLength > MaximumLength)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "A password cannot exceed the secure-string capacity.");
        }

        if (updatedLength > _characters.Length)
        {
            var expanded = new char[Math.Min(MaximumLength, Math.Max(updatedLength, Math.Max(InitialCapacity, _characters.Length * CapacityGrowth)))];
            Characters.CopyTo(expanded);
            Wipe(_characters);
            _characters = expanded;
        }

        _characters.AsSpan(start + length, Length - start - length).CopyTo(_characters.AsSpan(start + value.Length));
        value.CopyTo(_characters.AsSpan(start));
        if (updatedLength < Length)
        {
            Wipe(_characters.AsSpan(updatedLength, Length - updatedLength));
        }

        Length = updatedLength;
        return true;
    }

    /// <summary>Returns a complete text-element boundary around an offset.</summary>
    /// <param name="position">The UTF-16 offset.</param>
    /// <param name="forward">Whether to round toward the end.</param>
    /// <returns>A safe UTF-16 offset.</returns>
    internal int Boundary(int position, bool forward)
    {
        position = Math.Clamp(position, 0, Length);
        var offset = 0;
        while (offset < position)
        {
            var next = offset + Globalization.StringInfo.GetNextTextElementLength(Characters[offset..]);
            if (next > position)
            {
                return forward ? next : offset;
            }

            offset = next;
        }

        return offset;
    }
}

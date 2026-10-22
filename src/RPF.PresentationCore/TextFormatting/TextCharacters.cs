// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 TextCharacters.cs.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Represents a sequence of characters with shared formatting properties.</summary>
public class TextCharacters : TextRun
{
    /// <summary>Stores the character buffer reference.</summary>
    [SuppressMessage("Performance", "SST1456", Justification = "Immutable retained storage preserves the canonical nonreadonly CharacterBufferReference struct API.")]
    private readonly CharacterBufferReference _charBufferReference;

    /// <summary>Stores the number of characters.</summary>
    private readonly int _length;

    /// <summary>Stores the formatting properties.</summary>
    private readonly TextRunProperties _textRunProperties;

    /// <summary>Initializes a new instance of the <see cref="TextCharacters"/> class. Retains an array segment.</summary>
    /// <param name="characterArray">The source character array.</param>
    /// <param name="offsetToFirstChar">The offset of the first character.</param>
    /// <param name="length">The number of characters.</param>
    /// <param name="textRunProperties">The shared character properties.</param>
    public TextCharacters(char[] characterArray, int offsetToFirstChar, int length, TextRunProperties textRunProperties)
        : this(new CharacterBufferReference(characterArray, offsetToFirstChar), length, textRunProperties)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextCharacters"/> class. Retains a whole string.</summary>
    /// <param name="characterString">The source string.</param>
    /// <param name="textRunProperties">The shared character properties.</param>
    public TextCharacters(string characterString, TextRunProperties textRunProperties)
        : this(new CharacterBufferReference(characterString, 0), characterString.Length, textRunProperties)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextCharacters"/> class. Retains a string segment.</summary>
    /// <param name="characterString">The source string.</param>
    /// <param name="offsetToFirstChar">The offset of the first character.</param>
    /// <param name="length">The number of characters.</param>
    /// <param name="textRunProperties">The shared character properties.</param>
    public TextCharacters(string characterString, int offsetToFirstChar, int length, TextRunProperties textRunProperties)
        : this(new CharacterBufferReference(characterString, offsetToFirstChar), length, textRunProperties)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextCharacters"/> class. Borrows an unmanaged character buffer.</summary>
    /// <param name="unsafeCharacterString">The pointer to the first character.</param>
    /// <param name="length">The number of characters.</param>
    /// <param name="textRunProperties">The shared character properties.</param>
#pragma warning disable CS3021 // Preserve canonical pointer constructor CLS metadata.
    [CLSCompliant(false)]
    public unsafe TextCharacters(char* unsafeCharacterString, int length, TextRunProperties textRunProperties)
#pragma warning restore CS3021
        : this(new CharacterBufferReference(unsafeCharacterString, length), length, textRunProperties)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextCharacters"/> class. Validates the retained data.</summary>
    /// <param name="charBufferReference">The character buffer reference.</param>
    /// <param name="length">The number of characters.</param>
    /// <param name="textRunProperties">The shared character properties.</param>
    private TextCharacters(CharacterBufferReference charBufferReference, int length, TextRunProperties textRunProperties)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        ArgumentNullException.ThrowIfNull(textRunProperties);
        ArgumentNullException.ThrowIfNull(textRunProperties.Typeface);
        ArgumentNullException.ThrowIfNull(textRunProperties.CultureInfo);
        if (textRunProperties.FontRenderingEmSize <= 0)
        {
            throw new ArgumentOutOfRangeException("textRunProperties.FontRenderingEmSize");
        }

        _charBufferReference = charBufferReference;
        _length = length;
        _textRunProperties = textRunProperties;
    }

    /// <summary>Gets the character buffer reference for this run.</summary>
    public sealed override CharacterBufferReference CharacterBufferReference => _charBufferReference;

    /// <summary>Gets the number of characters in this run.</summary>
    public sealed override int Length => _length;

    /// <summary>Gets the properties shared by every character in this run.</summary>
    public sealed override TextRunProperties Properties => _textRunProperties;
}

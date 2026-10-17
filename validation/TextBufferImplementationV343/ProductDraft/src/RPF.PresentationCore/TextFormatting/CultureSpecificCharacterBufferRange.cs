// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.Globalization;

namespace System.Windows.Media.TextFormatting;

#nullable disable

/// <summary>Associates a culture with a range of characters.</summary>
public class CultureSpecificCharacterBufferRange
{
    /// <summary>Stores the culture associated with the range.</summary>
    private readonly CultureInfo _culture;

    /// <summary>Stores the character range.</summary>
    private readonly CharacterBufferRange _characterBufferRange;

    /// <summary>Initializes a culture and character range pairing.</summary>
    /// <param name="culture">The culture associated with the characters.</param>
    /// <param name="characterBufferRange">The character range.</param>
    public CultureSpecificCharacterBufferRange(CultureInfo culture, CharacterBufferRange characterBufferRange)
    {
        _culture = culture;
        _characterBufferRange = characterBufferRange;
    }

    /// <summary>Gets the culture associated with the range.</summary>
    public CultureInfo CultureInfo => _culture;

    /// <summary>Gets the character range.</summary>
    public CharacterBufferRange CharacterBufferRange => _characterBufferRange;
}

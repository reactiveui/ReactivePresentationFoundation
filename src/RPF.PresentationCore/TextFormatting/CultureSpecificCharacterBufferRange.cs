// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media.TextFormatting;

#nullable disable

/// <summary>Associates a culture with a range of characters.</summary>
/// <param name="culture">The culture associated with the characters.</param>
/// <param name="characterBufferRange">The character range.</param>
public class CultureSpecificCharacterBufferRange(CultureInfo culture, CharacterBufferRange characterBufferRange)
{
    /// <summary>Stores the culture associated with the range.</summary>
    private readonly CultureInfo _culture = culture;

    /// <summary>Stores the character range.</summary>
    [SuppressMessage("Performance", "SST1456", Justification = "The field is immutable after construction; the public value type retains canonical nonreadonly struct metadata.")]
    private readonly CharacterBufferRange _characterBufferRange = characterBufferRange;

    /// <summary>Gets the culture associated with the range.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata without compiler-generated accessor attributes.")]
    public CultureInfo CultureInfo => _culture;

    /// <summary>Gets the character range.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata without compiler-generated accessor attributes.")]
    public CharacterBufferRange CharacterBufferRange => _characterBufferRange;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 CharacterHit.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Identifies a character hit and its leading or trailing edge within a glyph run.</summary>
/// <param name="firstCharacterIndex">The index of the first character hit.</param>
/// <param name="trailingLength">Zero for a leading edge, or the number of codepoints to the next valid caret position for a trailing edge.</param>
[SuppressMessage("Performance", "PSH1014", Justification = "Canonical WPF metadata declares a nonreadonly struct.")]
public struct CharacterHit(int firstCharacterIndex, int trailingLength) : IEquatable<CharacterHit>
{
    /// <summary>Stores the index of the first character hit.</summary>
    private readonly int _firstCharacterIndex = firstCharacterIndex;

    /// <summary>Stores the number of codepoints to the next valid caret position.</summary>
    private readonly int _trailingLength = trailingLength;

    /// <summary>Gets the index of the first character hit.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF accessor has no IsReadOnlyAttribute.")]
    public int FirstCharacterIndex => _firstCharacterIndex;

    /// <summary>Gets zero for a leading edge, or the number of codepoints to the next valid caret position for a trailing edge.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF accessor has no IsReadOnlyAttribute.")]
    public int TrailingLength => _trailingLength;

    /// <summary>Compares the character index and trailing length of two hits.</summary>
    /// <param name="left">The first hit.</param>
    /// <param name="right">The second hit.</param>
    /// <returns>Whether both components are equal.</returns>
    public static bool operator ==(CharacterHit left, CharacterHit right) =>
        left._firstCharacterIndex == right._firstCharacterIndex && left._trailingLength == right._trailingLength;

    /// <summary>Compares two hits for inequality.</summary>
    /// <param name="left">The first hit.</param>
    /// <param name="right">The second hit.</param>
    /// <returns>Whether either component differs.</returns>
    public static bool operator !=(CharacterHit left, CharacterHit right) => !left.Equals(right);

    /// <summary>Compares this hit with another hit.</summary>
    /// <param name="obj">The hit to compare.</param>
    /// <returns>Whether both components are equal.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF typed equality has no IsReadOnlyAttribute.")]
    [SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical public parameter name obj.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical public parameter name obj.")]
    public bool Equals(CharacterHit obj) => this == obj;

    /// <summary>Compares this hit with an object.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>Whether the object is a hit with equal components.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF object equality has no IsReadOnlyAttribute.")]
    public override bool Equals(object obj) => obj is CharacterHit other && this == other;

    /// <summary>Returns the exclusive OR of the component hash codes.</summary>
    /// <returns>The hash code.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF hash method has no IsReadOnlyAttribute.")]
    public override int GetHashCode() => _firstCharacterIndex.GetHashCode() ^ _trailingLength.GetHashCode();
}

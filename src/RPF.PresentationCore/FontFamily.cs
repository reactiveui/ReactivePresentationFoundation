// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Identifies a font family by its source name.</summary>
public sealed class FontFamily : IEquatable<FontFamily>
{
    /// <summary>Initializes a new instance of the <see cref = "FontFamily"/> class.</summary>
    /// <param name = "familyName">The familyName value.</param>
    public FontFamily(string familyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(familyName);
        Source = familyName;
    }

    /// <summary>Gets the family source name.</summary>
    public string Source { get; }

    /// <inheritdoc/>
    /// <param name = "other">The other value.</param>
    public bool Equals(FontFamily? other) => other is not null && StringComparer.OrdinalIgnoreCase.Equals(Source, other.Source);

    /// <inheritdoc/>
    /// <param name = "obj">The obj value.</param>
    public override bool Equals(object? obj) => obj is FontFamily family && Equals(family);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Source);

    /// <inheritdoc/>
    public override string ToString() => Source;
}

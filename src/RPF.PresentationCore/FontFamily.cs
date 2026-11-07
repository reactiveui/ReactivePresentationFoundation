// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Identifies a font family by its source name.</summary>
[System.ComponentModel.TypeConverter(typeof(FontFamilyConverter))]
[System.Windows.Markup.ValueSerializer(typeof(FontFamilyValueSerializer))]
public class FontFamily
{
    /// <summary>Initializes a new instance of the <see cref = "FontFamily"/> class.</summary>
    /// <param name = "familyName">The familyName value.</param>
    public FontFamily(string familyName)
        : this(null, familyName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FontFamily"/> class with a base URI.</summary>
    /// <param name="baseUri">The optional base URI for relative font references.</param>
    /// <param name="familyName">The family source name.</param>
    public FontFamily(Uri? baseUri, string familyName)
    {
        ArgumentNullException.ThrowIfNull(familyName);
        if (baseUri?.IsAbsoluteUri == false)
        {
            throw new ArgumentException("URI must be absolute.", nameof(baseUri));
        }

        BaseUri = baseUri;
        Source = familyName;
    }

    /// <summary>Gets the base URI used to resolve relative font references.</summary>
    public Uri? BaseUri { get; }

    /// <summary>Gets the family source name.</summary>
    public string Source { get; }

    /// <inheritdoc/>
    /// <param name = "obj">The obj value.</param>
    public override bool Equals(object? obj) => obj is FontFamily family && FontFamilyIdentity.Equals(Source, BaseUri, family.Source, family.BaseUri);

    /// <inheritdoc/>
    public override int GetHashCode() => FontFamilyIdentity.GetHashCode(Source, BaseUri);

    /// <inheritdoc/>
    public override string ToString() => Source;
}

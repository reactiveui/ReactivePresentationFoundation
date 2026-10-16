// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Markup.Localizer;

#nullable disable annotations

/// <summary>Enumerates the resources in a BAML localization dictionary.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1490", Justification = "The explicit interface list preserves canonical WPF metadata.")]
public sealed class BamlLocalizationDictionaryEnumerator : IDictionaryEnumerator, IEnumerator
{
    /// <summary>Stores the underlying dictionary enumerator.</summary>
    private readonly IDictionaryEnumerator _enumerator;

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizationDictionaryEnumerator"/> class.</summary>
    /// <param name="enumerator">The underlying dictionary enumerator.</param>
    internal BamlLocalizationDictionaryEnumerator(IDictionaryEnumerator enumerator) => _enumerator = enumerator;

    /// <summary>Gets the current dictionary entry.</summary>
    public DictionaryEntry Current => _enumerator.Entry;

    /// <summary>Gets the current dictionary entry.</summary>
    public DictionaryEntry Entry => _enumerator.Entry;

    /// <summary>Gets the current resource key.</summary>
    public BamlLocalizableResourceKey Key => (BamlLocalizableResourceKey)_enumerator.Key;

    /// <summary>Gets the current resource value.</summary>
    public BamlLocalizableResource Value => (BamlLocalizableResource)_enumerator.Value;

    /// <inheritdoc/>
    object IEnumerator.Current => Current;

    /// <inheritdoc/>
    object IDictionaryEnumerator.Key => Key;

    /// <inheritdoc/>
    object IDictionaryEnumerator.Value => Value;

    /// <summary>Advances to the next resource.</summary>
    /// <returns>Whether another resource is available.</returns>
    public bool MoveNext() => _enumerator.MoveNext();

    /// <summary>Resets the enumerator to its initial position.</summary>
    public void Reset() => _enumerator.Reset();
}

#nullable restore annotations

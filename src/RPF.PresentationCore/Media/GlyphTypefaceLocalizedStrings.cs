// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace System.Windows.Media;

/// <summary>Provides the dictionary view of the localized strings in a font name table.</summary>
internal sealed class GlyphTypefaceLocalizedStrings : IDictionary<CultureInfo, string>
{
    /// <summary>The font records in their original dictionary order.</summary>
    private readonly IReadOnlyList<(string LocaleName, string Text)> _entries;

    /// <summary>The independently cached array exposed through <see cref="Keys"/>.</summary>
    private CultureInfo[]? _keys;

    /// <summary>The independently cached array exposed through <see cref="Values"/>.</summary>
    private string[]? _values;

    /// <summary>Initializes a new instance of the <see cref="GlyphTypefaceLocalizedStrings"/> class.</summary>
    /// <param name="entries">The stable ordered records for the requested font name.</param>
    internal GlyphTypefaceLocalizedStrings(IReadOnlyList<(string LocaleName, string Text)> entries) => _entries = entries;

    /// <inheritdoc/>
    public ICollection<CultureInfo> Keys => KeyArray;

    /// <inheritdoc/>
    public ICollection<string> Values => ValueArray;

    /// <inheritdoc/>
    public int Count => _entries.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => true;

    /// <summary>Gets the writable array used to enumerate the keys.</summary>
    private CultureInfo[] KeyArray => LazyInitializer.EnsureInitialized(ref _keys, CreateKeys);

    /// <summary>Gets the writable array used to enumerate the values.</summary>
    private string[] ValueArray => LazyInitializer.EnsureInitialized(ref _values, CreateValues);

    /// <inheritdoc/>
    public string this[CultureInfo key]
    {
        get
        {
            // WPF's indexer returns null for a missing locale despite its dictionary signature.
            var text = TryGetValue(key, out var value) ? value : null;
            return text!;
        }

        set => throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public void Add(CultureInfo key, string value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void Add(KeyValuePair<CultureInfo, string> item) => throw new NotSupportedException();

    /// <inheritdoc/>
    public bool ContainsKey(CultureInfo key) => FindLocale(key.Name) >= 0;

    /// <inheritdoc/>
    public bool Remove(CultureInfo key) => throw new NotSupportedException();

    /// <inheritdoc/>
    public bool Remove(KeyValuePair<CultureInfo, string> item) => throw new NotSupportedException();

    /// <inheritdoc/>
    public bool TryGetValue(CultureInfo key, [MaybeNullWhen(false)] out string value)
    {
        ArgumentNullException.ThrowIfNull(key);
        var index = FindLocale(key.Name);
        if (index >= 0)
        {
            value = new(_entries[index].Text.AsSpan());
            return true;
        }

        // The native dictionary leaves the caller's output location untouched on a miss.
        Unsafe.SkipInit(out value);
        return false;
    }

    /// <inheritdoc/>
    public void Clear() => throw new NotSupportedException();

    /// <inheritdoc/>
    [SuppressMessage("Roslynator", "RCS1079", Justification = "The WPF GlyphTypeface localized dictionary throws NotImplementedException for ICollection<KeyValuePair<CultureInfo, string>>.Contains.")]
    [SuppressMessage("Design", "SST2485", Justification = "The WPF GlyphTypeface localized dictionary throws NotImplementedException for ICollection<KeyValuePair<CultureInfo, string>>.Contains.")]
    public bool Contains(KeyValuePair<CultureInfo, string> item) => throw new NotImplementedException();

    /// <inheritdoc/>
    public void CopyTo(KeyValuePair<CultureInfo, string>[] array, int arrayIndex)
    {
        // Assign each pair in order so an invalid destination fails at the first invalid write.
        foreach (var pair in this)
        {
            array[arrayIndex] = pair;
            arrayIndex++;
        }
    }

    /// <inheritdoc/>
    public IEnumerator<KeyValuePair<CultureInfo, string>> GetEnumerator() => new Enumerator(this);

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Finds the requested raw locale name without applying culture aliases or fallback.</summary>
    /// <param name="localeName">The locale name to find.</param>
    /// <returns>The zero-based record index or -1 if it was absent.</returns>
    private int FindLocale(string localeName)
    {
        for (var index = 0; index < Count; index++)
        {
            if (string.Equals(_entries[index].LocaleName, localeName, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Creates the writable key array using cultures constructed from raw names.</summary>
    /// <returns>The key array.</returns>
    private CultureInfo[] CreateKeys()
    {
        var keys = new CultureInfo[Count];
        for (var index = 0; index < keys.Length; index++)
        {
            keys[index] = new(_entries[index].LocaleName);
        }

        return keys;
    }

    /// <summary>Creates the writable value array.</summary>
    /// <returns>The value array.</returns>
    private string[] CreateValues()
    {
        var values = new string[Count];
        for (var index = 0; index < values.Length; index++)
        {
            values[index] = new(_entries[index].Text.AsSpan());
        }

        return values;
    }

    /// <summary>Enumerates the cached arrays with the reset and boundary behavior of WPF.</summary>
    private struct Enumerator : IEnumerator<KeyValuePair<CultureInfo, string>>
    {
        /// <summary>The dictionary containing the arrays.</summary>
        private readonly GlyphTypefaceLocalizedStrings _dictionary;

        /// <summary>The position in the arrays, including the start and end sentinels.</summary>
        private int _index;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="dictionary">The dictionary to enumerate.</param>
        internal Enumerator(GlyphTypefaceLocalizedStrings dictionary)
        {
            _dictionary = dictionary;
            _index = -1;
        }

        /// <inheritdoc/>
        public readonly KeyValuePair<CultureInfo, string> Current
        {
            get
            {
                if (_index >= _dictionary.Count)
                {
                    throw new InvalidOperationException("The enumerator has reached the end of the collection.");
                }

                if (_index < 0)
                {
                    throw new InvalidOperationException("The enumerator has not been started.");
                }

                return new(_dictionary.KeyArray[_index], _dictionary.ValueArray[_index]);
            }
        }

        /// <inheritdoc/>
        readonly object IEnumerator.Current => Current;

        /// <inheritdoc/>
        public bool MoveNext()
        {
            if (_index >= _dictionary.Count)
            {
                return false;
            }

            _index++;
            return _index < _dictionary.Count;
        }

        /// <inheritdoc/>
        public void Reset() => _index = -1;

        /// <inheritdoc/>
        public readonly void Dispose()
        {
        }
    }
}

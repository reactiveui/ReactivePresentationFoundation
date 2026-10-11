// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 CultureSpecificStringDictionary.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;
using SC = System.Collections;

namespace System.Windows.Media;

#nullable disable
#pragma warning disable CS3021 // Preserve genuine WPF CLSCompliant(false) metadata.

/// <summary>Stores strings indexed by the languages in which they are written.</summary>
public sealed class LanguageSpecificStringDictionary : IDictionary<XmlLanguage, string>, SC.IDictionary
{
    /// <summary>The dictionary whose storage, mutability and generic views are retained.</summary>
    private readonly IDictionary<XmlLanguage, string> _innerDictionary;

    /// <summary>Initializes a new instance of the <see cref="LanguageSpecificStringDictionary"/> class.</summary>
    /// <param name="innerDictionary">The dictionary to wrap.</param>
    internal LanguageSpecificStringDictionary(IDictionary<XmlLanguage, string> innerDictionary)
    {
        _innerDictionary = innerDictionary;
    }

    /// <summary>Gets the number of language-specific strings.</summary>
    public int Count => _innerDictionary.Count;

    /// <summary>Gets a value indicating whether the backing dictionary is read-only.</summary>
    public bool IsReadOnly => _innerDictionary.IsReadOnly;

    /// <summary>Gets the backing dictionary's live language collection.</summary>
    [CLSCompliant(false)]
    public ICollection<XmlLanguage> Keys => _innerDictionary.Keys;

    /// <summary>Gets the backing dictionary's live string collection.</summary>
    [CLSCompliant(false)]
    public ICollection<string> Values => _innerDictionary.Values;

    /// <inheritdoc/>
    bool SC.ICollection.IsSynchronized => false;

    /// <inheritdoc/>
    object SC.ICollection.SyncRoot => _innerDictionary;

    /// <inheritdoc/>
    bool SC.IDictionary.IsFixedSize => false;

    /// <inheritdoc/>
    SC.ICollection SC.IDictionary.Keys => new KeyCollection(_innerDictionary);

    /// <inheritdoc/>
    SC.ICollection SC.IDictionary.Values => new ValueCollection(_innerDictionary);

    /// <summary>Gets or sets the string associated with a language.</summary>
    /// <param name="key">The language to look up.</param>
    /// <returns>The associated string.</returns>
    [SuppressMessage("Design", "CA1043", Justification = "Preserves the genuine WPF public XmlLanguage indexer signature.")]
    public string this[XmlLanguage key]
    {
        get => _innerDictionary[key];
        set => _innerDictionary[key] = ValidateValue(value);
    }

    /// <inheritdoc/>
    object SC.IDictionary.this[object key]
    {
        get
        {
            var language = TryConvertKey(key);
            return language is null ? null : _innerDictionary[language];
        }

        set => _innerDictionary[ConvertKey(key)] = ConvertValue(value);
    }

    /// <summary>Returns the backing dictionary's generic enumerator.</summary>
    /// <returns>An enumerator over language-string pairs.</returns>
    [CLSCompliant(false)]
    public IEnumerator<KeyValuePair<XmlLanguage, string>> GetEnumerator() => _innerDictionary.GetEnumerator();

    /// <summary>Looks up a language-specific string.</summary>
    /// <param name="key">The language to look up.</param>
    /// <param name="value">The associated string, or null if absent.</param>
    /// <returns>Whether the language was present.</returns>
    public bool TryGetValue(XmlLanguage key, out string value) => _innerDictionary.TryGetValue(key, out value);

    /// <summary>Adds a language-string pair.</summary>
    /// <param name="item">The pair to add.</param>
    [CLSCompliant(false)]
    public void Add(KeyValuePair<XmlLanguage, string> item) => Add(item.Key, item.Value);

    /// <summary>Adds a language and its string.</summary>
    /// <param name="key">The language to add.</param>
    /// <param name="value">The nonnull string to store.</param>
    public void Add(XmlLanguage key, string value) => _innerDictionary.Add(key, ValidateValue(value));

    /// <summary>Removes every entry from the backing dictionary.</summary>
    public void Clear() => _innerDictionary.Clear();

    /// <summary>Tests membership using the backing dictionary's pair comparison.</summary>
    /// <param name="item">The pair to find.</param>
    /// <returns>Whether the pair is present.</returns>
    [CLSCompliant(false)]
    public bool Contains(KeyValuePair<XmlLanguage, string> item) => _innerDictionary.Contains(item);

    /// <summary>Copies language-string pairs into a destination array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting destination index.</param>
    [CLSCompliant(false)]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the genuine WPF public parameter name.")]
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the genuine WPF public parameter name.")]
    public void CopyTo(KeyValuePair<XmlLanguage, string>[] array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (index >= array.Length)
        {
            throw new ArgumentException(LanguageSpecificStringDictionaryResources.Format(
                LanguageSpecificStringDictionaryResources.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength,
                nameof(index),
                nameof(array)));
        }

        if (_innerDictionary.Count > array.Length - index)
        {
            throw new ArgumentException(LanguageSpecificStringDictionaryResources.Format(
                LanguageSpecificStringDictionaryResources.Collection_CopyTo_NumberOfElementsExceedsArrayLength,
                index,
                nameof(array)));
        }

        _innerDictionary.CopyTo(array, index);
    }

    /// <summary>Removes an exact language-string pair.</summary>
    /// <param name="item">The pair to remove.</param>
    /// <returns>Whether a pair was removed.</returns>
    [CLSCompliant(false)]
    public bool Remove(KeyValuePair<XmlLanguage, string> item) => _innerDictionary.Remove(item);

    /// <summary>Removes a language and its string.</summary>
    /// <param name="key">The language to remove.</param>
    /// <returns>Whether an entry was removed.</returns>
    public bool Remove(XmlLanguage key) => _innerDictionary.Remove(key);

    /// <summary>Tests whether a language is present.</summary>
    /// <param name="key">The language to find.</param>
    /// <returns>Whether the language is present.</returns>
    public bool ContainsKey(XmlLanguage key) => _innerDictionary.ContainsKey(key);

    /// <inheritdoc/>
    SC.IEnumerator SC.IEnumerable.GetEnumerator() => ((SC.IDictionary)this).GetEnumerator();

    /// <inheritdoc/>
    SC.IDictionaryEnumerator SC.IDictionary.GetEnumerator() => new EntryEnumerator(_innerDictionary);

    /// <inheritdoc/>
    void SC.ICollection.CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (index >= array.Length)
        {
            throw new ArgumentException(LanguageSpecificStringDictionaryResources.Format(
                LanguageSpecificStringDictionaryResources.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength,
                nameof(index),
                nameof(array)));
        }

        if (_innerDictionary.Count > array.Length - index)
        {
            throw new ArgumentException(LanguageSpecificStringDictionaryResources.Format(
                LanguageSpecificStringDictionaryResources.Collection_CopyTo_NumberOfElementsExceedsArrayLength,
                index,
                nameof(array)));
        }

        if (array is SC.DictionaryEntry[] typedArray)
        {
            foreach (var item in _innerDictionary)
            {
                typedArray[index] = new(item.Key, item.Value);
                index++;
            }
        }
        else
        {
            if (array.Rank != 1)
            {
                throw new ArgumentException(LanguageSpecificStringDictionaryResources.Collection_CopyTo_ArrayCannotBeMultidimensional);
            }

            var elementType = array.GetType().GetElementType();
            if (!elementType.IsAssignableFrom(typeof(SC.DictionaryEntry)))
            {
                throw new ArgumentException(LanguageSpecificStringDictionaryResources.Format(
                    LanguageSpecificStringDictionaryResources.CannotConvertType,
                    typeof(SC.DictionaryEntry),
                    elementType));
            }

            foreach (var item in _innerDictionary)
            {
                array.SetValue(new SC.DictionaryEntry(item.Key, item.Value), index);
                index++;
            }
        }
    }

    /// <inheritdoc/>
    void SC.IDictionary.Add(object key, object value) => _innerDictionary.Add(ConvertKey(key), ConvertValue(value));

    /// <inheritdoc/>
    bool SC.IDictionary.Contains(object key)
    {
        var language = TryConvertKey(key);
        return language is not null && _innerDictionary.ContainsKey(language);
    }

    /// <inheritdoc/>
    void SC.IDictionary.Remove(object key)
    {
        var language = TryConvertKey(key);
        if (language is null)
        {
            return;
        }

        _ = _innerDictionary.Remove(language);
    }

    /// <summary>Rejects null values before the backing operation.</summary>
    /// <param name="value">The proposed string.</param>
    /// <returns>The validated string.</returns>
    private static string ValidateValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value;
    }

    /// <summary>Converts a nongeneric value, retaining canonical diagnostics.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>The nonnull string.</returns>
    private static string ConvertValue(object value)
    {
        if (value is not string text)
        {
            ArgumentNullException.ThrowIfNull(value);
            throw new ArgumentException(
                LanguageSpecificStringDictionaryResources.Format(
                    LanguageSpecificStringDictionaryResources.UnexpectedParameterType,
                    value.GetType(),
                    typeof(string)),
                nameof(value));
        }

        return text;
    }

    /// <summary>Converts a required nongeneric key.</summary>
    /// <param name="key">The proposed key.</param>
    /// <returns>The converted language.</returns>
    private static XmlLanguage ConvertKey(object key)
    {
        var language = TryConvertKey(key);
        if (language is null)
        {
            ArgumentNullException.ThrowIfNull(key);
            throw new ArgumentException(
                LanguageSpecificStringDictionaryResources.Format(
                    LanguageSpecificStringDictionaryResources.CannotConvertType,
                    key.GetType(),
                    typeof(XmlLanguage)),
                nameof(key));
        }

        return language;
    }

    /// <summary>Accepts language instances and language-tag strings.</summary>
    /// <param name="key">The proposed key.</param>
    /// <returns>The converted language, or null for an unsupported key.</returns>
    private static XmlLanguage TryConvertKey(object key)
    {
        if (key is XmlLanguage language)
        {
            return language;
        }

        return key is string name ? XmlLanguage.GetLanguage(name) : null;
    }

    /// <summary>Exposes DictionaryEntry values with canonical nongeneric context checks.</summary>
    [SuppressMessage("Design", "CA1001", Justification = "The canonical nongeneric enumerator owns no disposal contract and resets by obtaining a fresh backing enumerator.")]
    private class EntryEnumerator : SC.IDictionaryEnumerator
    {
        /// <summary>The source dictionary used to obtain fresh enumerators on reset.</summary>
        private readonly IDictionary<XmlLanguage, string> _innerDictionary;

        /// <summary>The current generic enumerator.</summary>
        private IEnumerator<KeyValuePair<XmlLanguage, string>> _enumerator;

        /// <summary>Initializes a new instance of the <see cref="EntryEnumerator"/> class.</summary>
        /// <param name="names">The source dictionary.</param>
        internal EntryEnumerator(IDictionary<XmlLanguage, string> names)
        {
            _innerDictionary = names;
            _enumerator = names.GetEnumerator();
        }

        /// <inheritdoc/>
        public virtual object Current => Entry;

        /// <inheritdoc/>
        public SC.DictionaryEntry Entry
        {
            get
            {
                var entry = GetCurrentEntry();
                return new(entry.Key, entry.Value);
            }
        }

        /// <inheritdoc/>
        public object Key => GetCurrentEntry().Key;

        /// <inheritdoc/>
        public object Value => GetCurrentEntry().Value;

        /// <inheritdoc/>
        public bool MoveNext() => _enumerator.MoveNext();

        /// <inheritdoc/>
        public void Reset() => _enumerator = _innerDictionary.GetEnumerator();

        /// <summary>Checks for the null-key sentinel of an inactive generic enumerator.</summary>
        /// <returns>The active language-string pair.</returns>
        private KeyValuePair<XmlLanguage, string> GetCurrentEntry()
        {
            var entry = _enumerator.Current;
            if (entry.Key is null)
            {
                throw new InvalidOperationException(LanguageSpecificStringDictionaryResources.Enumerator_VerifyContext);
            }

            return entry;
        }
    }

    /// <summary>Provides live nongeneric views without eager copy validation.</summary>
    private abstract class BaseCollection : SC.ICollection
    {
        /// <summary>Initializes a new instance of the <see cref="BaseCollection"/> class.</summary>
        /// <param name="names">The source dictionary.</param>
        protected BaseCollection(IDictionary<XmlLanguage, string> names)
        {
            InnerDictionary = names;
        }

        /// <inheritdoc/>
        public int Count => InnerDictionary.Count;

        /// <inheritdoc/>
        public bool IsSynchronized => false;

        /// <inheritdoc/>
        public object SyncRoot => InnerDictionary;

        /// <summary>Gets the dictionary retained by this view.</summary>
        protected IDictionary<XmlLanguage, string> InnerDictionary { get; }

        /// <inheritdoc/>
        public void CopyTo(Array array, int index)
        {
            foreach (var item in this)
            {
                array.SetValue(item, index);
                index++;
            }
        }

        /// <inheritdoc/>
        public abstract SC.IEnumerator GetEnumerator();
    }

    /// <summary>Exposes a live nongeneric language view.</summary>
    private sealed class KeyCollection : BaseCollection
    {
        /// <summary>Initializes a new instance of the <see cref="KeyCollection"/> class.</summary>
        /// <param name="names">The source dictionary.</param>
        internal KeyCollection(IDictionary<XmlLanguage, string> names)
            : base(names)
        {
        }

        /// <inheritdoc/>
        public override SC.IEnumerator GetEnumerator() => new KeyEnumerator(InnerDictionary);

        /// <summary>Reads languages using the dictionary enumerator's context checks.</summary>
        private sealed class KeyEnumerator : EntryEnumerator
        {
            /// <summary>Initializes a new instance of the <see cref="KeyEnumerator"/> class.</summary>
            /// <param name="names">The source dictionary.</param>
            internal KeyEnumerator(IDictionary<XmlLanguage, string> names)
                : base(names)
            {
            }

            /// <inheritdoc/>
            public override object Current => Key;
        }
    }

    /// <summary>Exposes a live nongeneric string view.</summary>
    private sealed class ValueCollection : BaseCollection
    {
        /// <summary>Initializes a new instance of the <see cref="ValueCollection"/> class.</summary>
        /// <param name="names">The source dictionary.</param>
        internal ValueCollection(IDictionary<XmlLanguage, string> names)
            : base(names)
        {
        }

        /// <inheritdoc/>
        public override SC.IEnumerator GetEnumerator() => new ValueEnumerator(InnerDictionary);

        /// <summary>Reads strings using the dictionary enumerator's context checks.</summary>
        private sealed class ValueEnumerator : EntryEnumerator
        {
            /// <summary>Initializes a new instance of the <see cref="ValueEnumerator"/> class.</summary>
            /// <param name="names">The source dictionary.</param>
            internal ValueEnumerator(IDictionary<XmlLanguage, string> names)
                : base(names)
            {
            }

            /// <inheritdoc/>
            public override object Current => Value;
        }
    }
}
#pragma warning restore CS3021

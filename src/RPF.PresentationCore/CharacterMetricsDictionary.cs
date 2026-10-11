// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 CharacterMetricsDictionary.cs and FamilyMap.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;
using SC = System.Collections;

namespace System.Windows.Media;

#nullable disable

/// <summary>Stores device-font character metrics indexed by character code.</summary>
public sealed class CharacterMetricsDictionary : IDictionary<int, CharacterMetrics>, SC.IDictionary
{
    /// <summary>The largest code accepted for device-font storage.</summary>
    internal const int LastDeviceFontCharacterCode = 0xFFFF;

    /// <summary>The number of bits in a page offset.</summary>
    internal const int PageShift = 8;

    /// <summary>The number of character slots in a page.</summary>
    internal const int PageSize = 1 << PageShift;

    /// <summary>The mask that selects a character's offset in a page.</summary>
    internal const int PageMask = PageSize - 1;

    /// <summary>The number of pages in the device-font table.</summary>
    internal const int PageCount = (LastDeviceFontCharacterCode + 1 + (PageSize - 1)) / PageSize;

    /// <summary>The upper bound used by the canonical lookup and key conversion paths.</summary>
    private const int LastUnicodeScalar = 0x10FFFF;

    /// <summary>The radix accepted by the canonical hexadecimal key parser.</summary>
    private const int HexadecimalRadix = 0x10;

    /// <summary>The ASCII case-folding mask used by the canonical hexadecimal parser.</summary>
    private const int LowercaseMask = 0x20;

    /// <summary>The numeric value of the first hexadecimal letter.</summary>
    private const int FirstHexadecimalLetterValue = 10;

    /// <summary>The lazily allocated sparse table of character pages.</summary>
    private CharacterMetrics[][] _pageTable;

    /// <summary>The cached nonzero count, invalidated by each successful mutation.</summary>
    private int _count;

    /// <summary>Initializes a new instance of the <see cref="CharacterMetricsDictionary"/> class.</summary>
    internal CharacterMetricsDictionary()
    {
    }

    /// <summary>Gets the number of entries in the dictionary.</summary>
    public int Count
    {
        get
        {
            if (_count == 0)
            {
                _count = CountValues();
            }

            return _count;
        }
    }

    /// <summary>Gets a value indicating whether the dictionary is read-only.</summary>
    public bool IsReadOnly => false;

    /// <summary>Gets a snapshot of the character codes, in ascending order.</summary>
#pragma warning disable CS3021 // Preserve the genuine WPF member's CLSCompliant(false) metadata.
    [CLSCompliant(false)]
    public ICollection<int> Keys => GetKeys();
#pragma warning restore CS3021

    /// <summary>Gets a snapshot of the metrics, ordered by character code.</summary>
#pragma warning disable CS3021 // Preserve the genuine WPF member's CLSCompliant(false) metadata.
    [CLSCompliant(false)]
    public ICollection<CharacterMetrics> Values => GetValues();
#pragma warning restore CS3021

    /// <inheritdoc/>
    bool SC.ICollection.IsSynchronized => false;

    /// <inheritdoc/>
    object SC.ICollection.SyncRoot => this;

    /// <inheritdoc/>
    bool SC.IDictionary.IsFixedSize => false;

    /// <inheritdoc/>
    SC.ICollection SC.IDictionary.Keys => GetKeys();

    /// <inheritdoc/>
    SC.ICollection SC.IDictionary.Values => GetValues();

    /// <summary>Gets or sets the metrics associated with a character code.</summary>
    /// <param name="key">The character code.</param>
    /// <returns>The associated metrics, or null when the lookup finds no entry.</returns>
    public CharacterMetrics this[int key]
    {
        get => GetValue(key);
        set => SetValue(key, value, failIfExists: false);
    }

    /// <inheritdoc/>
    object SC.IDictionary.this[object key]
    {
        get => key is int code ? GetValue(code) : null;
        set => SetValue(ConvertKey(key), ConvertValue(value), failIfExists: false);
    }

    /// <summary>Returns an enumerator that reads entries in ascending character-code order.</summary>
    /// <returns>The live dictionary enumerator.</returns>
#pragma warning disable CS3021 // Preserve the genuine WPF member's CLSCompliant(false) metadata.
    [CLSCompliant(false)]
    public IEnumerator<KeyValuePair<int, CharacterMetrics>> GetEnumerator() => new Enumerator(this);
#pragma warning restore CS3021

    /// <summary>Looks up metrics for a character code.</summary>
    /// <param name="key">The character code.</param>
    /// <param name="value">The associated metrics, or null when no entry is found.</param>
    /// <returns>Whether an entry was found.</returns>
    public bool TryGetValue(int key, out CharacterMetrics value)
    {
        value = GetValue(key);
        return value is not null;
    }

    /// <summary>Adds an entry, failing if its character code already exists.</summary>
    /// <param name="item">The character code and metrics.</param>
#pragma warning disable CS3021 // Preserve the genuine WPF member's CLSCompliant(false) metadata.
    [CLSCompliant(false)]
    public void Add(KeyValuePair<int, CharacterMetrics> item) => SetValue(item.Key, item.Value, failIfExists: true);
#pragma warning restore CS3021

    /// <summary>Adds metrics for a character code, failing if that code already exists.</summary>
    /// <param name="key">The device-font character code.</param>
    /// <param name="value">The metrics to store.</param>
    public void Add(int key, CharacterMetrics value) => SetValue(key, value, failIfExists: true);

    /// <summary>Removes every entry and releases the sparse page table.</summary>
    public void Clear()
    {
        _count = 0;
        _pageTable = null;
    }

    /// <summary>Checks a character code and compares its metrics by value.</summary>
    /// <param name="item">The character code and metrics to compare.</param>
    /// <returns>Whether the pair matches an entry.</returns>
#pragma warning disable CS3021 // Preserve the genuine WPF member's CLSCompliant(false) metadata.
    [CLSCompliant(false)]
    public bool Contains(KeyValuePair<int, CharacterMetrics> item) => item.Value?.Equals(GetValue(item.Key)) ?? false;
#pragma warning restore CS3021

    /// <summary>Checks whether a character code has metrics.</summary>
    /// <param name="key">The character code to look up.</param>
    /// <returns>Whether metrics were found.</returns>
    public bool ContainsKey(int key) => GetValue(key) is not null;

    /// <summary>Copies entries in ascending character-code order.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The first destination index.</param>
#pragma warning disable CS3021 // Preserve the genuine WPF member's CLSCompliant(false) metadata.
    [CLSCompliant(false)]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the genuine WPF public parameter name.")]
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the genuine WPF public parameter name.")]
    public void CopyTo(KeyValuePair<int, CharacterMetrics>[] array, int index)
#pragma warning restore CS3021
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (index >= array.Length)
        {
            throw new ArgumentException(CharacterMetricsDictionaryResources.Format(
                CharacterMetricsDictionaryResources.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength,
                nameof(index),
                nameof(array)));
        }

        var pageTable = _pageTable;
        if (pageTable is null)
        {
            return;
        }

        var destination = index;
        for (var pageIndex = 0; pageIndex < pageTable.Length; ++pageIndex)
        {
            var page = pageTable[pageIndex];
            if (page is null)
            {
                continue;
            }

            for (var offset = 0; offset < page.Length; ++offset)
            {
                var metrics = page[offset];
                if (metrics is null)
                {
                    continue;
                }

                if (destination >= array.Length)
                {
                    throw new ArgumentException(CharacterMetricsDictionaryResources.Format(
                        CharacterMetricsDictionaryResources.Collection_CopyTo_NumberOfElementsExceedsArrayLength,
                        index,
                        nameof(array)));
                }

                var destinationIndex = destination;
                ++destination;
                array[destinationIndex] = new((pageIndex << PageShift) | offset, metrics);
            }
        }
    }

    /// <summary>Removes an entry whose character code and metrics both match.</summary>
    /// <param name="item">The character code and metrics to remove.</param>
    /// <returns>Whether an entry was removed.</returns>
#pragma warning disable CS3021 // Preserve the genuine WPF member's CLSCompliant(false) metadata.
    [CLSCompliant(false)]
    public bool Remove(KeyValuePair<int, CharacterMetrics> item) => item.Value is not null && RemoveValue(item.Key, item.Value);
#pragma warning restore CS3021

    /// <summary>Removes metrics for a character code.</summary>
    /// <param name="key">The character code to remove.</param>
    /// <returns>Whether an entry was removed.</returns>
    public bool Remove(int key) => RemoveValue(key, null);

    /// <inheritdoc/>
    SC.IEnumerator SC.IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    SC.IDictionaryEnumerator SC.IDictionary.GetEnumerator() => (SC.IDictionaryEnumerator)GetEnumerator();

    /// <inheritdoc/>
    void SC.ICollection.CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (index >= array.Length)
        {
            throw new ArgumentException(CharacterMetricsDictionaryResources.Format(
                CharacterMetricsDictionaryResources.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength,
                nameof(index),
                nameof(array)));
        }

        if (Count > array.Length - index)
        {
            throw new ArgumentException(CharacterMetricsDictionaryResources.Format(CharacterMetricsDictionaryResources.Collection_CopyTo_NumberOfElementsExceedsArrayLength, index, nameof(array)));
        }

        if (array is SC.DictionaryEntry[] typedArray)
        {
            foreach (var item in this)
            {
                var destinationIndex = index;
                ++index;
                typedArray[destinationIndex] = new(item.Key, item.Value);
            }
        }
        else
        {
            if (array.Rank != 1)
            {
                throw new ArgumentException(CharacterMetricsDictionaryResources.Collection_CopyTo_ArrayCannotBeMultidimensional);
            }

            var elementType = array.GetType().GetElementType();
            if (!elementType.IsAssignableFrom(typeof(SC.DictionaryEntry)))
            {
                throw new ArgumentException(CharacterMetricsDictionaryResources.Format(CharacterMetricsDictionaryResources.CannotConvertType, typeof(SC.DictionaryEntry), elementType));
            }

            foreach (var item in this)
            {
                var entry = new SC.DictionaryEntry(item.Key, item.Value);
                var destinationIndex = index;
                ++index;
                array.SetValue(entry, destinationIndex);
            }
        }
    }

    /// <inheritdoc/>
    void SC.IDictionary.Add(object key, object value) => SetValue(ConvertKey(key), ConvertValue(value), failIfExists: false);

    /// <inheritdoc/>
    bool SC.IDictionary.Contains(object key) => key is int code && GetValue(code) is not null;

    /// <inheritdoc/>
    void SC.IDictionary.Remove(object key)
    {
        if (key is not int code)
        {
            return;
        }

        _ = RemoveValue(code, null);
    }

    /// <summary>Converts an integer or canonical hexadecimal string to a character code.</summary>
    /// <param name="key">The supplied key.</param>
    /// <returns>The converted character code.</returns>
    internal static int ConvertKey(object key)
    {
        ArgumentNullException.ThrowIfNull(key);
        int value;
        if (key is string text)
        {
            var index = 0;
            if (!ParseHexNumber(text, ref index, out value) || index < text.Length)
            {
                throw new ArgumentException(CharacterMetricsDictionaryResources.Format(CharacterMetricsDictionaryResources.CannotConvertStringToType, text, "int"), nameof(key));
            }
        }
        else if (key is int code)
        {
            value = code;
        }
        else
        {
            throw new ArgumentException(CharacterMetricsDictionaryResources.Format(CharacterMetricsDictionaryResources.CannotConvertType, key.GetType(), "int"), nameof(key));
        }

        if (value is < 0 or > LastUnicodeScalar)
        {
            throw new ArgumentException(CharacterMetricsDictionaryResources.Format(CharacterMetricsDictionaryResources.CodePointOutOfRange, value), nameof(key));
        }

        return value;
    }

    /// <summary>Gets an allocated page, or null if no table or page exists.</summary>
    /// <param name="i">The page index.</param>
    /// <returns>The page, or null.</returns>
    internal CharacterMetrics[] GetPage(int i) => _pageTable?[i];

    /// <summary>Looks up a character code using the canonical Unicode range check.</summary>
    /// <param name="key">The character code.</param>
    /// <returns>The metrics, or null when no entry is found.</returns>
    internal CharacterMetrics GetValue(int key)
    {
        CharacterMetrics metrics = null;
        if (key is >= 0 and <= LastUnicodeScalar && _pageTable is not null)
        {
            var page = _pageTable[key >> PageShift];
            if (page is not null)
            {
                metrics = page[key & PageMask];
            }
        }

        return metrics;
    }

    /// <summary>Checks the canonical nongeneric value type.</summary>
    /// <param name="value">The supplied value.</param>
    /// <returns>The metrics instance.</returns>
    private static CharacterMetrics ConvertValue(object value)
    {
        if (value is CharacterMetrics metrics)
        {
            return metrics;
        }

        ArgumentNullException.ThrowIfNull(value);
        throw new ArgumentException(CharacterMetricsDictionaryResources.Format(CharacterMetricsDictionaryResources.CannotConvertType, typeof(CharacterMetrics), value.GetType()));
    }

    /// <summary>Parses the exact ASCII hexadecimal grammar retained from FontFamilyMap.</summary>
    /// <param name="numString">The text to parse.</param>
    /// <param name="index">The parse cursor.</param>
    /// <param name="number">The unchecked hexadecimal accumulator.</param>
    /// <returns>Whether at least one hexadecimal digit was read.</returns>
    private static bool ParseHexNumber(string numString, ref int index, out int number)
    {
        while (index < numString.Length && numString[index] == ' ')
        {
            index++;
        }

        var startIndex = index;
        number = 0;
        while (index < numString.Length)
        {
            var digit = (int)numString[index];
            if (digit is >= '0' and <= '9')
            {
                number = unchecked((number * HexadecimalRadix) + (digit - '0'));
                index++;
            }
            else
            {
                digit |= LowercaseMask;
                if (digit is >= 'a' and <= 'f')
                {
                    number = unchecked((number * HexadecimalRadix) + (digit - ('a' - FirstHexadecimalLetterValue)));
                    index++;
                }
                else
                {
                    break;
                }
            }
        }

        var hasDigits = index > startIndex;
        while (index < numString.Length && numString[index] == ' ')
        {
            index++;
        }

        return hasDigits;
    }

    /// <summary>Allocates the page for a previously validated device-font character code.</summary>
    /// <param name="unicodeScalar">The character code.</param>
    /// <returns>The allocated character page.</returns>
    private CharacterMetrics[] GetPageFromUnicodeScalar(int unicodeScalar)
    {
        var index = unicodeScalar >> PageShift;
        CharacterMetrics[] page;
        if (_pageTable is not null)
        {
            page = _pageTable[index];
            if (page is null)
            {
                page = new CharacterMetrics[PageSize];
                _pageTable[index] = page;
            }
        }
        else
        {
            _pageTable = new CharacterMetrics[PageCount][];
            page = new CharacterMetrics[PageSize];
            _pageTable[index] = page;
        }

        return page;
    }

    /// <summary>Validates and stores metrics, optionally rejecting an existing entry.</summary>
    /// <param name="key">The character code.</param>
    /// <param name="value">The nonnull metrics.</param>
    /// <param name="failIfExists">Whether a duplicate key is rejected.</param>
    private void SetValue(int key, CharacterMetrics value, bool failIfExists)
    {
        if (key is < 0 or > LastDeviceFontCharacterCode)
        {
            throw new ArgumentOutOfRangeException(CharacterMetricsDictionaryResources.Format(CharacterMetricsDictionaryResources.CodePointOutOfRange, key));
        }

        ArgumentNullException.ThrowIfNull(value);
        var page = GetPageFromUnicodeScalar(key);
        var offset = key & PageMask;
        if (failIfExists && page[offset] is not null)
        {
            throw new ArgumentException(CharacterMetricsDictionaryResources.Format(CharacterMetricsDictionaryResources.CollectionDuplicateKey, key));
        }

        page[offset] = value;
        _count = 0;
    }

    /// <summary>Removes metrics when the code exists and any required value matches.</summary>
    /// <param name="key">The character code.</param>
    /// <param name="value">The required metrics, or null to match any value.</param>
    /// <returns>Whether an entry was removed.</returns>
    private bool RemoveValue(int key, CharacterMetrics value)
    {
        if (key is < 0 or > LastUnicodeScalar || _pageTable is null)
        {
            return false;
        }

        var page = _pageTable[key >> PageShift];
        if (page is null)
        {
            return false;
        }

        var offset = key & PageMask;
        var metrics = page[offset];
        if (metrics is null || (value is not null && !metrics.Equals(value)))
        {
            return false;
        }

        page[offset] = null;
        _count = 0;
        return true;
    }

    /// <summary>Finds the next occupied slot while preserving the canonical sparse-page traversal.</summary>
    /// <param name="unicodeScalar">The prior code, updated to the found code or the end sentinel.</param>
    /// <returns>The found metrics, or null at the end.</returns>
    private CharacterMetrics GetNextValue(ref int unicodeScalar)
    {
        var pageTable = _pageTable;
        if (pageTable is not null)
        {
            var offset = (unicodeScalar + 1) & PageMask;
            for (var pageIndex = (unicodeScalar + 1) >> PageShift; pageIndex < PageCount; ++pageIndex)
            {
                var page = pageTable[pageIndex];
                if (page is not null)
                {
                    for (; offset < PageSize; ++offset)
                    {
                        var metrics = page[offset];
                        if (metrics is not null)
                        {
                            unicodeScalar = (pageIndex << PageShift) | offset;
                            return metrics;
                        }
                    }

                    offset = 0;
                }
            }
        }

        unicodeScalar = int.MaxValue;
        return null;
    }

    /// <summary>Counts occupied slots across all allocated pages.</summary>
    /// <returns>The current entry count.</returns>
    private int CountValues()
    {
        var count = 0;
        var pageTable = _pageTable;
        if (pageTable is not null)
        {
            for (var pageIndex = 0; pageIndex < pageTable.Length; ++pageIndex)
            {
                var page = pageTable[pageIndex];
                if (page is not null)
                {
                    for (var offset = 0; offset < page.Length; ++offset)
                    {
                        if (page[offset] is not null)
                        {
                            ++count;
                        }
                    }
                }
            }
        }

        return count;
    }

    /// <summary>Creates an ascending snapshot of the keys.</summary>
    /// <returns>The key snapshot.</returns>
    private int[] GetKeys()
    {
        var result = new int[Count];
        var index = 0;
        foreach (var pair in this)
        {
            var destinationIndex = index;
            ++index;
            result[destinationIndex] = pair.Key;
        }

        return result;
    }

    /// <summary>Creates a snapshot of the metrics ordered by character code.</summary>
    /// <returns>The value snapshot.</returns>
    private CharacterMetrics[] GetValues()
    {
        var result = new CharacterMetrics[Count];
        var index = 0;
        foreach (var pair in this)
        {
            var destinationIndex = index;
            ++index;
            result[destinationIndex] = pair.Value;
        }

        return result;
    }

    /// <summary>Enumerates live entries without a mutation version check.</summary>
    private struct Enumerator : SC.IDictionaryEnumerator, IEnumerator<KeyValuePair<int, CharacterMetrics>>
    {
        /// <summary>The live dictionary being enumerated.</summary>
        private readonly CharacterMetricsDictionary _dictionary;

        /// <summary>The current character code or the start/end sentinel.</summary>
        private int _unicodeScalar;

        /// <summary>The most recently read metrics.</summary>
        private CharacterMetrics _value;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="dictionary">The dictionary to enumerate.</param>
        internal Enumerator(CharacterMetricsDictionary dictionary)
        {
            _dictionary = dictionary;
            _unicodeScalar = -1;
            _value = null;
        }

        /// <summary>Gets the current pair, including the canonical unvalidated sentinel states.</summary>
        public readonly KeyValuePair<int, CharacterMetrics> Current => new(_unicodeScalar, _value);

        /// <inheritdoc/>
        readonly object SC.IEnumerator.Current
        {
            get
            {
                var entry = GetCurrentEntry();
                return new SC.DictionaryEntry(entry.Key, entry.Value);
            }
        }

        /// <inheritdoc/>
        readonly SC.DictionaryEntry SC.IDictionaryEnumerator.Entry
        {
            get
            {
                var entry = GetCurrentEntry();
                return new(entry.Key, entry.Value);
            }
        }

        /// <inheritdoc/>
        readonly object SC.IDictionaryEnumerator.Key => GetCurrentEntry().Key;

        /// <inheritdoc/>
        readonly object SC.IDictionaryEnumerator.Value => GetCurrentEntry().Value;

        /// <summary>Advances to the next entry while the end sentinel has not been reached.</summary>
        /// <returns>Whether a current entry exists.</returns>
        public bool MoveNext()
        {
            if (_unicodeScalar < int.MaxValue)
            {
                _value = _dictionary.GetNextValue(ref _unicodeScalar);
            }

            return _value is not null;
        }

        /// <inheritdoc/>
        readonly void IDisposable.Dispose()
        {
        }

        /// <inheritdoc/>
        void SC.IEnumerator.Reset() => _unicodeScalar = -1;

        /// <summary>Checks context for the nongeneric current-entry properties.</summary>
        /// <returns>The validated current pair.</returns>
        private readonly KeyValuePair<int, CharacterMetrics> GetCurrentEntry()
        {
            if (_value is not null)
            {
                return new(_unicodeScalar, _value);
            }

            throw new InvalidOperationException(CharacterMetricsDictionaryResources.Enumerator_VerifyContext);
        }
    }
}

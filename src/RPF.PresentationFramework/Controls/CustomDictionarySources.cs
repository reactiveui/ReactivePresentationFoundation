// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/CustomDictionarySources.cs.
using System.Collections;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>
/// The collection of the locations of custom dictionaries: file paths, UNC paths, relative paths and pack URIs. Adding a location that is
/// already in the collection leaves the collection as it is, and inserting it fails, as in WPF. Every change has the spell checker read the dictionaries again.
/// </summary>
internal sealed class CustomDictionarySources : IList<Uri>, IList
{
    /// <summary>The scheme of pack URIs.</summary>
    private const string PackScheme = "pack";

    /// <summary>The locations.</summary>
    private readonly List<Uri> _uriList = [];

    /// <summary>The control whose spell checker is told about changes.</summary>
    private readonly TextBoxBase _owner;

    /// <summary>Initializes a new instance of the <see cref="CustomDictionarySources"/> class.</summary>
    /// <param name="owner">The control whose spell checker is told about changes.</param>
    internal CustomDictionarySources(TextBoxBase owner) => _owner = owner;

    /// <inheritdoc/>
    int ICollection<Uri>.Count => _uriList.Count;

    /// <inheritdoc/>
    bool ICollection<Uri>.IsReadOnly => false;

    /// <inheritdoc/>
    int ICollection.Count => _uriList.Count;

    /// <inheritdoc/>
    bool ICollection.IsSynchronized => false;

    /// <inheritdoc/>
    object ICollection.SyncRoot => ((ICollection)_uriList).SyncRoot;

    /// <inheritdoc/>
    bool IList.IsFixedSize => false;

    /// <inheritdoc/>
    bool IList.IsReadOnly => false;

    /// <inheritdoc/>
    object? IList.this[int index]
    {
        get => _uriList[index];
        set => ((IList<Uri>)this)[index] = ConvertToUri(value);
    }

    /// <inheritdoc/>
    Uri IList<Uri>.this[int index]
    {
        get => _uriList[index];
        set
        {
            ValidateUri(value);
            _uriList[index] = value;
            _owner.NotifySpellDictionariesChanged();
        }
    }

    /// <inheritdoc/>
    public IEnumerator<Uri> GetEnumerator() => _uriList.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    int IList<Uri>.IndexOf(Uri item) => _uriList.IndexOf(item);

    /// <inheritdoc/>
    void IList<Uri>.Insert(int index, Uri item)
    {
        if (_uriList.Contains(item))
        {
            throw new ArgumentException("The custom dictionary location is already in the collection.", nameof(item));
        }

        ValidateUri(item);
        _uriList.Insert(index, item);
        _owner.NotifySpellDictionariesChanged();
    }

    /// <inheritdoc/>
    void IList<Uri>.RemoveAt(int index)
    {
        _uriList.RemoveAt(index);
        _owner.NotifySpellDictionariesChanged();
    }

    /// <inheritdoc/>
    void ICollection<Uri>.Add(Uri item)
    {
        ValidateUri(item);
        if (!_uriList.Contains(item))
        {
            _uriList.Add(item);
        }

        _owner.NotifySpellDictionariesChanged();
    }

    /// <inheritdoc/>
    void ICollection<Uri>.Clear()
    {
        _uriList.Clear();
        _owner.NotifySpellDictionariesChanged();
    }

    /// <inheritdoc/>
    bool ICollection<Uri>.Contains(Uri item) => _uriList.Contains(item);

    /// <inheritdoc/>
    void ICollection<Uri>.CopyTo(Uri[] array, int arrayIndex) => _uriList.CopyTo(array, arrayIndex);

    /// <inheritdoc/>
    bool ICollection<Uri>.Remove(Uri item)
    {
        var removed = _uriList.Remove(item);
        if (removed)
        {
            _owner.NotifySpellDictionariesChanged();
        }

        return removed;
    }

    /// <inheritdoc/>
    int IList.Add(object? value)
    {
        var uri = ConvertToUri(value);
        ((IList<Uri>)this).Add(uri);
        return _uriList.IndexOf(uri);
    }

    /// <inheritdoc/>
    void IList.Clear() => ((IList<Uri>)this).Clear();

    /// <inheritdoc/>
    bool IList.Contains(object? value) => ((IList)_uriList).Contains(value);

    /// <inheritdoc/>
    int IList.IndexOf(object? value) => ((IList)_uriList).IndexOf(value);

    /// <inheritdoc/>
    void IList.Insert(int index, object? value) => ((IList<Uri>)this).Insert(index, ConvertToUri(value));

    /// <inheritdoc/>
    void IList.Remove(object? value) => ((IList<Uri>)this).Remove(ConvertToUri(value));

    /// <inheritdoc/>
    void IList.RemoveAt(int index) => ((IList<Uri>)this).RemoveAt(index);

    /// <inheritdoc/>
    void ICollection.CopyTo(Array array, int index) => ((ICollection)_uriList).CopyTo(array, index);

    /// <summary>Checks that a location is of a supported kind: a local path, a relative path, a UNC path or a pack URI.</summary>
    /// <param name="item">The location.</param>
    private static void ValidateUri(Uri item)
    {
        if (item is null)
        {
            throw new ArgumentException("A custom dictionary location cannot be null.");
        }

        if (!item.IsAbsoluteUri || item.IsUnc || item.IsFile || string.Equals(item.Scheme, PackScheme, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw new NotSupportedException("Only local paths, relative paths, UNC paths and pack URIs are supported as custom dictionary locations.");
    }

    /// <summary>Converts a value of the non-generic list to a location.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The location.</returns>
    private static Uri ConvertToUri(object? value) => (Uri)value!;
}

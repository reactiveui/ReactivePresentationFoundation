// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.CollectionViewTypeRegistryAot.Tests;

/// <summary>A value-type list for testing nullable boxing in source registration.</summary>
internal readonly record struct NullableList : IList
{
    /// <inheritdoc/>
    public bool IsFixedSize => false;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    public int Count => 0;

    /// <inheritdoc/>
    public bool IsSynchronized => false;

    /// <inheritdoc/>
    public object SyncRoot => throw new NotSupportedException();

    /// <inheritdoc/>
    public object? this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    /// <inheritdoc/>
    public int Add(object? value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void Clear() => throw new NotSupportedException();

    /// <inheritdoc/>
    public bool Contains(object? value) => false;

    /// <inheritdoc/>
    public int IndexOf(object? value) => -1;

    /// <inheritdoc/>
    public void Insert(int index, object? value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void Remove(object? value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void RemoveAt(int index) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void CopyTo(Array array, int index) => throw new NotSupportedException();

    /// <inheritdoc/>
    public IEnumerator GetEnumerator() => Array.Empty<object>().GetEnumerator();
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Data/ParameterCollection.cs.

namespace System.Windows.Data;

/// <summary>Holds the constructor or method arguments of an <see cref="ObjectDataProvider"/> and reports every change.</summary>
internal sealed class ObjectDataProviderParameters : Collection<object>, IList
{
    /// <summary>The message of the exception that a read-only parameter collection throws.</summary>
    private const string NotInUseMessage = "ConstructorParameters cannot be changed because ObjectDataProvider is using user-assigned ObjectInstance.";

    /// <summary>Receives a notification after each change.</summary>
    private readonly Action<ObjectDataProviderParameters> _changed;

    /// <summary>Stores whether changes are refused.</summary>
    private bool _isReadOnly;

    /// <summary>Initializes a new instance of the <see cref="ObjectDataProviderParameters"/> class.</summary>
    /// <param name="changed">The callback that runs after each change.</param>
    internal ObjectDataProviderParameters(Action<ObjectDataProviderParameters> changed) => _changed = changed;

    /// <summary>Gets a value indicating whether the collection refuses changes.</summary>
    bool IList.IsReadOnly => _isReadOnly;

    /// <summary>Gets a value indicating whether the collection has a fixed size.</summary>
    bool IList.IsFixedSize => _isReadOnly;

    /// <summary>Allows or refuses changes made through the collection interface.</summary>
    /// <param name="isReadOnly">Whether changes are refused.</param>
    internal void SetReadOnly(bool isReadOnly) => _isReadOnly = isReadOnly;

    /// <summary>Empties the collection without checking the read-only state and without notifying.</summary>
    internal void ClearInternal() => base.ClearItems();

    /// <summary>Removes all items and reports the change.</summary>
    protected override void ClearItems()
    {
        CheckReadOnly();
        base.ClearItems();
        _changed(this);
    }

    /// <summary>Inserts an item and reports the change.</summary>
    /// <param name="index">The position of the new item.</param>
    /// <param name="item">The item to insert.</param>
    protected override void InsertItem(int index, object item)
    {
        CheckReadOnly();
        base.InsertItem(index, item);
        _changed(this);
    }

    /// <summary>Removes an item and reports the change.</summary>
    /// <param name="index">The position of the item.</param>
    protected override void RemoveItem(int index)
    {
        CheckReadOnly();
        base.RemoveItem(index);
        _changed(this);
    }

    /// <summary>Replaces an item and reports the change.</summary>
    /// <param name="index">The position of the item.</param>
    /// <param name="item">The new item.</param>
    protected override void SetItem(int index, object item)
    {
        CheckReadOnly();
        base.SetItem(index, item);
        _changed(this);
    }

    /// <summary>Refuses the change when the collection is read-only.</summary>
    private void CheckReadOnly()
    {
        if (!_isReadOnly)
        {
            return;
        }

        throw new InvalidOperationException(NotInUseMessage);
    }
}

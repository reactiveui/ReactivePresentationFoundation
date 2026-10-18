// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.ComponentModel;

#nullable disable annotations

/// <summary>Defines editing operations supported by a collection view.</summary>
public interface IEditableCollectionView
{
    /// <summary>Gets or sets the position of the new item placeholder.</summary>
    NewItemPlaceholderPosition NewItemPlaceholderPosition { get; set; }

    /// <summary>Gets whether the view supports adding a new item.</summary>
    bool CanAddNew { get; }

    /// <summary>Gets whether an add transaction is in progress.</summary>
    bool IsAddingNew { get; }

    /// <summary>Gets the item in the current add transaction, or null.</summary>
    object CurrentAddItem { get; }

    /// <summary>Gets whether the view supports removing an item.</summary>
    bool CanRemove { get; }

    /// <summary>Gets whether the pending edit can be canceled.</summary>
    bool CanCancelEdit { get; }

    /// <summary>Gets whether an editing transaction is in progress.</summary>
    bool IsEditingItem { get; }

    /// <summary>Gets the item in the current editing transaction, or null.</summary>
    object CurrentEditItem { get; }

    /// <summary>Begins an add transaction and returns the new item.</summary>
    /// <returns>The new item.</returns>
    object AddNew();

    /// <summary>Commits the current add transaction.</summary>
    void CommitNew();

    /// <summary>Cancels the current add transaction.</summary>
    void CancelNew();

    /// <summary>Removes the item at the given view index.</summary>
    /// <param name="index">The index in the view.</param>
    void RemoveAt(int index);

    /// <summary>Removes the given item.</summary>
    /// <param name="item">The item to remove.</param>
    void Remove(object item);

    /// <summary>Begins an editing transaction on the given item.</summary>
    /// <param name="item">The item to edit.</param>
    void EditItem(object item);

    /// <summary>Commits the current editing transaction.</summary>
    void CommitEdit();

    /// <summary>Cancels the current editing transaction.</summary>
    void CancelEdit();
}

#nullable restore annotations

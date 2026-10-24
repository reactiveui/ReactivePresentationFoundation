// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Forwards editing capabilities exposed by an application view.</summary>
#nullable disable annotations
internal sealed partial class CollectionViewProxy
{
    /// <inheritdoc/>
    NewItemPlaceholderPosition IEditableCollectionView.NewItemPlaceholderPosition
    {
        get => (ProxiedView as IEditableCollectionView)?.NewItemPlaceholderPosition ?? NewItemPlaceholderPosition.None;
        set => GetEditableView(nameof(IEditableCollectionView.NewItemPlaceholderPosition)).NewItemPlaceholderPosition = value;
    }

    /// <inheritdoc/>
    bool IEditableCollectionView.CanAddNew => (ProxiedView as IEditableCollectionView)?.CanAddNew == true;

    /// <inheritdoc/>
    bool IEditableCollectionView.IsAddingNew => (ProxiedView as IEditableCollectionView)?.IsAddingNew == true;

    /// <inheritdoc/>
    object IEditableCollectionView.CurrentAddItem => (ProxiedView as IEditableCollectionView)?.CurrentAddItem;

    /// <inheritdoc/>
    bool IEditableCollectionView.CanRemove => (ProxiedView as IEditableCollectionView)?.CanRemove == true;

    /// <inheritdoc/>
    bool IEditableCollectionView.CanCancelEdit => (ProxiedView as IEditableCollectionView)?.CanCancelEdit == true;

    /// <inheritdoc/>
    bool IEditableCollectionView.IsEditingItem => (ProxiedView as IEditableCollectionView)?.IsEditingItem == true;

    /// <inheritdoc/>
    object IEditableCollectionView.CurrentEditItem => (ProxiedView as IEditableCollectionView)?.CurrentEditItem;

    /// <inheritdoc/>
    bool IEditableCollectionViewAddNewItem.CanAddNewItem => (ProxiedView as IEditableCollectionViewAddNewItem)?.CanAddNewItem == true;

    /// <inheritdoc/>
    object IEditableCollectionView.AddNew() => GetEditableView(nameof(IEditableCollectionView.AddNew)).AddNew();

    /// <inheritdoc/>
    void IEditableCollectionView.CommitNew() => GetEditableView(nameof(IEditableCollectionView.CommitNew)).CommitNew();

    /// <inheritdoc/>
    void IEditableCollectionView.CancelNew() => GetEditableView(nameof(IEditableCollectionView.CancelNew)).CancelNew();

    /// <inheritdoc/>
    void IEditableCollectionView.RemoveAt(int index) => GetEditableView(nameof(IEditableCollectionView.RemoveAt)).RemoveAt(index);

    /// <inheritdoc/>
    void IEditableCollectionView.Remove(object item) => GetEditableView(nameof(IEditableCollectionView.Remove)).Remove(item);

    /// <inheritdoc/>
    void IEditableCollectionView.EditItem(object item) => GetEditableView(nameof(IEditableCollectionView.EditItem)).EditItem(item);

    /// <inheritdoc/>
    void IEditableCollectionView.CommitEdit() => GetEditableView(nameof(IEditableCollectionView.CommitEdit)).CommitEdit();

    /// <inheritdoc/>
    void IEditableCollectionView.CancelEdit() => GetEditableView(nameof(IEditableCollectionView.CancelEdit)).CancelEdit();

    /// <inheritdoc/>
    object IEditableCollectionViewAddNewItem.AddNewItem(object newItem) =>
        (ProxiedView as IEditableCollectionViewAddNewItem ?? throw UnsupportedMember(nameof(IEditableCollectionViewAddNewItem.AddNewItem))).AddNewItem(newItem);

    /// <summary>Creates the canonical unsupported view-operation error.</summary>
    /// <param name="member">The requested operation.</param>
    /// <returns>The operation error.</returns>
    private static InvalidOperationException UnsupportedMember(string member) => new($"'{member}' is not allowed for this view.");

    /// <summary>Gets the original editing interface or rejects the requested mutation.</summary>
    /// <param name="member">The requested editing operation.</param>
    /// <returns>The supported original editing interface.</returns>
    private IEditableCollectionView GetEditableView(string member) => ProxiedView as IEditableCollectionView ?? throw UnsupportedMember(member);
}
#nullable restore annotations

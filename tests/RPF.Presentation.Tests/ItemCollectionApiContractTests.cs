// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks the canonical public collection-view surface rather than inherited generic collection conveniences.</summary>
public sealed class ItemCollectionApiContractTests
{
    /// <summary>The exact native interface set from the retained API340 snapshots.</summary>
    private static readonly Type[] NativeInterfaces =
    [
        typeof(ICollection), typeof(IEnumerable), typeof(IList), typeof(INotifyCollectionChanged),
        typeof(ICollectionView), typeof(ICollectionViewLiveShaping), typeof(IEditableCollectionView),
        typeof(IEditableCollectionViewAddNewItem), typeof(IItemProperties), typeof(INotifyPropertyChanged), typeof(IWeakEventListener),
    ];

    /// <summary>The actual base and inherited API match the native declaration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseInterfacesAndEnumerationAreCanonical()
    {
        var type = typeof(ItemCollection);
        await Assert.That(type.BaseType).IsEqualTo(typeof(CollectionView));
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(NativeInterfaces.Length);
        foreach (var contract in NativeInterfaces)
        {
            await Assert.That(contract.IsAssignableFrom(type)).IsTrue();
        }

        await Assert.That(typeof(IEnumerable<object>).IsAssignableFrom(type)).IsFalse();
        await Assert.That(type.GetEvent(nameof(INotifyCollectionChanged.CollectionChanged), BindingFlags.Instance | BindingFlags.Public)).IsNull();
        await Assert.That(type.GetMethod("Move", BindingFlags.Instance | BindingFlags.Public)).IsNull();
        await Assert.That(type.GetMethod("GetEnumerator", BindingFlags.Instance | BindingFlags.Public)).IsNull();
        var enumerator = type.GetMethod("GetEnumerator", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
        await Assert.That(enumerator.IsFamily && enumerator.IsVirtual && !enumerator.IsFinal).IsTrue();
        await Assert.That(enumerator.ReturnType).IsEqualTo(typeof(IEnumerator));
        await Assert.That(type.GetProperty(nameof(CollectionView.Culture))!.DeclaringType).IsEqualTo(typeof(CollectionView));
        await Assert.That(type.GetMethod(nameof(CollectionView.Refresh))!.DeclaringType).IsEqualTo(typeof(CollectionView));
        var propertyChanged = type.GetMethod("OnPropertyChanged", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await Assert.That(propertyChanged.GetParameters()[0].Name).IsEqualTo("e");
        var setCurrent = type.GetMethod("SetCurrent", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(object), typeof(int), typeof(int)])!;
        await Assert.That(setCurrent.GetParameters()[^1].Name).IsEqualTo("count");
    }

    /// <summary>Native public mutation members occupy the implicit interface slots and retain their native parameter names.</summary>
    /// <param name="contract">The implementing contract.</param>
    /// <param name="member">The public member name.</param>
    /// <param name="parameters">The ordered native parameter names.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(IList), nameof(ItemCollection.Add), "newItem")]
    [Arguments(typeof(IList), nameof(ItemCollection.Clear), "")]
    [Arguments(typeof(IList), nameof(ItemCollection.Insert), "insertIndex|insertItem")]
    [Arguments(typeof(IList), nameof(ItemCollection.Remove), "removeItem")]
    [Arguments(typeof(IList), nameof(ItemCollection.RemoveAt), "removeIndex")]
    [Arguments(typeof(ICollection), nameof(ItemCollection.CopyTo), "array|index")]
    public async Task PublicMutationSlotsMatchNative(Type contract, string member, string parameters)
    {
        var type = typeof(ItemCollection);
        var method = type.GetMethod(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)!;
        var names = new List<string>();
        foreach (var parameter in method.GetParameters())
        {
            names.Add(parameter.Name!);
        }

        var mapped = false;
        foreach (var target in type.GetInterfaceMap(contract).TargetMethods)
        {
            mapped |= target == method;
        }

        await Assert.That(method.IsVirtual && method.IsFinal && method.IsPublic).IsTrue();
        await Assert.That(string.Join('|', names)).IsEqualTo(parameters);
        await Assert.That(mapped).IsTrue();
    }

    /// <summary>Sync-root availability follows native direct-storage creation and source-mode rejection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SynchronizationAndLegacyWeakListenerFollowNativeDefaults()
    {
        var owner = new ItemsControl();
        var collection = (ICollection)owner.Items;
        await Assert.That(collection.IsSynchronized).IsFalse();
        await Assert.That(() => collection.SyncRoot).Throws<NullReferenceException>();
        owner.Items.CopyTo(Array.Empty<object>(), int.MaxValue);
        _ = owner.Items.Add(nameof(SynchronizationAndLegacyWeakListenerFollowNativeDefaults));
        var root = collection.SyncRoot;
        await Assert.That(root.GetType()).IsEqualTo(typeof(object));
        await Assert.That(collection.SyncRoot).IsSameReferenceAs(root);
        await Assert.That(((IWeakEventListener)owner.Items).ReceiveWeakEvent(typeof(object), owner, EventArgs.Empty)).IsFalse();
        owner.Items.Clear();
        owner.ItemsSource = Array.Empty<object>();
        await Assert.That(() => collection.SyncRoot).Throws<NotSupportedException>();
    }

    /// <summary>Local storage cannot expose editable capabilities that belong to a real editable source view.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalItemsRejectEditableViewOperations()
    {
        var owner = new ItemsControl();
        var editable = (IEditableCollectionView)owner.Items;
        var addNew = (IEditableCollectionViewAddNewItem)owner.Items;
        _ = owner.Items.Add(nameof(LocalItemsRejectEditableViewOperations));
        await Assert.That(editable.CanAddNew || editable.CanRemove || addNew.CanAddNewItem).IsFalse();
        await Assert.That(() => editable.AddNew()).Throws<InvalidOperationException>();
        await Assert.That(() => addNew.AddNewItem(new())).Throws<InvalidOperationException>();
        await Assert.That(owner.Items.Count).IsEqualTo(1);
    }

    /// <summary>Inherited culture starts unset and publishes reference changes without requesting a refresh.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CultureChangesDoNotRefreshOrMoveCurrency()
    {
        List<CollectionView> views =
        [
            new(Array.Empty<object>()), new ListCollectionView(new ArrayList()), new ItemsControl().Items,
        ];
        foreach (var view in views)
        {
            var initiallyUnset = view.Culture is null;
            view.Refresh();
            var changes = 0;
            var resets = 0;
            var currency = 0;
            ((INotifyPropertyChanged)view).PropertyChanged += (_, args) => changes += args.PropertyName == nameof(CollectionView.Culture) ? 1 : 0;
            ((INotifyCollectionChanged)view).CollectionChanged += (_, _) => resets++;
            view.CurrentChanged += (_, _) => currency++;
            view.Culture = new("fr-FR");
            var sameName = new CultureInfo("fr-FR");
            view.Culture = sameName;
            view.Culture = sameName;
            await Assert.That(initiallyUnset).IsTrue();
            const int expectedChanges = 2;
            await Assert.That(changes).IsEqualTo(expectedChanges);
            await Assert.That(resets + currency).IsEqualTo(0);
            await Assert.That(view.NeedsRefresh).IsFalse();
        }
    }

    /// <summary>Unset native culture still permits numeric item and declarative group comparisons.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsetCultureSupportsNumericAndGroupSorting()
    {
        const int larger = 2;
        var view = new ListCollectionView(new ArrayList { larger, 1 });
        view.SortDescriptions.Add(new(string.Empty, ListSortDirection.Ascending));
        await Assert.That(view.GetItemAt(0)).IsEqualTo(1);
        var grouping = new PropertyGroupDescription(string.Empty);
        grouping.SortDescriptions.Add(new(nameof(CollectionViewGroup.Name), ListSortDirection.Ascending));
        view.GroupDescriptions.Add(grouping);
        await Assert.That(view.Groups!.Count).IsEqualTo(larger);
        await Assert.That(((CollectionViewGroup)view.Groups[0]).Name).IsEqualTo(1);
        await Assert.That(view.Culture is null).IsTrue();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using RPF;

namespace RPF.CollectionViewTypeRegistryAot.Tests;

/// <summary>Checks trim-safe list filtering without the WPF reflection fallback.</summary>
public sealed class BindingListFilterRegistryTests
{
    /// <summary>Requires exact registrations and calls the registered operation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredFilterAppliesAndCanBeReplaced()
    {
        var list = new RegisteredList();
        var unknown = new UnregisteredList();
        await Assert.That(() => BindingListFilterRegistry.ApplyFilter(unknown, "a")).Throws<InvalidOperationException>();
        await Assert.That(static () => BindingListFilterRegistry.Register<RegisteredList>(null!)).Throws<ArgumentNullException>();

        BindingListFilterRegistry.Register<RegisteredList>(static (target, filter) => target.ApplySafe(filter));
        BindingListFilterRegistry.ApplyFilter(list, "first");
        await Assert.That(list.Filter).IsEqualTo("first");
        await Assert.That(list.SetterCalls).IsEqualTo(0);
        BindingListFilterRegistry.Register<RegisteredList>(static (target, filter) => target.ApplySafe($"replacement:{filter}"));
        BindingListFilterRegistry.ApplyFilter(list, "second");
        await Assert.That(list.Filter).IsEqualTo("replacement:second");
        await Assert.That(() => BindingListFilterRegistry.ApplyFilter(unknown, "a")).Throws<InvalidOperationException>();
    }

    /// <summary>A list with a separately supplied trim-safe filter operation.</summary>
    public sealed class RegisteredList : FilterList;

    /// <summary>A distinct list that must not use another type's registration.</summary>
    public sealed class UnregisteredList : FilterList;

    /// <summary>Implements the binding-list view contract for the registered path.</summary>
    public class FilterList : ArrayList, IBindingListView
    {
        /// <summary>Stores the current filter independently of reflection.</summary>
        private string? _filter;

        /// <inheritdoc/>
        public event ListChangedEventHandler? ListChanged { add { } remove { } }

        /// <inheritdoc/>
        public bool AllowEdit => false;

        /// <inheritdoc/>
        public bool AllowNew => false;

        /// <inheritdoc/>
        public bool AllowRemove => false;

        /// <inheritdoc/>
        public bool SupportsChangeNotification => false;

        /// <inheritdoc/>
        public bool SupportsSearching => false;

        /// <inheritdoc/>
        public bool SupportsSorting => false;

        /// <inheritdoc/>
        public bool IsSorted => false;

        /// <inheritdoc/>
        public PropertyDescriptor? SortProperty => null;

        /// <inheritdoc/>
        public ListSortDirection SortDirection => ListSortDirection.Ascending;

        /// <summary>Gets the number of calls through the annotated interface setter.</summary>
        public int SetterCalls { get; private set; }

        /// <inheritdoc/>
        public string? Filter
        {
            get => _filter;
            [RequiresUnreferencedCode("The interface setter may inspect trimmed item properties.")]
            set
            {
                SetterCalls++;
                _filter = value;
            }
        }

        /// <inheritdoc/>
        public bool SupportsAdvancedSorting => false;

        /// <inheritdoc/>
        public bool SupportsFiltering => true;

        /// <inheritdoc/>
        public ListSortDescriptionCollection SortDescriptions => new([]);

        /// <inheritdoc/>
        public void ApplySort(ListSortDescriptionCollection sorts) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void ApplySort(PropertyDescriptor property, ListSortDirection direction) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void AddIndex(PropertyDescriptor property) { }

        /// <inheritdoc/>
        public object AddNew() => throw new NotSupportedException();

        /// <inheritdoc/>
        public int Find(PropertyDescriptor property, object key) => -1;

        /// <inheritdoc/>
        public void RemoveIndex(PropertyDescriptor property) { }

        /// <inheritdoc/>
        public void RemoveSort() { }

        /// <inheritdoc/>
        public void RemoveFilter() => ApplySafe(string.Empty);

        /// <summary>Applies the filter without discovering item metadata.</summary>
        /// <param name="filter">The expression to retain.</param>
        public void ApplySafe(string filter) => SetFilter(filter);

        /// <summary>Writes the filter without the annotated interface setter.</summary>
        /// <param name="filter">The expression to retain.</param>
        private void SetFilter(string filter) => _filter = filter;
    }
}

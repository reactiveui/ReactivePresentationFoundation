// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Data;
using RPF;

namespace RPF.BindingListFilterIntegration.Tests;

/// <summary>Checks registered-only filtering through the actual collection view.</summary>
public sealed class BindingListFilterIntegrationTests
{
    /// <summary>Applies an explicit operation and removes the filter through the list contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionViewUsesRegisteredFilterAndRemovesIt()
    {
        await Assert.That(CollectionViewTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        var list = new FilterList();
        BindingListFilterRegistry.Register<FilterList>(static (target, filter) => target.ApplySafe(filter));
        var view = new BindingListCollectionView(list);
        await Assert.That(view.CanCustomFilter).IsTrue();
        view.CustomFilter = "active";
        await Assert.That(list.Filter).IsEqualTo("active");
        await Assert.That(list.SafeCalls).IsEqualTo(1);
        await Assert.That(list.SetterCalls).IsEqualTo(0);
        view.CustomFilter = null!;
        await Assert.That(list.RemoveCalls).IsEqualTo(1);
        await Assert.That(list.Filter).IsNull();
    }

    /// <summary>Records operations without using reflection to interpret the filter.</summary>
    public sealed class FilterList : ArrayList, IBindingListView
    {
        /// <summary>The current filter expression.</summary>
        private string? _filter;

        /// <inheritdoc/>
        public event ListChangedEventHandler? ListChanged { add { } remove { } }

        /// <summary>Gets the number of registered filter calls.</summary>
        public int SafeCalls { get; private set; }

        /// <summary>Gets the number of calls to the ordinary setter.</summary>
        public int SetterCalls { get; private set; }

        /// <summary>Gets the number of filter removals.</summary>
        public int RemoveCalls { get; private set; }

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
        public void RemoveFilter()
        {
            RemoveCalls++;
            _filter = null;
        }

        /// <summary>Applies the filter through the registered callback.</summary>
        /// <param name="filter">The filter expression.</param>
        public void ApplySafe(string filter)
        {
            SafeCalls++;
            _filter = filter;
        }
    }
}

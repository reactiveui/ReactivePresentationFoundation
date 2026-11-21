// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Data;
using RPF;

namespace RPF.DataGridPropertyRegistration.Tests;

/// <summary>Checks the default WPF-compatible binding-list filtering path.</summary>
public sealed class BindingListFilterBehaviorTests
{
    /// <summary>Ordinary execution still invokes the list setter and removes its filter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultFilterUsesListSetterAndRemoveFilter()
    {
        var list = new FilterList();
        BindingListFilterRegistry.Register<FilterList>(static (target, _) => target.RegisteredCalls++);
        var view = new BindingListCollectionView(list);
        await Assert.That(view.CanCustomFilter).IsTrue();
        view.CustomFilter = "active";
        await Assert.That(list.Filter).IsEqualTo("active");
        await Assert.That(list.SetterCalls).IsEqualTo(1);
        await Assert.That(list.RegisteredCalls).IsEqualTo(0);
        view.CustomFilter = null!;
        await Assert.That(list.RemoveCalls).IsEqualTo(1);
        await Assert.That(list.Filter).IsNull();
    }

    /// <summary>Records the filtering operations delegated by the collection view.</summary>
    public sealed class FilterList : BindingList<string>, IBindingListView
    {
        /// <summary>Stores the current filter.</summary>
        private string? _filter;

        /// <summary>Gets the calls to the ordinary setter.</summary>
        public int SetterCalls { get; private set; }

        /// <summary>Gets or sets the calls to the opt-in operation.</summary>
        public int RegisteredCalls { get; set; }

        /// <summary>Gets the calls to remove the filter.</summary>
        public int RemoveCalls { get; private set; }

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
        public void RemoveFilter()
        {
            RemoveCalls++;
            _filter = null;
        }
    }
}

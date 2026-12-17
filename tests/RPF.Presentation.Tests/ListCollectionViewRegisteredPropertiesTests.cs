// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using RPF;

namespace RPF.Presentation.Tests;

/// <summary>Exercises collection sorting and grouping without reflection fallback.</summary>
[NotInParallel]
public sealed class ListCollectionViewRegisteredPropertiesTests
{
    /// <summary>Framework group registration precedes reflection lookups and survives a registered-only transition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionSortedGroupsRemainAvailableInRegisteredOnlyMode()
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(SwitchName, out var enabled) ? enabled : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported;
        RuntimeTypeRegistration<Row>.RegisterConverter();
        try
        {
            foreach (var reflectionEnabled in (bool[])[true, false])
            {
                ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, reflectionEnabled);
                var view = new ListCollectionView(new ObservableCollection<Row>
                {
                    new() { Category = "B" },
                    new() { Category = "A" },
                });
                var groups = new PropertyGroupDescription(nameof(Row.Category));
                groups.SortDescriptions.Add(new(nameof(CollectionViewGroup.Name), ListSortDirection.Ascending));
                view.GroupDescriptions.Add(groups);
                var first = (CollectionViewGroup)view.Groups[0];
                await Assert.That(first.Name).IsEqualTo("A");
                await Assert.That(((CollectionViewGroup)view.Groups[1]).Name).IsEqualTo("B");
                await Assert.That(TypeDescriptor.GetProvider(first).IsRegisteredType(first.GetType())).IsTrue();
            }
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
        }
    }

    /// <summary>Registered item properties and framework group properties can be sorted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredItemsAndGroupsUsePropertyDescriptors()
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        const int SecondRank = 2;
        var previous = AppContext.TryGetSwitch(SwitchName, out var enabled) ? enabled : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported;
        ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, false);
        try
        {
            RuntimeTypeRegistration<Row>.RegisterConverter();
            RuntimeTypeRegistration<Details>.RegisterConverter();
            var first = new Row { Category = "B", Details = new() { Rank = SecondRank } };
            var second = new Row { Category = "A", Details = new() { Rank = 1 } };
            var source = new ObservableCollection<Row> { first, second };
            var view = new ListCollectionView(source);
            view.SortDescriptions.Add(new($"{nameof(Row.Details)}.{nameof(Details.Rank)}", ListSortDirection.Ascending));
            await Assert.That(view.GetItemAt(0)).IsSameReferenceAs(second);

            var groups = new PropertyGroupDescription(nameof(Row.Category));
            groups.SortDescriptions.Add(new(nameof(CollectionViewGroup.Name), ListSortDirection.Ascending));
            view.GroupDescriptions.Add(groups);
            await Assert.That(((CollectionViewGroup)view.Groups[0]).Name).IsEqualTo("A");
            await Assert.That(((CollectionViewGroup)view.Groups[1]).Name).IsEqualTo("B");
            source.Add(new Row { Category = "C", Details = new() { Rank = 1 } });
            await Assert.That(((CollectionViewGroup)view.Groups[SecondRank]).Name).IsEqualTo("C");
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
        }
    }

    /// <summary>A registered collection item.</summary>
    public sealed class Row
    {
        /// <summary>Gets or sets the grouping key.</summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>Gets or sets the nested sort data.</summary>
        public Details Details { get; set; } = new();
    }

    /// <summary>A registered nested sort object.</summary>
    public sealed class Details
    {
        /// <summary>Gets or sets the sort key.</summary>
        public int Rank { get; set; }
    }
}

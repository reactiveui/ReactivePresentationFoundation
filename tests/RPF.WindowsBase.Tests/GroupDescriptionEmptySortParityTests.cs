// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Globalization;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks WPF group comparer transitions for sort collection notifications.</summary>
/// <remarks>Expectations follow WPF source; native WPF was not executed.</remarks>
public sealed class GroupDescriptionEmptySortParityTests
{
    /// <summary>An empty collection reset keeps the active comparer and raises only sort notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyClearRetainsComparer()
    {
        var group = new Probe { CustomSort = Comparer.Default };
        var sorts = group.SortDescriptions;
        var notifications = new List<string?>();
        ((INotifyPropertyChanged)group).PropertyChanged += (_, args) => notifications.Add(args.PropertyName);
        sorts.Clear();
        var retained = group.CustomSort;
        var trace = string.Join(",", notifications);

        await Assert.That(retained).IsSameReferenceAs(Comparer.Default);
        await Assert.That(trace).IsEqualTo(nameof(GroupDescription.SortDescriptions));
        await Assert.That(sorts.Count).IsEqualTo(0);
    }

    /// <summary>A nonempty sort change clears the comparer before both owner notifications.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddingCriterionClearsComparerBeforeNotification()
    {
        var group = new Probe { CustomSort = Comparer.Default };
        var sorts = group.SortDescriptions;
        var notifications = new List<string?>();
        var callbacksSawAcceptedState = true;
        ((INotifyPropertyChanged)group).PropertyChanged += (_, args) =>
        {
            notifications.Add(args.PropertyName);
            callbacksSawAcceptedState &= group.CustomSort is null && sorts.Count == 1;
        };
        sorts.Add(new("Name", ListSortDirection.Ascending));
        var trace = string.Join(",", notifications);
        var result = group.CustomSort;

        await Assert.That(result).IsNull();
        await Assert.That(callbacksSawAcceptedState).IsTrue();
        await Assert.That(trace).IsEqualTo("CustomSort,SortDescriptions");
    }

    /// <summary>Reentrant removal sees an empty collection and preserves notification ordering.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantClearUsesCurrentCount()
    {
        var group = new Probe { CustomSort = Comparer.Default };
        var sorts = group.SortDescriptions;
        var notifications = new List<string?>();
        ((INotifyPropertyChanged)group).PropertyChanged += (_, args) =>
        {
            notifications.Add(args.PropertyName);
            if (args.PropertyName != nameof(GroupDescription.CustomSort))
            {
                return;
            }

            sorts.Clear();
        };
        sorts.Add(new("Name", ListSortDirection.Ascending));
        var trace = string.Join(",", notifications);
        var result = group.CustomSort;
        var count = sorts.Count;

        await Assert.That(result).IsNull();
        await Assert.That(count).IsEqualTo(0);
        await Assert.That(trace).IsEqualTo("CustomSort,SortDescriptions,SortDescriptions");
    }

    /// <summary>Provides a concrete WPF group description.</summary>
    private sealed class Probe : GroupDescription
    {
        /// <inheritdoc/>
#nullable disable annotations
        public override object GroupNameFromItem(object item, int level, CultureInfo culture) => item;
#nullable restore annotations
    }
}

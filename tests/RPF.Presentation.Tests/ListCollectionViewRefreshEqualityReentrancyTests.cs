// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

using System.Runtime.CompilerServices;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks source mutation during native Refresh currency equality.</summary>
[NotInParallel]
public sealed class ListCollectionViewRefreshEqualityReentrancyTests
{
    /// <summary>Retains a nested source addition and the native current item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RefreshEqualityAdditionRetainsNativeListAndCurrency()
    {
        // Captured against native WPF on .NET 10 and .NET 11.
        const string expected = "changing/equality/event=Add:2/inside=B,A,C;current=A@-1;dirty=False/event=Reset:-1/changed/after=B,A,C;current=A@1;dirty=False";
        await Assert.That(Capture()).IsEqualTo(expected);
    }

    /// <summary>Captures a one-shot addition during post-sort equality restoration.</summary>
    /// <returns>The native observable trace.</returns>
    private static string Capture()
    {
        const int refreshedRank = 2;
        const int addedRank = 3;
        var failure = new EqualityFailure();
        var first = new Row("A", 0, failure);
        var second = new Row("B", 1, failure);
        var source = new ObservableCollection<Row> { first, second };
        var view = new ListCollectionView(source) { CustomSort = new RankComparer(failure) };
        _ = view.MoveCurrentToPosition(0);
        var trace = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, change) => trace.Add($"event={change.Action}:{change.NewStartingIndex}");
        view.CurrentChanging += (_, _) => trace.Add("changing");
        view.CurrentChanged += (_, _) => trace.Add("changed");
        first.Rank = refreshedRank;
        failure.Callback = () =>
        {
            trace.Add("equality");
            source.Add(new("C", addedRank, failure));
            trace.Add($"inside={State(view)}");
        };
        failure.ArmOnComparison = true;
        view.Refresh();
        trace.Add($"after={State(view)}");
        return string.Join('/', trace);
    }

    /// <summary>Formats reference identities and numeric currency.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The current projection and currency.</returns>
    private static string State(ListCollectionView view)
    {
        var names = new List<string>();
        foreach (Row row in view)
        {
            names.Add(row.Name);
        }

        return $"{string.Join(',', names)};current={(view.CurrentItem as Row)?.Name ?? "null"}@{view.CurrentPosition};dirty={view.NeedsRefresh}";
    }

    /// <summary>Arms equality only after the two-item sort completes its comparison.</summary>
    private sealed class EqualityFailure
    {
        /// <summary>Gets or sets the one-shot source mutation.</summary>
        public Action? Callback { get; set; }

        /// <summary>Gets or sets whether the next sort comparison arms the failure.</summary>
        public bool ArmOnComparison { get; set; }

        /// <summary>Gets or sets whether the next equality callback throws.</summary>
        public bool ThrowOnEquality { get; set; }

        /// <summary>Invokes the one-shot application equality callback.</summary>
        internal void OnEquality()
        {
            if (!ThrowOnEquality)
            {
                return;
            }

            ThrowOnEquality = false;
            Callback?.Invoke();
        }
    }

    /// <summary>Sorts ranks and arms the currency lookup failure after sorting.</summary>
    /// <param name="failure">The equality callback state.</param>
    private sealed class RankComparer(EqualityFailure failure) : IComparer
    {
        /// <inheritdoc/>
        public int Compare(object? x, object? y)
        {
            var comparison = ((Row)x!).Rank.CompareTo(((Row)y!).Rank);
            if (failure.ArmOnComparison)
            {
                failure.ArmOnComparison = false;
                failure.ThrowOnEquality = true;
            }

            return comparison;
        }
    }

    /// <summary>Separates silent key changes from explicit live notifications.</summary>
    /// <param name="name">The reference identity.</param>
    /// <param name="rank">The initial sort key.</param>
    /// <param name="failure">The equality callback state.</param>
    private sealed class Row(string name, int rank, EqualityFailure failure)
    {
        /// <summary>Gets the reference identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the silently changed key.</summary>
        public int Rank { get; set; } = rank;

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            failure.OnEquality();
            return ReferenceEquals(this, obj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => RuntimeHelpers.GetHashCode(this);
    }
}

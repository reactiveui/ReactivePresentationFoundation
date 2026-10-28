// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Checks recovery after native Refresh currency equality fails.</summary>
[NotInParallel]
public sealed class ListCollectionViewRefreshEqualityExceptionTests
{
    /// <summary>Retains the rebuilt local list after equality throws and checks later source and live changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RefreshEqualityFailureRetainsNativeListAndCurrency()
    {
        // Captured against native WPF on .NET 10 and .NET 11.
        const string expected = "before=A,B;current=A@0/throws=equals-failure/failed-refresh=B,A;current=A@-1/event=Replace:1>1/replace=B,C;current=A@-1/event=Move:0>1/live-change=C,B;current=A@-1";
        await Assert.That(Capture()).IsEqualTo(expected);
    }

    /// <summary>Captures the failed Refresh and subsequent recovery without refreshing away its state.</summary>
    /// <returns>The native observable trace.</returns>
    private static string Capture()
    {
        const int refreshedRank = 2;
        const int replacementRank = 3;
        const int finalRank = 4;
        var failure = new EqualityFailure();
        var first = new Row("A", 0, failure);
        var second = new Row("B", 1, failure);
        var source = new ObservableCollection<Row> { first, second };
        var view = new ListCollectionView(source) { CustomSort = new RankComparer(failure) };
        view.LiveSortingProperties.Add(nameof(Row.Rank));
        view.IsLiveSorting = true;
        _ = view.MoveCurrentTo(first);
        var trace = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, change) =>
            trace.Add($"event={change.Action}:{change.OldStartingIndex}>{change.NewStartingIndex}");
        trace.Add($"before={State(view)}");
        first.Rank = refreshedRank;
        failure.ArmOnComparison = true;
        try
        {
            view.Refresh();
        }
        catch (InvalidOperationException exception) when (ReferenceEquals(exception, failure.Exception))
        {
            trace.Add($"throws={exception.Message}");
        }

        failure.ThrowOnEquality = false;
        trace.Add($"failed-refresh={State(view)}");
        source[0] = new("C", replacementRank, failure);
        trace.Add($"replace={State(view)}");
        second.Rank = finalRank;
        second.NotifyRankChanged();
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
        trace.Add($"live-change={State(view)}");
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

        return $"{string.Join(',', names)};current={(view.CurrentItem as Row)?.Name ?? "null"}@{view.CurrentPosition}";
    }

    /// <summary>Arms equality only after the two-item sort completes its comparison.</summary>
    private sealed class EqualityFailure
    {
        /// <summary>Gets the exact application exception.</summary>
        public InvalidOperationException Exception { get; } = new("equals-failure");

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
            throw Exception;
        }
    }

    /// <summary>Sorts ranks and arms the currency lookup failure after sorting.</summary>
    /// <param name="failure">The callback failure state.</param>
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
    /// <param name="failure">The callback failure state.</param>
    private sealed class Row(string name, int rank, EqualityFailure failure) : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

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

        /// <summary>Publishes the explicit live change after source replacement.</summary>
        public void NotifyRankChanged() => PropertyChanged?.Invoke(this, new(nameof(Rank)));
    }
}

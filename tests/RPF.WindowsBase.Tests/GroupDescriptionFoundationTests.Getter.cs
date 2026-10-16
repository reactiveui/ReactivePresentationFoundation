// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace RPF.WindowsBase.Tests;

/// <summary>Preserves the observed accepted-association behavior at the first sort getter's real callback boundary.</summary>
public sealed partial class GroupDescriptionFoundationTests
{
    /// <summary>A callback reset makes the outer getter return its current null field rather than a stale captured list.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Maintainability", "CA1508", Justification = "The first getter's virtual callback assigns the captured association before these assertions.")]
    public Task FirstSortGetterResetReturnsNullWithoutRestoringDetachedAssociation()
    {
        var probe = new Probe();
        var comparer = new ForbiddenComparer();
        var entered = false;
        SortDescriptionCollection? during = null;
        PropertyChangedEventHandler handler = (_, e) =>
        {
            if (entered || e?.PropertyName != SortsProperty)
            {
                return;
            }

            entered = true;
            during = probe.SortDescriptions;
            probe.CustomSort = comparer;
        };
        ((INotifyPropertyChanged)probe).PropertyChanged += handler;
        var returned = probe.SortDescriptions;
        ((INotifyPropertyChanged)probe).PropertyChanged -= handler;
        Require(entered && during is not null && returned is null, "The real callback sampled an accepted association, then reset the field before the outer getter returned null.");
        Require(ReferenceEquals(probe.CustomSort, comparer) && !probe.ShouldSerializeSortDescriptions(), "The nested comparer is accepted while the current association remains absent.");
        Require(probe.Published.SequenceEqual([SortsProperty, SortsProperty, ComparerProperty]), "Creation, reset and comparer notifications retain their original order.");
        var next = probe.SortDescriptions;
        Require(next is not null && !ReferenceEquals(during, next) && next.Count == 0, "The next getter creates a distinct empty current association instead of restoring the escaped old list.");
        Require(ReferenceEquals(probe.CustomSort, comparer) && comparer.Calls == 0, "Recreating empty criteria neither clears nor calls the accepted comparer.");
        Require(probe.Published.SequenceEqual([SortsProperty, SortsProperty, ComparerProperty, SortsProperty]), "Only the new association adds another notification.");
        return Task.CompletedTask;
    }

    /// <summary>Nested reads see the already accepted association and do not recursively publish initialization.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Maintainability", "CA1508", Justification = "The virtual initialization callback assigns both captured nested results before comparison.")]
    public Task FirstSortGetterNestedReadsReturnSameAcceptedAssociation()
    {
        var probe = new Probe();
        var entered = false;
        SortDescriptionCollection? nested = null;
        SortDescriptionCollection? repeated = null;
        PropertyChangedEventHandler handler = (_, e) =>
        {
            if (entered || e?.PropertyName != SortsProperty)
            {
                return;
            }

            entered = true;
            nested = probe.SortDescriptions;
            repeated = probe.SortDescriptions;
        };
        ((INotifyPropertyChanged)probe).PropertyChanged += handler;
        var returned = probe.SortDescriptions;
        ((INotifyPropertyChanged)probe).PropertyChanged -= handler;
        Require(
            entered && nested is not null && ReferenceEquals(nested, repeated) && ReferenceEquals(nested, returned),
            "Both bounded nested reads and the outer getter return the same nonnull accepted association.");
        Require(ReferenceEquals(returned, probe.SortDescriptions) && returned.Count == 0, "The following read retains that exact empty association.");
        Require(probe.Published.SequenceEqual([SortsProperty]), "Nested and repeated reads do not publish another creation notification.");
        return Task.CompletedTask;
    }

    /// <summary>An initialization callback error propagates without discarding the association or replaying its notification.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task FirstSortGetterNotificationErrorLeavesAcceptedAssociationWithoutRepeatNotification()
    {
        var probe = new Probe();
        var expected = new InvalidOperationException("first sort getter");
        var entered = false;
        PropertyChangedEventHandler handler = (_, e) =>
        {
            if (entered || e?.PropertyName != SortsProperty)
            {
                return;
            }

            entered = true;
            throw expected;
        };
        ((INotifyPropertyChanged)probe).PropertyChanged += handler;
        SortDescriptionCollection? returned = null;
        var caught = Expect<InvalidOperationException>(() => returned = probe.SortDescriptions);
        ((INotifyPropertyChanged)probe).PropertyChanged -= handler;
        Require(entered && ReferenceEquals(caught, expected) && returned is null, "The actual first-getter callback throws the original sentinel before the assignment can return.");
        Require(!probe.ShouldSerializeSortDescriptions() && probe.CustomSort is null, "The accepted empty association is not serializable and installs no comparer.");
        var next = probe.SortDescriptions;
        Require(next?.Count == 0 && ReferenceEquals(next, probe.SortDescriptions), "Both retries return the already accepted empty association.");
        Require(probe.Published.SequenceEqual([SortsProperty]), "The accepted initialization is not notified again after its original callback failed.");
        return Task.CompletedTask;
    }
}

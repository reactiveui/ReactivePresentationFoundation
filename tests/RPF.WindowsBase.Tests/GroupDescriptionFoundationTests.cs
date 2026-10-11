// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the standalone grouping-description public/protected contract without creating a view engine.</summary>
public sealed partial class GroupDescriptionFoundationTests
{
    /// <summary>The base constructor and serialization predicates do not dispatch callbacks or initialize collections.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task InitialPredicatesDoNotPublishOrRequireCollectionReads()
    {
        var probe = new Probe();
        Require(probe.Published.Count == 0 && probe.CustomSort is null, "Construction invokes no derived hook and accepts no comparer.");
        Require(!probe.ShouldSerializeGroupNames() && !probe.ShouldSerializeSortDescriptions(), "Both unread collection predicates are initially false.");
        Require(probe.Published.Count == 0, "Serialization checks do not publish getter notifications.");
        return Task.CompletedTask;
    }

    /// <summary>Abstract dispatch preserves the exact caller item, level and culture.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DerivedGroupNameDispatchPreservesNamedArguments()
    {
        var probe = new Probe();
        GroupDescription description = probe;
        var item = new object();
        var culture = CultureInfo.InvariantCulture;
        var actual = description.GroupNameFromItem(item: item, level: GroupLevel, culture: culture);
        Require(ReferenceEquals(actual, item) && ReferenceEquals(probe.Item, item), "The caller and derived implementation share the exact item.");
        Require(probe.Level == GroupLevel && ReferenceEquals(probe.Culture, culture), "Named level and culture arguments reach the derived hook unchanged.");
        return Task.CompletedTask;
    }

    /// <summary>Explicit and protected event clients share the overridable accessors and original arguments.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Maintainability", "CA1508", Justification = "The virtual event callback updates the captured observations before these assertions.")]
    public Task InterfaceEventUsesVirtualProtectedAccessorsAndOriginalArguments()
    {
        var probe = new Probe();
        var route = (INotifyPropertyChanged)probe;
        var calls = 0;
        object? sender = null;
        PropertyChangedEventArgs? received = null;
        PropertyChangedEventHandler handler = (s, e) =>
        {
            calls++;
            sender = s;
            received = e;
        };
        route.PropertyChanged += handler;
        var args = new PropertyChangedEventArgs("Original");
        probe.Raise(args);
        Require(calls == 1 && ReferenceEquals(sender, probe) && ReferenceEquals(received, args), "The handler receives the actual sender and same arguments.");
        route.PropertyChanged -= handler;
        probe.Raise(args);
        Require(calls == 1 && probe.AddCalls == 1 && probe.RemoveCalls == 1, "The interface routes through both virtual protected accessors and removal works.");
        return Task.CompletedTask;
    }

    /// <summary>An explicit null argument reaches protected subscribers without an invented argument guard.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ExplicitNullNotificationPassesThroughUnchanged()
    {
        var probe = new Probe();
        var receivedNull = false;
        PropertyChangedEventHandler handler = (sender, e) => receivedNull = ReferenceEquals(sender, probe) && e is null;
        probe.Subscribe(handler);
        probe.Raise(null);
        probe.Unsubscribe(handler);
        Require(receivedNull && probe.Published.Count == 1 && probe.Published[0] is null, "The exact null argument passes both derived and base notification routes.");
        return Task.CompletedTask;
    }

    /// <summary>Base equality does not call user equality for null or identical references.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NamesMatchPreservesNullAndIdentityShortCircuits()
    {
        var probe = new Probe();
        var name = new EqualityName(true, new InvalidOperationException("must not run"), null);
        Require(probe.NamesMatch(null, null) && probe.NamesMatch(name, name), "Null and identical references match directly.");
        Require(!probe.NamesMatch(null, name) && !probe.NamesMatch(name, null), "A single null does not match a nonnull name.");
        Require(name.Calls == 0, "None of the short-circuit cases calls user equality.");
        return Task.CompletedTask;
    }

    /// <summary>Only the left nonidentical name decides matching, including original error identity.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NamesMatchUsesLeftEqualityAndPreservesItsOriginalError()
    {
        var probe = new Probe();
        var left = new EqualityName(false, null, null);
        var expected = new InvalidOperationException("left equality");
        var right = new EqualityName(true, expected, null);
        Require(!probe.NamesMatch(left, right) && left.Calls == 1 && right.Calls == 0, "Right-side equality is not invoked.");
        var caught = Expect<InvalidOperationException>(() => probe.NamesMatch(right, left));
        Require(ReferenceEquals(caught, expected) && right.Calls == 1, "The left equality error propagates unchanged.");
        return Task.CompletedTask;
    }

    /// <summary>Derived descriptions retain the canonical virtual membership extension point.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NamesMatchRemainsVirtuallyOverridable()
    {
        var probe = new MatchProbe();
        GroupDescription description = probe;
        Require(description.NamesMatch(new(), new()) && probe.Calls == 1, "Base-typed calls dispatch through the derived matching implementation.");
        return Task.CompletedTask;
    }

    /// <summary>Accepted mutations performed by user equality are not overwritten after matching.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task UserEqualityReentryPreservesAcceptedDescriptionState()
    {
        var probe = new Probe();
        var comparer = new ForbiddenComparer();
        var left = new EqualityName(true, null, () => probe.CustomSort = comparer);
        Require(probe.NamesMatch(left, new()), "The actual user equality result is returned.");
        Require(ReferenceEquals(probe.CustomSort, comparer) && comparer.Calls == 0, "Matching does not overwrite accepted reentrant state or invoke comparer callbacks.");
        return Task.CompletedTask;
    }
}

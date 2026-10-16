// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides narrow client controls and protected-surface probes.</summary>
public sealed partial class SortDescriptionFoundationTests
{
    /// <summary>The parameter retained by inherited collection bounds errors.</summary>
    private const string IndexParameter = "index";

    /// <summary>The parameter retained by nongeneric client type errors.</summary>
    private const string ValueParameter = "value";

    /// <summary>Each accepted indexed replacement publishes two observed notifications.</summary>
    private const int ReplacementNotifications = 2;

    /// <summary>Asserts a contract without replacing the observed product behavior.</summary>
    /// <param name="condition">Whether the invariant holds.</param>
    /// <param name="message">The failure description.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Retains the actual exception instance for identity and state checks.</summary>
    /// <typeparam name="T">The expected exception type.</typeparam>
    /// <param name="action">The real client operation.</param>
    /// <returns>The observed exception.</returns>
    private static T Expect<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T error)
        {
            return error;
        }

        throw new InvalidOperationException("The expected exception was not thrown.");
    }

    /// <summary>Retains the actual client failure or successful absent-removal outcome.</summary>
    /// <param name="action">The client operation.</param>
    /// <returns>The observed exception type and argument name.</returns>
    private static (Type? Type, string? Parameter) ObserveFailure(Action action)
    {
        try
        {
            action();
            return (null, null);
        }
        catch (Exception error)
        {
            return (error.GetType(), (error as ArgumentException)?.ParamName);
        }
    }

    /// <summary>Reads the same captured event actions without deferred enumeration.</summary>
    /// <param name="events">The accepted event snapshots.</param>
    /// <returns>The captured actions in publication order.</returns>
    private static List<NotifyCollectionChangedAction> EventActions(IEnumerable<NotifyCollectionChangedEventArgs> events)
    {
        var actions = new List<NotifyCollectionChangedAction>();
        foreach (var value in events)
        {
            actions.Add(value.Action);
        }

        return actions;
    }

    /// <summary>Uses actual typed, generic and nongeneric collection entry points.</summary>
    /// <returns>The independently applied client operations.</returns>
    private static Action<Collection<SortDescription>>[] ReadonlyClientActions() =>
    [
        static c => c.Add(new(CriteriaName, ListSortDirection.Ascending)),
        static c => c.Insert(0, new(CriteriaName, ListSortDirection.Ascending)),
        static c => c.Clear(),
        static c => c.Remove(default),
        static c => c.RemoveAt(0),
        static c => c[0] = default,
        static c => c.Insert(-1, default),
        static c => ((ICollection<SortDescription>)c).Add(default),
        static c => ((ICollection<SortDescription>)c).Clear(),
        static c => ((IList)c).Add(default(SortDescription)),
        static c => ((IList)c).Insert(0, default(SortDescription)),
        static c => ((IList)c).Clear(),
        static c => ((IList)c).Remove(default(SortDescription)),
        static c => ((IList)c).Add("wrong type"),
        static c => ((IList)c).Add(null),
        static c => ((IList)c)[0] = "wrong type"
    ];

    /// <summary>Preserves all original client operations with corrected Empty mutation and validation expectations.</summary>
    /// <returns>Exception type and parameter, or no error for absent removal.</returns>
    private static (Type? Type, string? Parameter)[] EmptyClientFailures() =>
    [
        (typeof(NotSupportedException), null),
        (typeof(NotSupportedException), null),
        (typeof(NotSupportedException), null),
        (null, null),
        (typeof(ArgumentOutOfRangeException), IndexParameter),
        (typeof(ArgumentOutOfRangeException), IndexParameter),
        (typeof(ArgumentOutOfRangeException), IndexParameter),
        (typeof(NotSupportedException), null),
        (typeof(NotSupportedException), null),
        (typeof(NotSupportedException), null),
        (typeof(NotSupportedException), null),
        (typeof(NotSupportedException), null),
        (null, null),
        (typeof(ArgumentException), ValueParameter),
        (typeof(ArgumentNullException), ValueParameter),
        (typeof(ArgumentException), ValueParameter)
    ];

    /// <summary>Preserves the original index checks and the distinct absent sides of paired events.</summary>
    /// <param name="events">Insertion, replacement pair and subsequent removal notifications.</param>
    private static void AssertCapturedIndices(List<NotifyCollectionChangedEventArgs> events)
    {
        Require(
            events[0].NewStartingIndex == 0 && events[1].OldStartingIndex == 0 && events[1].NewStartingIndex == -1 &&
            events[2].NewStartingIndex == 0 && events[2].OldStartingIndex == -1 && events[3].OldStartingIndex == 0,
            "Insertion/replacement/removal preserve the real index.");
    }

    /// <summary>Exercises only canonical protected extension points from an ordinary subclass.</summary>
    private sealed class TrackingCollection : SortDescriptionCollection
    {
        /// <summary>Gets the actual virtual hook invocation order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Subscribes through the protected canonical event.</summary>
        /// <param name="handler">The ordinary subscriber.</param>
        public void Subscribe(NotifyCollectionChangedEventHandler handler) => CollectionChanged += handler;

        /// <summary>Removes the protected-event subscription.</summary>
        /// <param name="handler">The same subscriber.</param>
        public void Unsubscribe(NotifyCollectionChangedEventHandler handler) => CollectionChanged -= handler;

        /// <inheritdoc/>
        protected override void InsertItem(int index, SortDescription item)
        {
            Calls.Add("Insert");
            base.InsertItem(index, item);
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, SortDescription item)
        {
            Calls.Add("Set");
            base.SetItem(index, item);
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            Calls.Add("Remove");
            base.RemoveItem(index);
        }

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            Calls.Add("Clear");
            base.ClearItems();
        }
    }
}

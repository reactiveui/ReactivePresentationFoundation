// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks application-owned view implementations through the canonical interface.</summary>
public sealed partial class CollectionViewInterfaceTests
{
    /// <summary>All reference and scalar property routes support an ordinary explicit implementation.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ApplicationViewPreservesPropertyAndInheritedEnumerationRoutes()
    {
        var supplied = new SuppliedView();
        ICollectionView view = supplied;
        var culture = CultureInfo.InvariantCulture;
        Predicate<object> filter = static item => item is string;
        view.Culture = culture;
        view.Filter = filter;
        view.SortDescriptions.Add(new(nameof(SuppliedView.Source), ListSortDirection.Ascending));
        var group = new IdentityGroup();
        view.GroupDescriptions.Add(group);
        Require(ReferenceEquals(view.Culture, culture) && ReferenceEquals(view.Filter, filter), "Both setters retain the supplied references.");
        Require(ReferenceEquals(view.SourceCollection, supplied.Source), "The source is exposed through the canonical IEnumerable contract.");
        Require(view.CanFilter && view.CanSort && view.CanGroup && !view.IsEmpty, "The implementation supplies its own capability results.");
        Require(view.SortDescriptions.Count == 1 && view.SortDescriptions[0].IsSealed, "The interface exposes the actual standalone sort collection.");
        Require(view.GroupDescriptions.Count == 1 && ReferenceEquals(view.GroupDescriptions[0], group), "The generic group-description signature preserves the actual description.");
        Require(view.Groups.Count == 1 && ReferenceEquals(view.Groups[0], supplied.Source[0]), "The groups collection exposes the exact caller-owned payload.");
        RequireCurrentAndBoundaries(view, supplied);
        var enumerator = ((IEnumerable)view).GetEnumerator();
        Require(enumerator.MoveNext() && ReferenceEquals(enumerator.Current, supplied.Source[0]) && !enumerator.MoveNext(), "Inherited enumeration dispatches without a concrete RPF view engine.");
        return Task.CompletedTask;
    }

    /// <summary>Named method arguments and disposable results reach the application implementation.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ApplicationViewPreservesMethodArgumentsAndDisposableResult()
    {
        var supplied = new SuppliedView();
        ICollectionView view = supplied;
        var item = new object();
        Require(view.Contains(item: item) && ReferenceEquals(supplied.Item, item), "Contains preserves the supplied object.");
        Require(view.MoveCurrentTo(item: item) && ReferenceEquals(view.CurrentItem, item), "MoveCurrentTo preserves its named argument and return result.");
        Require(view.MoveCurrentToFirst() && view.MoveCurrentToLast() && view.MoveCurrentToNext() && view.MoveCurrentToPrevious(), "All four parameterless move methods dispatch.");
        Require(view.MoveCurrentToPosition(position: NamedPosition) && supplied.Position == NamedPosition, "The exact position reaches the explicit implementation.");
        var token = view.DeferRefresh();
        view.Refresh();
        Require(supplied.Calls == AllMethods, "All nine method slots were invoked.");
        Require(ReferenceEquals(token, supplied.Token) && supplied.Token.Disposals == 0, "The canonical return is the exact implementation-supplied token.");
        token.Dispose();
        Require(supplied.Token.Disposals == 1, "The client can dispose the returned contract without an RPF engine.");
        return Task.CompletedTask;
    }

    /// <summary>Both current events and the inherited collection event retain independent subscription routes.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ApplicationViewPreservesEventArgumentsAndUnsubscription()
    {
        var supplied = new SuppliedView();
        ICollectionView view = supplied;
        var observed = new List<object>();
        EventHandler changed = (_, e) => observed.Add(e);
        CurrentChangingEventHandler changing = (_, e) => observed.Add(e);
        NotifyCollectionChangedEventHandler collection = (_, e) => observed.Add(e);
        view.CurrentChanged += changed;
        view.CurrentChanging += changing;
        ((INotifyCollectionChanged)view).CollectionChanged += collection;
        var currentArgs = new CurrentChangingEventArgs(isCancelable: true);
        var changedArgs = new SentEventArgs();
        var collectionArgs = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset);
        supplied.Publish(currentArgs, changedArgs, collectionArgs);
        Require(
            observed.Count == 3 && ReferenceEquals(observed[0], currentArgs) && ReferenceEquals(observed[1], changedArgs) && ReferenceEquals(observed[2], collectionArgs),
            "All three event routes preserve exact arguments and implementation-owned order.");
        view.CurrentChanged -= changed;
        view.CurrentChanging -= changing;
        ((INotifyCollectionChanged)view).CollectionChanged -= collection;
        supplied.Publish(currentArgs, changedArgs, collectionArgs);
        Require(observed.Count == 3, "All three removal accessors detach their subscribers.");
        return Task.CompletedTask;
    }

    /// <summary>Unknown nullable boundaries permit ordinary nullable forwarding without suppressing caller analysis.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NullableConsumerPreservesNullInputsAndOrdinaryReturns()
    {
        ICollectionView view = new SuppliedView();
        ForwardNullable(view, null, null, null);
        object current = view.CurrentItem;
        CultureInfo culture = view.Culture;
        Predicate<object> filter = view.Filter;
        Require(current is null && culture is null && filter is null, "The interface preserves exact null values through the supplied implementation.");
        return Task.CompletedTask;
    }

    /// <summary>Forwards nullable application values through the canonical interface.</summary>
    /// <param name="view">The application-owned view.</param>
    /// <param name="item">The item.</param>
    /// <param name="filter">The filter.</param>
    /// <param name="culture">The culture.</param>
    private static void ForwardNullable(ICollectionView view, object? item, Predicate<object>? filter, CultureInfo? culture)
    {
        view.Culture = culture;
        view.Filter = filter;
        _ = view.Contains(item);
        _ = view.MoveCurrentTo(item);
    }

    /// <summary>Checks the independently dispatched current and boundary properties.</summary>
    /// <param name="view">The interface route.</param>
    /// <param name="supplied">The application implementation.</param>
    private static void RequireCurrentAndBoundaries(ICollectionView view, SuppliedView supplied)
    {
        Require(ReferenceEquals(view.CurrentItem, supplied.Source[0]) && view.CurrentPosition == 0, "The implementation supplies its current item and position.");
        Require(!view.IsCurrentAfterLast && !view.IsCurrentBeforeFirst, "Both boundary flags dispatch independently.");
    }

    /// <summary>Rejects a failed contract observation.</summary>
    /// <param name="condition">The observation.</param>
    /// <param name="message">The failure description.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}

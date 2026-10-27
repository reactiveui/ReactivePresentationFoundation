// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks native refresh currency cycles independently of ordinary source deltas.</summary>
public sealed class CollectionViewRefreshCurrencyTests
{
    /// <summary>The initial current item.</summary>
    private const string FirstItem = "a";

    /// <summary>The next current item.</summary>
    private const string LastItem = "b";

    /// <summary>The unchanged first-item refresh sequence.</summary>
    private const string FirstRefresh = "changing:False:-1:a|collection:Reset:0:a|changed:0:a";

    /// <summary>The unchanged last-item refresh sequence.</summary>
    private const string LastRefresh = "changing:False:-1:b|collection:Reset:1:b|changed:1:b";

    /// <summary>Refresh always publishes currency events while ordinary additions retain currency silently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListRefreshPublishesCurrencyWithoutChangingTheCurrentItem()
    {
        var source = new ObservableCollection<string> { FirstItem, LastItem };
        var view = new ListCollectionView(source);
        var initiallyDirty = view.NeedsRefresh;
        var trace = Observe(view);
        view.Refresh();
        var first = string.Join('|', trace);
        trace.Clear();
        source.Add(FirstItem);
        var addition = string.Join('|', trace);
        _ = view.MoveCurrentToPosition(1);
        trace.Clear();
        view.Refresh();
        await Assert.That(initiallyDirty).IsTrue();
        await Assert.That(first).IsEqualTo(FirstRefresh);
        await Assert.That(addition).IsEqualTo("collection:Add:0:a");
        await Assert.That(string.Join('|', trace)).IsEqualTo(LastRefresh);
        await Assert.That(view.NeedsRefresh).IsFalse();
    }

    /// <summary>Publishing a source delta does not consume the native initial refresh request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialRefreshSurvivesOrdinarySourceAddition()
    {
        var source = new ObservableCollection<string> { FirstItem };
        var view = new ListCollectionView(source);
        source.Add(LastItem);
        var pending = view.NeedsRefresh;
        var trace = Observe(view);
        view.DeferRefresh().Dispose();

        await Assert.That(pending).IsTrue();
        await Assert.That(view.NeedsRefresh).IsFalse();
        await Assert.That(string.Join('|', trace)).IsEqualTo(FirstRefresh);
    }

    /// <summary>Attaching a dirty view refreshes it; attaching a pre-refreshed view emits only owner reset.</summary>
    /// <param name="preRefresh">Whether the incoming view is already clean.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OwnerAttachmentHonorsIncomingRefreshState(bool preRefresh)
    {
        var view = new ListCollectionView(new ObservableCollection<string> { FirstItem, LastItem });
        if (preRefresh)
        {
            view.Refresh();
        }

        var owner = new ItemsControl();
        var trace = Observe(owner.Items);
        owner.ItemsSource = view;
        var attachment = string.Join('|', trace);
        trace.Clear();
        owner.Items.Refresh();
        await Assert.That(attachment).IsEqualTo(preRefresh ? "collection:Reset:0:a" : FirstRefresh);
        await Assert.That(string.Join('|', trace)).IsEqualTo("collection:Reset:0:a");
        await Assert.That(view.NeedsRefresh).IsFalse();
    }

    /// <summary>Currency observers remain attached to the owner across source replacement and movement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerCurrencyObserversFollowReplacementViews()
    {
        var owner = new ItemsControl();
        var trace = Observe(owner.Items);
        owner.ItemsSource = new ObservableCollection<string> { FirstItem, LastItem };
        var attachment = string.Join('|', trace);
        _ = owner.Items.MoveCurrentToLast();
        trace.Clear();
        owner.ItemsSource = null!;
        var cleared = string.Join('|', trace);
        trace.Clear();
        owner.ItemsSource = new ObservableCollection<string> { FirstItem, LastItem };
        await Assert.That(attachment).IsEqualTo(FirstRefresh);
        await Assert.That(cleared).IsEqualTo("collection:Reset:-1:");
        await Assert.That(string.Join('|', trace)).IsEqualTo(FirstRefresh);
        await Assert.That(owner.Items.CurrentPosition).IsEqualTo(0);
    }

    /// <summary>Records the native callback-visible currency without querying deferred content.</summary>
    /// <param name="view">The view to observe.</param>
    /// <returns>The ordered callback trace.</returns>
    private static List<string> Observe(ICollectionView view)
    {
        var trace = new List<string>();
        view.CurrentChanging += (_, args) => trace.Add($"changing:{args.IsCancelable}:{view.CurrentPosition}:{view.CurrentItem}");
        view.CurrentChanged += (_, _) => trace.Add($"changed:{view.CurrentPosition}:{view.CurrentItem}");
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => trace.Add($"collection:{args.Action}:{view.CurrentPosition}:{view.CurrentItem}");
        return trace;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>Verifies status members and current-changing contracts on collection views.</summary>
public sealed class CollectionViewStatusContractTests
{
    /// <summary>The expected number of current-changing notifications.</summary>
    private const int SecondPosition = 2;

    /// <summary>Checks the WPF virtual and nonvirtual member modifiers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StatusAndChangingModifiersMatchContract()
    {
        await Assert.That(typeof(CollectionView).GetProperty(nameof(CollectionView.IsInUse))!.GetMethod!.IsVirtual).IsTrue();
        await Assert.That(typeof(CollectionView).GetProperty(nameof(CollectionView.NeedsRefresh))!.GetMethod!.IsVirtual).IsTrue();
        var baseGetter = typeof(CollectionView).GetProperty(nameof(CollectionView.NeedsRefresh))!.GetMethod;
        await Assert.That(typeof(StatusProbe).GetProperty(nameof(CollectionView.NeedsRefresh))!.GetMethod!.GetBaseDefinition()).IsEqualTo(baseGetter);
        await Assert.That(typeof(CollectionView).GetMethod("OnCurrentChanging", BindingFlags.Instance | BindingFlags.NonPublic, Type.EmptyTypes)!.IsVirtual).IsFalse();
        await Assert.That(typeof(CollectionView).GetMethod("OnCurrentChanging", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(CurrentChangingEventArgs)])!.IsVirtual).IsTrue();
        await Assert.That(typeof(CollectionView).GetProperty("IsDynamic", BindingFlags.Instance | BindingFlags.NonPublic)!.GetMethod!.IsFamily).IsTrue();
        await Assert.That(typeof(CollectionView).GetProperty("IsCurrentInSync", BindingFlags.Instance | BindingFlags.NonPublic)!.GetMethod!.IsFamily).IsTrue();
    }

    /// <summary>Tracks subscribers for each supported notification event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IsInUseTracksEveryNotificationSubscriber()
    {
        StatusProbe view = new(new object[] { new object() });
        EventHandler currentChanged = static (_, _) => { };
        CurrentChangingEventHandler currentChanging = static (_, _) => { };
        NotifyCollectionChangedEventHandler collectionChanged = static (_, _) => { };
        PropertyChangedEventHandler propertyChanged = static (_, _) => { };

        await Assert.That(view.IsInUse).IsFalse();
        view.CurrentChanged += currentChanged;
        await Assert.That(view.IsInUse).IsTrue();
        view.CurrentChanged -= currentChanged;
        await Assert.That(view.IsInUse).IsFalse();
        view.CurrentChanging += currentChanging;
        await Assert.That(view.IsInUse).IsTrue();
        view.CurrentChanging -= currentChanging;
        await Assert.That(view.IsInUse).IsFalse();
        view.AddCollectionChanged(collectionChanged);
        await Assert.That(view.IsInUse).IsTrue();
        view.RemoveCollectionChanged(collectionChanged);
        await Assert.That(view.IsInUse).IsFalse();
        view.AddPropertyChanged(propertyChanged);
        await Assert.That(view.IsInUse).IsTrue();
        view.RemovePropertyChanged(propertyChanged);
        await Assert.That(view.IsInUse).IsFalse();
    }

    /// <summary>Includes the probe's explicit refresh state in the virtual property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NeedsRefreshIncludesProbeRefreshState()
    {
        StatusProbe view = new(new object[] { new object() });

        await Assert.That(view.NeedsRefresh).IsTrue();
        view.Refresh();
        await Assert.That(view.NeedsRefresh).IsFalse();
        view.HasProbeRefresh = true;
        await Assert.That(view.NeedsRefresh).IsTrue();
    }

    /// <summary>Retains source dynamism after detachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IsDynamicReflectsSourceNotifierForViewsAndProxies()
    {
        ObservableCollection<object> notifying = [new object()];
        StatusProbe dynamicView = new(notifying);
        StatusProbe secondView = new(notifying);
        StatusProbe fixedView = new(new object[] { new object() });

        await Assert.That(dynamicView.Dynamic).IsTrue();
        await Assert.That(secondView.Dynamic).IsTrue();
        await Assert.That(fixedView.Dynamic).IsFalse();
        dynamicView.DetachFromSourceCollection();
        await Assert.That(dynamicView.Dynamic).IsTrue();
    }

    /// <summary>Uses item identity for in-range currency and requires null currency out of range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IsCurrentInSyncUsesPositionAndReferenceIdentity()
    {
        EqualItem source = new();
        StatusProbe view = new(new object[] { source });
        await Assert.That(view.CurrentInSync).IsTrue();
        view.SetCurrency(new EqualItem(), 0);
        await Assert.That(view.CurrentInSync).IsFalse();
        view.SetCurrency(new EqualItem(), SecondPosition - 1);
        await Assert.That(view.CurrentInSync).IsFalse();
        view.SetCurrency(null, SecondPosition - 1);
        await Assert.That(view.CurrentInSync).IsTrue();
        view.SetCurrency(source, -1);
        await Assert.That(view.CurrentInSync).IsFalse();
        view.SetCurrency(null, -1);
        await Assert.That(view.CurrentInSync).IsTrue();
    }

    /// <summary>Rejects current synchronization checks while refresh is deferred.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IsCurrentInSyncThrowsWhileRefreshIsDeferred()
    {
        StatusProbe view = new(new object[] { new object() });
        using IDisposable deferRefresh = view.DeferRefresh();

        await Assert.That(() => view.CurrentInSync).Throws<InvalidOperationException>();
    }

    /// <summary>Raises one uncancelable event with reset position and shared event arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParameterlessCurrentChangingResetsPositionAndReusesUncancelableArgs()
    {
        StatusProbe view = new(new object[] { new object() });
        List<CurrentChangingEventArgs> argsSeen = [];
        List<int> positionsSeen = [];
        InvalidOperationException? cancelFailure = null;
        view.CurrentChanging += (_, args) =>
        {
            argsSeen.Add(args);
            positionsSeen.Add(view.CurrentPosition);
            try
            {
                args.Cancel = true;
            }
            catch (InvalidOperationException exception)
            {
                cancelFailure = exception;
            }
        };

        view.RaiseParameterlessCurrentChanging();
        view.SetCurrency(new(), 0);
        view.RaiseParameterlessCurrentChanging();

        await Assert.That(argsSeen.Count).IsEqualTo(SecondPosition);
        await Assert.That(ReferenceEquals(argsSeen[0], argsSeen[1])).IsTrue();
        await Assert.That(positionsSeen).IsEquivalentTo([-1, -1]);
        await Assert.That(cancelFailure).IsNotNull();
        await Assert.That(argsSeen[0].Cancel).IsFalse();
    }

    /// <summary>Exposes the protected members used to inspect the status contract.</summary>
    /// <param name="source">The collection projected by the probe.</param>
    private sealed class StatusProbe(IEnumerable source) : CollectionView(source)
    {
        /// <summary>Gets or sets the additional refresh state reported by this test probe.</summary>
        public bool HasProbeRefresh { get; set; }

        /// <inheritdoc/>
        public override bool NeedsRefresh => HasProbeRefresh || base.NeedsRefresh;

        /// <summary>Gets whether the underlying source is dynamic.</summary>
        public bool Dynamic => IsDynamic;

        /// <summary>Gets whether the current item and position are synchronized.</summary>
        public bool CurrentInSync => IsCurrentInSync;

        /// <summary>Adds a collection-changed event handler.</summary>
        /// <param name="handler">The handler to add.</param>
        public void AddCollectionChanged(NotifyCollectionChangedEventHandler handler) => CollectionChanged += handler;

        /// <summary>Removes a collection-changed event handler.</summary>
        /// <param name="handler">The handler to remove.</param>
        public void RemoveCollectionChanged(NotifyCollectionChangedEventHandler handler) => CollectionChanged -= handler;

        /// <summary>Adds a property-changed event handler.</summary>
        /// <param name="handler">The handler to add.</param>
        public void AddPropertyChanged(PropertyChangedEventHandler handler) => PropertyChanged += handler;

        /// <summary>Removes a property-changed event handler.</summary>
        /// <param name="handler">The handler to remove.</param>
        public void RemovePropertyChanged(PropertyChangedEventHandler handler) => PropertyChanged -= handler;

        /// <summary>Sets the current item and position for the probe.</summary>
        /// <param name="item">The current item.</param>
        /// <param name="position">The current position.</param>
        public void SetCurrency(object? item, int position) => SetCurrent(item, position);

        /// <summary>Raises the parameterless current-changing event.</summary>
        public void RaiseParameterlessCurrentChanging() => OnCurrentChanging();
    }

    /// <summary>Compares equal to every instance to distinguish equality from identity checks.</summary>
    private sealed class EqualItem
    {
        public override bool Equals(object? obj) => obj is EqualItem;

        public override int GetHashCode() => 0;
    }
}

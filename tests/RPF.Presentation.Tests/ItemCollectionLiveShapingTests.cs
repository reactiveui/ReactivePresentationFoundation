// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks retained owner requests and delegation to an actual live-shaping source view.</summary>
public sealed class ItemCollectionLiveShapingTests
{
    /// <summary>The immutable source membership for delegated view contracts.</summary>
    private static readonly string[] SourceItems = ["item"];

    /// <summary>Requests made without a supported view are retained until a capable source arrives.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PendingRequestsApplyToTheIncomingCapableView()
    {
        var owner = new ItemsControl();
        var properties = owner.Items.LiveSortingProperties;
        properties.Add(nameof(string.Length));
        owner.Items.IsLiveSorting = true;
        owner.Items.IsLiveFiltering = true;
        owner.Items.IsLiveGrouping = true;
        var unavailable = owner.Items.IsLiveSorting;
        var view = new LiveView(SourceItems);
        owner.ItemsSource = view;
        await Assert.That(unavailable).IsNull();
        await Assert.That(view.IsLiveSorting is true).IsTrue();
        await Assert.That(view.IsLiveFiltering is true).IsTrue();
        await Assert.That(view.IsLiveGrouping is true).IsTrue();
        await Assert.That(owner.Items.CanChangeLiveSorting && owner.Items.CanChangeLiveFiltering && owner.Items.CanChangeLiveGrouping).IsTrue();
        await Assert.That(owner.Items.LiveSortingProperties).IsSameReferenceAs(properties);
        await Assert.That(view.LiveSortingProperties.Count).IsEqualTo(1);
        await Assert.That(view.LiveSortingProperties[0]).IsEqualTo(nameof(string.Length));
    }

    /// <summary>External property-list edits make the next view authoritative while owner identity and property notifications persist.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExternalEditsAdoptReplacementPropertiesAndForwardStateChanges()
    {
        var owner = new ItemsControl();
        var properties = owner.Items.LiveSortingProperties;
        properties.Add(nameof(string.Length));
        var first = new LiveView(SourceItems);
        owner.ItemsSource = first;
        first.LiveSortingProperties.Clear();
        var incoming = new LiveView(SourceItems);
        incoming.LiveSortingProperties.Add(nameof(ICollection.Count));
        owner.ItemsSource = incoming;
        var notifications = 0;
        ((INotifyPropertyChanged)owner.Items).PropertyChanged += (_, args) => notifications += args.PropertyName == nameof(ItemCollection.IsLiveSorting) ? 1 : 0;
        incoming.IsLiveSorting = true;
        await Assert.That(owner.Items.LiveSortingProperties).IsSameReferenceAs(properties);
        await Assert.That(properties.Count).IsEqualTo(1);
        await Assert.That(properties[0]).IsEqualTo(nameof(ICollection.Count));
        await Assert.That(owner.Items.IsLiveSorting is true).IsTrue();
        await Assert.That(notifications).IsEqualTo(1);
    }

    /// <summary>Provides real observable live-shaping contracts without conflating wrapper delegation with a sorting engine.</summary>
    /// <param name="source">The fixed source membership.</param>
    private sealed class LiveView(IList source) : CollectionView(source), ICollectionViewLiveShaping
    {
        /// <inheritdoc/>
        public bool CanChangeLiveSorting => true;

        /// <inheritdoc/>
        public bool CanChangeLiveFiltering => true;

        /// <inheritdoc/>
        public bool CanChangeLiveGrouping => true;

        /// <inheritdoc/>
        public bool? IsLiveSorting
        {
            get;
            set
            {
                field = value;
                OnPropertyChanged(new(nameof(IsLiveSorting)));
            }
        }

        /// <inheritdoc/>
        public bool? IsLiveFiltering { get; set; }

        /// <inheritdoc/>
        public bool? IsLiveGrouping { get; set; }

        /// <inheritdoc/>
        public ObservableCollection<string> LiveSortingProperties { get; } = [];

        /// <inheritdoc/>
        public ObservableCollection<string> LiveFilteringProperties { get; } = [];

        /// <inheritdoc/>
        public ObservableCollection<string> LiveGroupingProperties { get; } = [];
    }
}

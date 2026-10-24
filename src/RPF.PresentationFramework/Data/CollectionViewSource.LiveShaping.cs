// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Configures live sorting, filtering, and grouping for the affiliated collection view.</summary>
#nullable disable annotations
public partial class CollectionViewSource
{
    /// <summary>Identifies the read-only live-sorting capability.</summary>
    public static readonly DependencyProperty CanChangeLiveSortingProperty;

    /// <summary>Identifies the requested live-sorting state.</summary>
    public static readonly DependencyProperty IsLiveSortingRequestedProperty = DependencyProperty.Register(
        nameof(IsLiveSortingRequested),
        typeof(bool),
        typeof(CollectionViewSource),
        new FrameworkPropertyMetadata(false, OnLiveShapingRequestedChanged));

    /// <summary>Identifies the read-only actual live-sorting state.</summary>
    public static readonly DependencyProperty IsLiveSortingProperty;

    /// <summary>Identifies the read-only live-filtering capability.</summary>
    public static readonly DependencyProperty CanChangeLiveFilteringProperty;

    /// <summary>Identifies the requested live-filtering state.</summary>
    public static readonly DependencyProperty IsLiveFilteringRequestedProperty = DependencyProperty.Register(
        nameof(IsLiveFilteringRequested),
        typeof(bool),
        typeof(CollectionViewSource),
        new FrameworkPropertyMetadata(false, OnLiveShapingRequestedChanged));

    /// <summary>Identifies the read-only actual live-filtering state.</summary>
    public static readonly DependencyProperty IsLiveFilteringProperty;

    /// <summary>Identifies the read-only live-grouping capability.</summary>
    public static readonly DependencyProperty CanChangeLiveGroupingProperty;

    /// <summary>Identifies the requested live-grouping state.</summary>
    public static readonly DependencyProperty IsLiveGroupingRequestedProperty = DependencyProperty.Register(
        nameof(IsLiveGroupingRequested),
        typeof(bool),
        typeof(CollectionViewSource),
        new FrameworkPropertyMetadata(false, OnLiveShapingRequestedChanged));

    /// <summary>Identifies the read-only actual live-grouping state.</summary>
    public static readonly DependencyProperty IsLiveGroupingProperty;

    /// <summary>Stores the key for the read-only live-sorting capability.</summary>
    private static readonly DependencyPropertyKey CanChangeLiveSortingPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CanChangeLiveSorting),
        typeof(bool),
        typeof(CollectionViewSource),
        new FrameworkPropertyMetadata(false));

    /// <summary>Stores the key for the read-only actual live-sorting state.</summary>
    private static readonly DependencyPropertyKey IsLiveSortingPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsLiveSorting),
        typeof(bool?),
        typeof(CollectionViewSource),
        new FrameworkPropertyMetadata((bool?)null));

    /// <summary>Stores the key for the read-only live-filtering capability.</summary>
    private static readonly DependencyPropertyKey CanChangeLiveFilteringPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CanChangeLiveFiltering),
        typeof(bool),
        typeof(CollectionViewSource),
        new FrameworkPropertyMetadata(false));

    /// <summary>Stores the key for the read-only actual live-filtering state.</summary>
    private static readonly DependencyPropertyKey IsLiveFilteringPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsLiveFiltering),
        typeof(bool?),
        typeof(CollectionViewSource),
        new FrameworkPropertyMetadata((bool?)null));

    /// <summary>Stores the key for the read-only live-grouping capability.</summary>
    private static readonly DependencyPropertyKey CanChangeLiveGroupingPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CanChangeLiveGrouping),
        typeof(bool),
        typeof(CollectionViewSource),
        new FrameworkPropertyMetadata(false));

    /// <summary>Stores the key for the read-only actual live-grouping state.</summary>
    private static readonly DependencyPropertyKey IsLiveGroupingPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsLiveGrouping),
        typeof(bool?),
        typeof(CollectionViewSource),
        new FrameworkPropertyMetadata((bool?)null));

    /// <summary>Retains the lazily created live-sorting property names.</summary>
    private ObservableCollection<string> _liveSortingProperties;

    /// <summary>Retains the lazily created live-filtering property names.</summary>
    private ObservableCollection<string> _liveFilteringProperties;

    /// <summary>Retains the lazily created live-grouping property names.</summary>
    private ObservableCollection<string> _liveGroupingProperties;

    /// <summary>Gets a value indicating whether the view allows changing live sorting.</summary>
    [ReadOnly(true)]
    public bool CanChangeLiveSorting
    {
        get => (bool)GetValue(CanChangeLiveSortingProperty);
        private set => SetValue(CanChangeLiveSortingPropertyKey, value);
    }

    /// <summary>Gets or sets a value indicating whether live sorting is requested for supporting views.</summary>
    public bool IsLiveSortingRequested
    {
        get => (bool)GetValue(IsLiveSortingRequestedProperty);
        set => SetValue(IsLiveSortingRequestedProperty, value);
    }

    /// <summary>Gets a value indicating whether the view performs live sorting, or null when unknown.</summary>
    [ReadOnly(true)]
    public bool? IsLiveSorting
    {
        get => (bool?)GetValue(IsLiveSortingProperty);
        private set => SetValue(IsLiveSortingPropertyKey, value);
    }

    /// <summary>Gets the property names that trigger live-sorting recalculation.</summary>
    public ObservableCollection<string> LiveSortingProperties => GetLiveProperties(ref _liveSortingProperties);

    /// <summary>Gets a value indicating whether the view allows changing live filtering.</summary>
    [ReadOnly(true)]
    public bool CanChangeLiveFiltering
    {
        get => (bool)GetValue(CanChangeLiveFilteringProperty);
        private set => SetValue(CanChangeLiveFilteringPropertyKey, value);
    }

    /// <summary>Gets or sets a value indicating whether live filtering is requested for supporting views.</summary>
    public bool IsLiveFilteringRequested
    {
        get => (bool)GetValue(IsLiveFilteringRequestedProperty);
        set => SetValue(IsLiveFilteringRequestedProperty, value);
    }

    /// <summary>Gets a value indicating whether the view performs live filtering, or null when unknown.</summary>
    [ReadOnly(true)]
    public bool? IsLiveFiltering
    {
        get => (bool?)GetValue(IsLiveFilteringProperty);
        private set => SetValue(IsLiveFilteringPropertyKey, value);
    }

    /// <summary>Gets the property names that trigger live-filtering recalculation.</summary>
    public ObservableCollection<string> LiveFilteringProperties => GetLiveProperties(ref _liveFilteringProperties);

    /// <summary>Gets a value indicating whether the view allows changing live grouping.</summary>
    [ReadOnly(true)]
    public bool CanChangeLiveGrouping
    {
        get => (bool)GetValue(CanChangeLiveGroupingProperty);
        private set => SetValue(CanChangeLiveGroupingPropertyKey, value);
    }

    /// <summary>Gets or sets a value indicating whether live grouping is requested for supporting views.</summary>
    public bool IsLiveGroupingRequested
    {
        get => (bool)GetValue(IsLiveGroupingRequestedProperty);
        set => SetValue(IsLiveGroupingRequestedProperty, value);
    }

    /// <summary>Gets a value indicating whether the view performs live grouping, or null when unknown.</summary>
    [ReadOnly(true)]
    public bool? IsLiveGrouping
    {
        get => (bool?)GetValue(IsLiveGroupingProperty);
        private set => SetValue(IsLiveGroupingPropertyKey, value);
    }

    /// <summary>Gets the property names that trigger live-grouping recalculation.</summary>
    public ObservableCollection<string> LiveGroupingProperties => GetLiveProperties(ref _liveGroupingProperties);

    /// <summary>Forwards changed live-shaping requests to the affiliated view.</summary>
    /// <param name="owner">The collection-view source whose request changed.</param>
    /// <param name="args">The dependency-property change.</param>
    private static void OnLiveShapingRequestedChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        _ = args;
        ((CollectionViewSource)owner).OnForwardedPropertyChanged();
    }

    /// <summary>Creates each stable property-name collection and forwards subsequent changes.</summary>
    /// <param name="properties">The retained collection for one live-shaping mode.</param>
    /// <returns>The retained property-name collection.</returns>
    private ObservableCollection<string> GetLiveProperties(ref ObservableCollection<string> properties)
    {
        if (properties is null)
        {
            properties = [];
            properties.CollectionChanged += OnLivePropertiesChanged;
        }

        return properties;
    }

    /// <summary>Forwards changes to live-shaping property names.</summary>
    /// <param name="sender">The changed property-name collection.</param>
    /// <param name="args">The collection change.</param>
    private void OnLivePropertiesChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
        _ = sender;
        _ = args;
        OnForwardedPropertyChanged();
    }

    /// <summary>Applies live-shaping modes and publishes their current capabilities and states.</summary>
    /// <param name="view">The candidate view's live-shaping interface, when supported.</param>
    private void ApplyLiveShaping(ICollectionViewLiveShaping view)
    {
        ApplyLiveSorting(view);
        ApplyLiveFiltering(view);
        ApplyLiveGrouping(view);
    }

    /// <summary>Applies requested live sorting and publishes the view's capability and actual state.</summary>
    /// <param name="view">The candidate view's live-shaping interface, when supported.</param>
    private void ApplyLiveSorting(ICollectionViewLiveShaping view)
    {
        if (view?.CanChangeLiveSorting == true)
        {
            view.IsLiveSorting = IsLiveSortingRequested;
            var properties = view.LiveSortingProperties;
            properties.Clear();
            if (IsLiveSortingRequested)
            {
                foreach (var property in LiveSortingProperties)
                {
                    properties.Add(property);
                }
            }
        }

        CanChangeLiveSorting = view?.CanChangeLiveSorting == true;
        IsLiveSorting = view?.IsLiveSorting;
    }

    /// <summary>Applies requested live filtering and publishes the view's capability and actual state.</summary>
    /// <param name="view">The candidate view's live-shaping interface, when supported.</param>
    private void ApplyLiveFiltering(ICollectionViewLiveShaping view)
    {
        if (view?.CanChangeLiveFiltering == true)
        {
            view.IsLiveFiltering = IsLiveFilteringRequested;
            var properties = view.LiveFilteringProperties;
            properties.Clear();
            if (IsLiveFilteringRequested)
            {
                foreach (var property in LiveFilteringProperties)
                {
                    properties.Add(property);
                }
            }
        }

        CanChangeLiveFiltering = view?.CanChangeLiveFiltering == true;
        IsLiveFiltering = view?.IsLiveFiltering;
    }

    /// <summary>Applies requested live grouping and publishes the view's capability and actual state.</summary>
    /// <param name="view">The candidate view's live-shaping interface, when supported.</param>
    private void ApplyLiveGrouping(ICollectionViewLiveShaping view)
    {
        if (view?.CanChangeLiveGrouping == true)
        {
            view.IsLiveGrouping = IsLiveGroupingRequested;
            var properties = view.LiveGroupingProperties;
            properties.Clear();
            if (IsLiveGroupingRequested)
            {
                foreach (var property in LiveGroupingProperties)
                {
                    properties.Add(property);
                }
            }
        }

        CanChangeLiveGrouping = view?.CanChangeLiveGrouping == true;
        IsLiveGrouping = view?.IsLiveGrouping;
    }
}
#nullable restore annotations

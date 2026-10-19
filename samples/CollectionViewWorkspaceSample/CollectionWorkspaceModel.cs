// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;

namespace CollectionViewWorkspaceSample;

/// <summary>Owns one source, its default view and an independently configured explicit view.</summary>
public sealed class CollectionWorkspaceModel : INotifyPropertyChanged
{
    /// <summary>The inclusive default filter threshold.</summary>
    private const int DefaultMinimumPriority = 2;

    /// <summary>The inclusive stricter filter threshold.</summary>
    private const int StrictMinimumPriority = 3;

    /// <summary>The priority assigned to an urgent insertion.</summary>
    private const int UrgentPriority = 5;

    /// <summary>The priority assigned by the explicit-refresh edit.</summary>
    private const int PromotedPriority = 6;

    /// <summary>The priority assigned to a replacement row.</summary>
    private const int ReplacementPriority = 4;

    /// <summary>The stable design-row identity.</summary>
    private const int DesignId = 1;

    /// <summary>The stable implementation-row identity.</summary>
    private const int ImplementId = 2;

    /// <summary>The stable review-row identity.</summary>
    private const int ReviewId = 3;

    /// <summary>The stable shipping-row identity.</summary>
    private const int ShipId = 4;

    /// <summary>The first identifier used by interactive insertions.</summary>
    private const int FirstInteractiveId = 100;

    /// <summary>The index of the second source row.</summary>
    private const int SecondIndex = 1;

    /// <summary>The explicit view proxy that owns filtering independently of the default view.</summary>
    private readonly CollectionViewSource _viewSource = new();

    /// <summary>The minimum accepted priority.</summary>
    private int _minimumPriority = DefaultMinimumPriority;

    /// <summary>The next identifier used by interactive insertions.</summary>
    private int _nextId = FirstInteractiveId;

    /// <summary>Initializes a new instance of the <see cref="CollectionWorkspaceModel"/> class.</summary>
    public CollectionWorkspaceModel()
    {
        ResetSource();
        DefaultView = CollectionViewSource.GetDefaultView(Source);
        _viewSource.Filter += OnFilter;
        _viewSource.Source = Source;
        View = _viewSource.View;
        ConfigureSort();
        View.CurrentChanging += OnCurrentChanging;
        View.CurrentChanged += OnCurrentChanged;
        ((INotifyCollectionChanged)View).CollectionChanged += OnViewCollectionChanged;
        _ = View.MoveCurrentToFirst();
        RefreshSummary();
    }

    /// <summary>Notifies the composed views when summary state changes.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets the mutable source collection.</summary>
    public ObservableCollection<WorkItem> Source { get; } = [];

    /// <summary>Gets the shared raw-source default view.</summary>
    public ICollectionView DefaultView { get; }

    /// <summary>Gets the independently configured sorted and filtered view.</summary>
    public ICollectionView View { get; }

    /// <summary>Gets a compact projection of the source order.</summary>
    public string SourceOrder { get; private set => Set(ref field, value); } = string.Empty;

    /// <summary>Gets a compact projection of the filtered and sorted order.</summary>
    public string ViewOrder { get; private set => Set(ref field, value); } = string.Empty;

    /// <summary>Gets a compact currency description.</summary>
    public string Currency { get; private set => Set(ref field, value); } = string.Empty;

    /// <summary>Gets the most recent event trace.</summary>
    public string EventTrace { get; private set => Set(ref field, value); } = "ready";

    /// <summary>Gets the current minimum priority.</summary>
    public int MinimumPriority => _minimumPriority;

    /// <summary>Moves currency to the preceding row.</summary>
    public void MovePrevious()
    {
        _ = View.MoveCurrentToPrevious();
        RefreshSummary();
    }

    /// <summary>Moves currency to the following row.</summary>
    public void MoveNext()
    {
        _ = View.MoveCurrentToNext();
        RefreshSummary();
    }

    /// <summary>Moves currency to the first projected row.</summary>
    public void MoveFirst()
    {
        _ = View.MoveCurrentToFirst();
        RefreshSummary();
    }

    /// <summary>Switches between the inclusive priority-two and priority-three filters.</summary>
    public void ToggleFilter()
    {
        _minimumPriority = _minimumPriority == DefaultMinimumPriority ? StrictMinimumPriority : DefaultMinimumPriority;
        View.Refresh();
        OnPropertyChanged(nameof(MinimumPriority));
        RefreshSummary();
    }

    /// <summary>Changes several view settings under one deferred refresh boundary.</summary>
    public void ApplyDeferredCriteria()
    {
        using (View.DeferRefresh())
        {
            _minimumPriority = DefaultMinimumPriority;
            View.SortDescriptions.Clear();
            View.SortDescriptions.Add(new(nameof(WorkItem.Owner), ListSortDirection.Ascending));
            View.SortDescriptions.Add(new(nameof(WorkItem.Priority), ListSortDirection.Descending));
        }

        OnPropertyChanged(nameof(MinimumPriority));
        RefreshSummary();
    }

    /// <summary>Restores the canonical priority-first ordering.</summary>
    public void ConfigureSort()
    {
        using (View.DeferRefresh())
        {
            View.SortDescriptions.Clear();
            View.SortDescriptions.Add(new(nameof(WorkItem.Priority), ListSortDirection.Descending));
            View.SortDescriptions.Add(new(nameof(WorkItem.Title), ListSortDirection.Ascending));
        }

        RefreshSummary();
    }

    /// <summary>Adds a high-priority source item that sorts to the front without mutating source order.</summary>
    public void AddUrgent()
    {
        var id = _nextId;
        _nextId++;
        Source.Add(new(id, "Urgent", "Operations", UrgentPriority));
        RefreshSummary();
    }

    /// <summary>Moves the first source occurrence without directly mutating the sorted view.</summary>
    public void MoveSourceFirstToLast()
    {
        if (Source.Count > 1)
        {
            Source.Move(0, Source.Count - 1);
        }

        RefreshSummary();
    }

    /// <summary>Edits a filtered-out row, then explicitly refreshes because live shaping is outside this increment.</summary>
    public void PromoteAndRefresh()
    {
        var review = FindById(ReviewId);
        if (review is not null)
        {
            review.Priority = PromotedPriority;
            review.Title = "Review promoted";
            View.Refresh();
        }

        RefreshSummary();
    }

    /// <summary>Removes the current source item and lets the view reconcile currency.</summary>
    public void RemoveCurrent()
    {
        if (View.CurrentItem is WorkItem current)
        {
            _ = Source.Remove(current);
        }

        RefreshSummary();
    }

    /// <summary>Replaces a source row while retaining the source collection and view objects.</summary>
    public void ReplaceSecond()
    {
        if (Source.Count > 1)
        {
            var id = _nextId;
            _nextId++;
            Source[SecondIndex] = new(id, "Replacement", "Quality", ReplacementPriority);
        }

        RefreshSummary();
    }

    /// <summary>Restores the deterministic source and view configuration.</summary>
    public void Reset()
    {
        _minimumPriority = DefaultMinimumPriority;
        ResetSource();
        ConfigureSort();
        _ = View.MoveCurrentToFirst();
        OnPropertyChanged(nameof(MinimumPriority));
        RefreshSummary();
    }

    /// <summary>Builds a deterministic semantic receipt for this workspace.</summary>
    /// <param name="name">The workspace label.</param>
    /// <returns>Whether all advanced view checks passed.</returns>
    public bool RunScenario(string name)
    {
        Reset();
        var checks = new List<(string Name, bool Passed)>
        {
            ("default-identity", ReferenceEquals(DefaultView, CollectionViewSource.GetDefaultView(Source))),
        };
        checks.Add(("explicit-independent", !ReferenceEquals(DefaultView, View)));
        checks.Add(("initial-filter-sort", ViewOrder == "Ship>Implement>Design"));
        checks.Add(("initial-currency", View.CurrentItem is WorkItem { Id: ShipId } && View.CurrentPosition == 0));

        MoveNext();
        checks.Add(("currency-next", View.CurrentItem is WorkItem { Id: ImplementId } && View.CurrentPosition == SecondIndex));
        ToggleFilter();
        checks.Add(("filter", ViewOrder == "Ship>Implement" && View.CurrentItem is WorkItem { Id: ImplementId }));
        AddUrgent();
        checks.Add(("live-add", ViewOrder == "Urgent>Ship>Implement" && DefaultCount() == Source.Count));
        MoveSourceFirstToLast();
        checks.Add(("source-move", ViewOrder == "Urgent>Ship>Implement" && SourceOrder.EndsWith("Design", StringComparison.Ordinal)));
        PromoteAndRefresh();
        checks.Add(("edit-refresh", ViewOrder.StartsWith("Review promoted>Urgent", StringComparison.Ordinal)));
        ReplaceSecond();
        checks.Add(("replace", ViewOrder.Contains("Replacement", StringComparison.Ordinal)));
        ApplyDeferredCriteria();
        checks.Add(("defer", ViewOrder == "Architecture:Design>Engineering:Implement>Operations:Urgent>Operations:Ship>Quality:Replacement"));
        RemoveCurrent();
        checks.Add(("remove-currency", View.CurrentItem is null || View.Contains(View.CurrentItem)));

        var passed = true;
        var details = new List<string>(checks.Count);
        foreach (var check in checks)
        {
            passed &= check.Passed;
            details.Add($"{check.Name}={check.Passed}");
        }

        EventTrace = $"{name}: {string.Join(",", details)}";
        RefreshSummary();
        return passed;
    }

    /// <summary>Joins work-item labels without changing enumeration order.</summary>
    /// <param name="items">The items to enumerate.</param>
    /// <param name="includeOwner">Whether each label includes its owner.</param>
    /// <returns>The ordered labels.</returns>
    private static string Join(System.Collections.IEnumerable items, bool includeOwner)
    {
        var values = new List<string>();
        foreach (var value in items)
        {
            if (value is WorkItem item)
            {
                values.Add(includeOwner ? $"{item.Owner}:{item.Title}" : item.Title);
            }
        }

        return string.Join(">", values);
    }

    /// <summary>Gets the number of items currently exposed by the unconfigured default view.</summary>
    /// <returns>The default-view count.</returns>
    private int DefaultCount()
    {
        var count = 0;
        foreach (var item in DefaultView)
        {
            _ = item;
            count++;
        }

        return count;
    }

    /// <summary>Finds one stable source identity.</summary>
    /// <param name="id">The requested identity.</param>
    /// <returns>The matching item, or null.</returns>
    private WorkItem? FindById(int id)
    {
        foreach (var item in Source)
        {
            if (item.Id == id)
            {
                return item;
            }
        }

        return null;
    }

    /// <summary>Applies the current priority threshold through the canonical CollectionViewSource event.</summary>
    /// <param name="sender">The view source.</param>
    /// <param name="args">The candidate item.</param>
    private void OnFilter(object sender, FilterEventArgs args) =>
        args.Accepted = args.Item is WorkItem item && item.Priority >= _minimumPriority;

    /// <summary>Records the cancelable stage of a currency transition.</summary>
    /// <param name="sender">The view.</param>
    /// <param name="args">The currency change.</param>
    private void OnCurrentChanging(object? sender, CurrentChangingEventArgs args) =>
        EventTrace = $"CurrentChanging(cancelable={args.IsCancelable})";

    /// <summary>Records committed currency and refreshes bound summary properties.</summary>
    /// <param name="sender">The view.</param>
    /// <param name="args">The completed change.</param>
    private void OnCurrentChanged(object? sender, EventArgs args)
    {
        EventTrace = "CurrentChanged";
        RefreshSummary();
    }

    /// <summary>Records projected collection changes.</summary>
    /// <param name="sender">The view.</param>
    /// <param name="args">The projected change.</param>
    private void OnViewCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        EventTrace = $"CollectionChanged({args.Action})";
        RefreshSummary();
    }

    /// <summary>Restores the deterministic source items without replacing the collection.</summary>
    private void ResetSource()
    {
        Source.Clear();
        Source.Add(new(DesignId, "Design", "Architecture", DefaultMinimumPriority));
        Source.Add(new(ImplementId, "Implement", "Engineering", StrictMinimumPriority));
        Source.Add(new(ReviewId, "Review", "Quality", SecondIndex));
        Source.Add(new(ShipId, "Ship", "Operations", ReplacementPriority));
    }

    /// <summary>Publishes readable source, projection and currency summaries.</summary>
    private void RefreshSummary()
    {
        SourceOrder = Join(Source, includeOwner: false);
        ViewOrder = Join(View, includeOwner: View.SortDescriptions.Count > 0 && View.SortDescriptions[0].PropertyName == nameof(WorkItem.Owner));
        Currency = View.CurrentItem is WorkItem current
            ? $"{View.CurrentPosition}: {current.Title}"
            : $"{View.CurrentPosition}: none";
    }

    /// <summary>Commits a changed property and publishes its name.</summary>
    /// <typeparam name="T">The property type.</typeparam>
    /// <param name="storage">The current value.</param>
    /// <param name="value">The proposed value.</param>
    /// <param name="propertyName">The caller's property name.</param>
    private void Set<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
        {
            return;
        }

        storage = value;
        OnPropertyChanged(propertyName);
    }

    /// <summary>Publishes one changed property name.</summary>
    /// <param name="propertyName">The changed property.</param>
    private void OnPropertyChanged(string? propertyName) => PropertyChanged?.Invoke(this, new(propertyName));
}

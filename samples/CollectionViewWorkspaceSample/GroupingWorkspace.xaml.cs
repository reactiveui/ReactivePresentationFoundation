// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace CollectionViewWorkspaceSample;

/// <summary>Composes independent grouping controls over one mutable source.</summary>
public partial class GroupingWorkspace : UserControl
{
    /// <summary>The quality owner label used by mutation checks.</summary>
    private const string QualityOwner = "Quality";

    /// <summary>The replacement row identity.</summary>
    private const int ReplacementId = 5;

    /// <summary>The replacement row priority.</summary>
    private const int ReplacementPriority = 4;

    /// <summary>The inserted row identity.</summary>
    private const int InsertedId = 4;

    /// <summary>The inserted row priority.</summary>
    private const int InsertedPriority = 3;

    /// <summary>The shared mutable source owner.</summary>
    private readonly GroupingWorkspaceModel _model = new();

    /// <summary>The explicit owner-grouped view.</summary>
    private readonly ICollectionView _owners;

    /// <summary>The independent nested owner/priority view.</summary>
    private readonly ICollectionView _nested;

    /// <summary>The independent multi-membership view.</summary>
    private readonly ICollectionView _memberships;

    /// <summary>Initializes a new instance of the <see cref="GroupingWorkspace"/> class.</summary>
    public GroupingWorkspace()
    {
        InitializeComponent();
        _owners = OwnerView.Attach(_model);
        _nested = NestedView.Attach(_model);
        _memberships = MembershipView.Attach(_model);
        _ = _owners.MoveCurrentToFirst();
    }

    /// <summary>Gets the deterministic receipt from the most recent run.</summary>
    public string LastReceipt { get; private set; } = "grouping-not-run";

    /// <summary>Exercises nested groups, repeated membership, currency and source notifications.</summary>
    /// <returns>Whether every grouping check passed.</returns>
    public async Task<bool> RunScenarioAsync()
    {
        _model.Reset();
        var raw = CollectionViewSource.GetDefaultView(_model.Source);
        var checks = new List<(string Name, bool Passed)>
        {
            ("owner-groups", GroupingWorkspaceModel.Describe(_owners) == "Engineering[Design,Implement]|Quality[Review]"),
            ("nested-groups", GroupingWorkspaceModel.Describe(_nested) == "Engineering[2[Design],3[Implement]]|Quality[2[Review]]"),
            ("multi-membership", GroupingWorkspaceModel.Describe(_memberships) == "Planning[Design]|Shared[Design,Implement]|Delivery[Implement,Review]"),
            ("default-ungrouped", raw.Groups is null && raw.GroupDescriptions.Count == 0 && !ReferenceEquals(raw, _owners)),
        };
        _ = _owners.MoveCurrentTo(_model.Source[1]);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("grouped-currency", _owners.CurrentPosition == 1 && OwnerView.MatchesCurrency(_owners)));
        var retained = _owners.CurrentItem;
        AddRow();
        checks.Add((
            "grouped-add",
            GroupingWorkspaceModel.Describe(_owners) == "Engineering[Design,Implement]|Quality[Review,Ship]" &&
            ReferenceEquals(retained, _owners.CurrentItem)));
        _model.Source.Move(0, _model.Source.Count - 1);
        checks.Add(("grouped-move", GroupingWorkspaceModel.Describe(_owners) == "Engineering[Implement,Design]|Quality[Review,Ship]"));
        _model.Source[1] = new(ReplacementId, "Replacement", QualityOwner, ReplacementPriority, "Delivery");
        checks.Add(("grouped-replace", GroupingWorkspaceModel.Describe(_owners) == "Engineering[Implement,Design]|Quality[Replacement,Ship]"));
        _model.Source[0].Owner = QualityOwner;
        RefreshViews();
        checks.Add(("explicit-regroup", GroupingWorkspaceModel.Describe(_owners) == "Quality[Implement,Replacement,Ship]|Engineering[Design]"));
        _ = _owners.MoveCurrentTo(_model.Source[0]);
        _model.Source.RemoveAt(0);
        checks.Add((
            "grouped-remove",
            GroupingWorkspaceModel.Describe(_owners) == "Quality[Replacement,Ship]|Engineering[Design]" &&
            (_owners.CurrentItem is null || _owners.Contains(_owners.CurrentItem))));
        _model.Reset();
        _ = _owners.MoveCurrentToFirst();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("grouped-reset", GroupingWorkspaceModel.Describe(_owners) == "Engineering[Design,Implement]|Quality[Review]" && OwnerView.MatchesCurrency(_owners)));
        checks.Add(("default-independent", raw.Groups is null && raw.GroupDescriptions.Count == 0));
        var passed = true;
        var details = new List<string>();
        foreach (var check in checks)
        {
            passed &= check.Passed;
            details.Add($"{check.Name}={check.Passed}");
        }

        LastReceipt = $"grouping[{passed}] {string.Join(",", details)} | " +
            $"owners={GroupingWorkspaceModel.Describe(_owners)} | " +
            $"nested={GroupingWorkspaceModel.Describe(_nested)} | " +
            $"memberships={GroupingWorkspaceModel.Describe(_memberships)}";
        GroupingStatus.Text = LastReceipt;
        return passed;
    }

    /// <summary>Adds a row to an existing owner and two membership groups.</summary>
    private void AddRow() => _model.Source.Add(
        new(InsertedId, "Ship", QualityOwner, InsertedPriority, "Delivery", "Shared"));

    /// <summary>Explicitly rebuilds grouping after a source item's property changes.</summary>
    private void RefreshViews()
    {
        _owners.Refresh();
        _nested.Refresh();
        _memberships.Refresh();
    }

    /// <summary>Moves currency through the flattened grouped leaves.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnNext(object sender, RoutedEventArgs args) => _owners.MoveCurrentToNext();

    /// <summary>Inserts a grouped row.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnAdd(object sender, RoutedEventArgs args) => AddRow();

    /// <summary>Moves a source occurrence and rebuilds group order.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnMove(object sender, RoutedEventArgs args)
    {
        if (_model.Source.Count <= 1)
        {
            return;
        }

        _model.Source.Move(0, _model.Source.Count - 1);
    }

    /// <summary>Edits an owner and refreshes all independent views.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnRegroup(object sender, RoutedEventArgs args)
    {
        if (_model.Source.Count == 0)
        {
            return;
        }

        _model.Source[0].Owner = QualityOwner;
        RefreshViews();
    }

    /// <summary>Removes the current leaf from the shared source.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnRemove(object sender, RoutedEventArgs args)
    {
        if (_owners.CurrentItem is not WorkItem item)
        {
            return;
        }

        _ = _model.Source.Remove(item);
    }

    /// <summary>Restores the canonical grouped source.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnReset(object sender, RoutedEventArgs args) => _model.Reset();
}

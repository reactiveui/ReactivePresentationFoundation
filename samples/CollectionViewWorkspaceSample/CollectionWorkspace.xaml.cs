// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace CollectionViewWorkspaceSample;

/// <summary>Composes selectors, detail bindings, view controls and deterministic checks.</summary>
public partial class CollectionWorkspace : UserControl
{
    /// <summary>The independently owned model.</summary>
    private readonly CollectionWorkspaceModel _model = new();

    /// <summary>Initializes a new instance of the <see cref="CollectionWorkspace"/> class.</summary>
    public CollectionWorkspace()
    {
        InitializeComponent();
        DataContext = _model;
    }

    /// <summary>Gets the independently owned workspace model.</summary>
    public CollectionWorkspaceModel Model => _model;

    /// <summary>Gets the most recent deterministic receipt.</summary>
    public string LastReceipt { get; private set; } = "not-run";

    /// <summary>Sets the visible workspace label.</summary>
    /// <param name="title">The label.</param>
    public void Configure(string title) => WorkspaceTitle.Text = title;

    /// <summary>Runs the semantic scenario and waits for both selectors to consume currency notifications.</summary>
    /// <param name="name">The stable receipt name.</param>
    /// <returns>Whether the scenario and selectors agree.</returns>
    public async Task<bool> RunScenarioAsync(string name)
    {
        var passed = _model.RunScenario(name);
        var scenarioTrace = _model.EventTrace;
        _model.MoveFirst();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        passed &= ListView.MatchesCurrency(_model);
        LastReceipt = $"{name}[{passed}] {scenarioTrace} | source={_model.SourceOrder} | view={_model.ViewOrder} | currency={_model.Currency}";
        ScenarioStatus.Text = LastReceipt;
        return passed;
    }

    /// <summary>Moves to the previous view item.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnPrevious(object sender, RoutedEventArgs args) => _model.MovePrevious();

    /// <summary>Moves to the next view item.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnNext(object sender, RoutedEventArgs args) => _model.MoveNext();

    /// <summary>Toggles the filter.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnToggleFilter(object sender, RoutedEventArgs args) => _model.ToggleFilter();

    /// <summary>Applies two sort keys and a filter under a deferred refresh.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnDeferredCriteria(object sender, RoutedEventArgs args) => _model.ApplyDeferredCriteria();

    /// <summary>Restores priority-first sorting.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnPrioritySort(object sender, RoutedEventArgs args) => _model.ConfigureSort();

    /// <summary>Adds a high-priority row.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnAddUrgent(object sender, RoutedEventArgs args) => _model.AddUrgent();

    /// <summary>Moves a source row independently of the sorted projection.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnMoveSource(object sender, RoutedEventArgs args) => _model.MoveSourceFirstToLast();

    /// <summary>Promotes a row and explicitly refreshes the view.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnPromote(object sender, RoutedEventArgs args) => _model.PromoteAndRefresh();

    /// <summary>Replaces a source row.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnReplace(object sender, RoutedEventArgs args) => _model.ReplaceSecond();

    /// <summary>Removes the current row.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnRemove(object sender, RoutedEventArgs args) => _model.RemoveCurrent();

    /// <summary>Restores the deterministic state.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnReset(object sender, RoutedEventArgs args) => _model.Reset();
}

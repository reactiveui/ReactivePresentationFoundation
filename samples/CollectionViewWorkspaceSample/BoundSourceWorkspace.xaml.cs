// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace CollectionViewWorkspaceSample;

/// <summary>Composes a resource-bound view, synchronized selectors and slash-path detail bindings.</summary>
public partial class BoundSourceWorkspace : UserControl
{
    /// <summary>The expected first initial detail title.</summary>
    private const string InitialFirstTitle = "Bound plan";

    /// <summary>The expected second initial detail title.</summary>
    private const string InitialSecondTitle = "Bound implement";

    /// <summary>The expected first replacement detail title.</summary>
    private const string ReplacementFirstTitle = "Replacement plan";

    /// <summary>The number of rows in the initial source.</summary>
    private const int InitialSourceCount = 2;

    /// <summary>The number of rows in the replacement source.</summary>
    private const int ReplacementSourceCount = 3;

    /// <summary>The second view position.</summary>
    private const int SecondPosition = 1;

    /// <summary>The detached probe row identity.</summary>
    private const int DetachedProbeId = 999;

    /// <summary>The detached probe row priority.</summary>
    private const int DetachedProbePriority = 9;

    /// <summary>The independently owned source model.</summary>
    private readonly BoundSourceWorkspaceModel _model = new();

    /// <summary>The declarative resource whose Source is supplied exclusively by binding.</summary>
    private readonly CollectionViewSource _viewSource;

    /// <summary>Initializes a new instance of the <see cref="BoundSourceWorkspace"/> class.</summary>
    public BoundSourceWorkspace()
    {
        InitializeComponent();
        DataContext = _model;
        _viewSource = (CollectionViewSource)Resources["BoundRows"];
    }

    /// <summary>Gets the independently owned model.</summary>
    public BoundSourceWorkspaceModel Model => _model;

    /// <summary>Gets the most recent deterministic receipt.</summary>
    public string LastReceipt { get; private set; } = "bound-source-not-run";

    /// <summary>Sets the visible workspace label.</summary>
    /// <param name="title">The label.</param>
    public void Configure(string title) => WorkspaceTitle.Text = title;

    /// <summary>Checks that this control owns neither the model nor view resource used by another instance.</summary>
    /// <param name="other">The other composed control.</param>
    /// <returns>Whether all mutable owners are distinct.</returns>
    public bool IsIsolatedFrom(BoundSourceWorkspace other) =>
        !ReferenceEquals(_model, other._model) &&
        !ReferenceEquals(_model.Source, other._model.Source) &&
        !ReferenceEquals(_viewSource, other._viewSource) &&
        !ReferenceEquals(_viewSource.View, other._viewSource.View);

    /// <summary>Runs resource binding, slash path, currency, replacement and detachment checks.</summary>
    /// <param name="name">The stable receipt name.</param>
    /// <returns>Whether every check passed.</returns>
    public async Task<bool> RunScenarioAsync(string name)
    {
        _model.Reset();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var initialSource = _model.Source;
        var initialView = _viewSource.View;
        _ = initialView.MoveCurrentToFirst();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

        var checks = CreateInitialChecks(initialSource, initialView);
        await CheckNextCurrencyAsync(checks, initialView);
        var replacementView = await ReplaceSourceAndCheckAsync(checks, initialSource, initialView);
        await CheckDetachedIsolationAsync(checks, initialSource, replacementView);

        var passed = true;
        var details = new List<string>(checks.Count);
        foreach (var check in checks)
        {
            passed &= check.Passed;
            details.Add($"{check.Name}={check.Passed}");
        }

        LastReceipt = $"{name}[{passed}] {string.Join(",", details)} | source-replacements={_model.ReplacementCount} | detail={SlashTitle.Text}/{SlashOwner.Text}/P{SlashPriority.Text}";
        ScenarioStatus.Text = LastReceipt;
        return passed;
    }

    /// <summary>Counts the rows exposed by a view without relying on a concrete implementation.</summary>
    /// <param name="items">The view to enumerate.</param>
    /// <returns>The visible row count.</returns>
    private static int Count(IEnumerable items)
    {
        var count = 0;
        foreach (var item in items)
        {
            _ = item;
            count++;
        }

        return count;
    }

    /// <summary>Creates checks for the initial bound source and view state.</summary>
    /// <param name="initialSource">The initial model source.</param>
    /// <param name="initialView">The initial resource view.</param>
    /// <returns>The initial scenario checks.</returns>
    private List<(string Name, bool Passed)> CreateInitialChecks(IEnumerable initialSource, ICollectionView initialView) =>
        new()
        {
            ("bound-source", ReferenceEquals(_viewSource.Source, initialSource)),
            ("bound-view", ReferenceEquals(Rows.ItemsSource, initialView) && ReferenceEquals(Chooser.ItemsSource, initialView)),
            ("direct-source-binding", DirectSourceCount.Text == InitialSourceCount.ToString(CultureInfo.InvariantCulture)),
            ("initial-detail", DetailsMatch(InitialFirstTitle)),
            ("initial-currency", SelectorsMatch(initialView)),
        };

    /// <summary>Advances currency and records the corresponding selector and detail check.</summary>
    /// <param name="checks">The scenario checks.</param>
    /// <param name="initialView">The initial resource view.</param>
    /// <returns>A task that completes after bindings process the currency change.</returns>
    private async Task CheckNextCurrencyAsync(List<(string Name, bool Passed)> checks, ICollectionView initialView)
    {
        _ = initialView.MoveCurrentToNext();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("currency-next", initialView.CurrentPosition == SecondPosition && DetailsMatch(InitialSecondTitle) && SelectorsMatch(initialView)));
    }

    /// <summary>Replaces the source and records replacement and reattachment checks.</summary>
    /// <param name="checks">The scenario checks.</param>
    /// <param name="initialSource">The initial model source.</param>
    /// <param name="initialView">The initial resource view.</param>
    /// <returns>The replacement resource view.</returns>
    private async Task<ICollectionView> ReplaceSourceAndCheckAsync(
        List<(string Name, bool Passed)> checks,
        IEnumerable initialSource,
        ICollectionView initialView)
    {
        _model.ReplaceSource();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var replacementView = _viewSource.View;
        _ = replacementView.MoveCurrentToFirst();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add((
            "source-replacement",
            !ReferenceEquals(initialSource, _model.Source) &&
            !ReferenceEquals(initialView, replacementView) &&
            ReferenceEquals(_viewSource.Source, _model.Source)));
        checks.Add((
            "view-reattachment",
            ReferenceEquals(Rows.ItemsSource, replacementView) &&
            ReferenceEquals(Chooser.ItemsSource, replacementView) &&
            DirectSourceCount.Text == ReplacementSourceCount.ToString(CultureInfo.InvariantCulture) &&
            DetailsMatch(ReplacementFirstTitle) &&
            SelectorsMatch(replacementView)));

        return replacementView;
    }

    /// <summary>Mutates the detached source and records that the active view remains isolated.</summary>
    /// <param name="checks">The scenario checks.</param>
    /// <param name="initialSource">The original source that is now detached.</param>
    /// <param name="replacementView">The current resource view.</param>
    /// <returns>A task that completes after bindings process the detached mutation.</returns>
    private async Task CheckDetachedIsolationAsync(
        List<(string Name, bool Passed)> checks,
        IEnumerable initialSource,
        ICollectionView replacementView)
    {
        var replacementCount = Count(replacementView);
        if (initialSource is ObservableCollection<WorkItem> detachedSource)
        {
            detachedSource.Add(new(DetachedProbeId, "Detached probe", "Isolation", DetachedProbePriority));
        }

        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add((
            "detached-isolation",
            ReferenceEquals(_viewSource.Source, _model.Source) &&
            Count(replacementView) == replacementCount &&
            DetailsMatch(ReplacementFirstTitle)));
    }

    /// <summary>Checks slash paths against the equivalent explicit current-item path.</summary>
    /// <param name="expectedTitle">The expected current title.</param>
    /// <returns>Whether all rendered detail values agree.</returns>
    private bool DetailsMatch(string expectedTitle) =>
        SlashTitle.Text == expectedTitle &&
        ExplicitCurrentTitle.Text == expectedTitle &&
        !string.IsNullOrEmpty(SlashOwner.Text) &&
        !string.IsNullOrEmpty(SlashPriority.Text);

    /// <summary>Checks that both selectors follow the supplied view's currency.</summary>
    /// <param name="view">The resource view.</param>
    /// <returns>Whether selector selection and current item agree.</returns>
    private bool SelectorsMatch(ICollectionView view) =>
        ReferenceEquals(Rows.SelectedItem, view.CurrentItem) &&
        ReferenceEquals(Chooser.SelectedItem, view.CurrentItem);

    /// <summary>Moves resource-view currency backward.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnPrevious(object sender, RoutedEventArgs args) => _ = _viewSource.View.MoveCurrentToPrevious();

    /// <summary>Moves resource-view currency forward.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnNext(object sender, RoutedEventArgs args) => _ = _viewSource.View.MoveCurrentToNext();

    /// <summary>Replaces the model source and lets the resource binding reattach the view.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnReplaceSource(object sender, RoutedEventArgs args) => _model.ReplaceSource();

    /// <summary>Restores a fresh initial source.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnReset(object sender, RoutedEventArgs args) => _model.Reset();
}

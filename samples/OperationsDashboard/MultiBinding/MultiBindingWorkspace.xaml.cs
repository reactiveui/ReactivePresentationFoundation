// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace MultiBindingParitySample;

/// <summary>Composes editors, summaries and a gallery around independently owned source state.</summary>
public partial class MultiBindingWorkspace : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="MultiBindingWorkspace"/> class.</summary>
    public MultiBindingWorkspace()
    {
        InitializeComponent();
        DataContext = Model;
    }

    /// <summary>Gets this workspace's independently owned source model.</summary>
    public WorkspaceModel Model { get; } = new();

    /// <summary>Gets this workspace's resource-target expression for the isolation check.</summary>
    public MultiBindingExpression? ResourceExpression => Summary.ResourceExpression;

    /// <summary>Gets the most recent stable semantic receipt.</summary>
    public string LastReceipt { get; private set; } = "not-run";

    /// <summary>Sets the visible label.</summary>
    /// <param name="title">The workspace label.</param>
    public void Configure(string title) => WorkspaceTitle.Text = title;

    /// <summary>Runs repeatable semantic checks against actual controls and binding expressions.</summary>
    /// <param name="name">The stable receipt label.</param>
    /// <returns>Whether every check passed.</returns>
    public async Task<bool> RunScenarioAsync(string name)
    {
        Editor.EditNames("Ada", "Lovelace");
        Model.Person.Nickname = null;
        Model.Person.RowOffset = 0;
        Model.People[1].FirstName = "Grace";
        Summary.ApplyResourceBindings();
        Summary.RefreshOneTime();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var checks = new List<KeyValuePair<string, bool>>
        {
            new("initial", Summary.Normal == "Ada Lovelace" && Gallery.MatchesPeople(Model)),
        };
        Editor.EditNames("Katherine", "Johnson");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(new("liveEdit", Model.Person.FirstName == "Katherine" && Model.Person.LastName == "Johnson" && Summary.Normal == "Katherine Johnson"));
        checks.Add(new("parameter", Summary.LastFirst == "Johnson, Katherine"));
        checks.Add(new("format", Summary.Formatted == "Katherine | Johnson"));
        checks.Add(new("culture", Summary.Cultured == "Katherine Johnson (12,5)"));
        checks.Add(new("elementNames", Editor.Preview == "Katherine / Johnson"));
        checks.Add(new("fallback", Summary.Fallback == "Name unavailable"));
        checks.Add(new("nullPolicy", Summary.Alias == "No alias"));
        checks.Add(new("oneTimeFrozen", Summary.Frozen == "Ada Johnson"));
        Summary.RefreshOneTime();
        checks.Add(new("oneTimeRefresh", Summary.Frozen == "Katherine Johnson"));
        Model.Person.Nickname = "Kat";
        Model.Person.RowOffset = 1;
        Model.People[1].FirstName = "Amazing Grace";
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(new("nullToValue", Summary.Alias == "Kat"));
        checks.Add(new("attached", Summary.AttachedRow == 1));
        checks.Add(new("gallery", Gallery.MatchesPeople(Model)));
        checks.Add(new("getters", Summary.MatchesResource("Johnson, Katherine")));
        var previousExpression = Summary.ResourceExpression;
        Summary.ClearResourceBinding();
        Model.Person.LastName = "Coleman";
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(new("clear", Summary.MatchesDetached("Coleman, Katherine")));
        Summary.ApplyResourceBindings();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(new("reapply", Summary.MatchesResource("Coleman, Katherine") && !ReferenceEquals(previousExpression, Summary.ResourceExpression) && Gallery.MatchesPeople(Model)));
        var passed = checks.TrueForAll(static check => check.Value);
        LastReceipt = $"{name}[{passed}] {string.Join(",", checks.ConvertAll(static check => $"{check.Key}={check.Value}"))} | final={Summary.Normal}";
        ScenarioStatus.Text = LastReceipt;
        return passed;
    }

    /// <summary>Refreshes the explicit OneTime child.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnRefresh(object sender, RoutedEventArgs args) => Summary.RefreshOneTime();

    /// <summary>Clears only one resource target.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnClear(object sender, RoutedEventArgs args) => Summary.ClearResourceBinding();

    /// <summary>Reapplies the original keyed definition.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnReapply(object sender, RoutedEventArgs args) => Summary.ApplyResourceBindings();
}

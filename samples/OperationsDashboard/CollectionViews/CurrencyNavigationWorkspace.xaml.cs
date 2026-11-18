// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;

namespace CollectionViewWorkspaceSample;

/// <summary>Displays cancelable currency navigation using a composed scenario.</summary>
public partial class CurrencyNavigationWorkspace : UserControl
{
    /// <summary>The composed currency scenario.</summary>
    private readonly CurrencyNavigationScenario _scenario = new();

    /// <summary>Initializes a new instance of the <see cref="CurrencyNavigationWorkspace"/> class.</summary>
    public CurrencyNavigationWorkspace()
    {
        InitializeComponent();
        CurrencyItems.ItemsSource = _scenario.View;
        _scenario.View.CurrentChanged += (_, _) => UpdateState();
        UpdateState();
    }

    /// <summary>Gets the receipt from the latest deterministic scenario.</summary>
    public string LastReceipt => _scenario.LastReceipt;

    /// <summary>Runs the deterministic currency checks.</summary>
    /// <returns>Whether every currency check passed.</returns>
    public bool RunScenario()
    {
        var passed = _scenario.RunScenario();
        ScenarioStatus.Text = LastReceipt;
        UpdateState();
        return passed;
    }

    /// <summary>Refreshes visible currency diagnostics.</summary>
    private void UpdateState() => CurrencyState.Text =
        $"Current={_scenario.View.CurrentItem ?? "<none>"}; Position={_scenario.View.CurrentPosition}; " +
        $"BeforeFirst={_scenario.View.IsCurrentBeforeFirst}; AfterLast={_scenario.View.IsCurrentAfterLast}";

    /// <summary>Handles the workspace navigation action.</summary>
    /// <param name="sender">The action button.</param>
    /// <param name="args">The routed event.</param>
    private void OnPrevious(object sender, RoutedEventArgs args) => _ = _scenario.View.MoveCurrentToPrevious();

    /// <summary>Handles the workspace navigation action.</summary>
    /// <param name="sender">The action button.</param>
    /// <param name="args">The routed event.</param>
    private void OnNext(object sender, RoutedEventArgs args) => _ = _scenario.View.MoveCurrentToNext();

    /// <summary>Handles the workspace navigation action.</summary>
    /// <param name="sender">The action button.</param>
    /// <param name="args">The routed event.</param>
    private void OnRejectNext(object sender, RoutedEventArgs args) => ScenarioStatus.Text = $"Guard canceled navigation: {_scenario.RejectNext()}";

    /// <summary>Handles the workspace navigation action.</summary>
    /// <param name="sender">The action button.</param>
    /// <param name="args">The routed event.</param>
    private void OnRunScenario(object sender, RoutedEventArgs args) => _ = RunScenario();
}

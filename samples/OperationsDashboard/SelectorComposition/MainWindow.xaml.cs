// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace SelectorCompositionSample;

/// <summary>Runs two independent selector workspaces from one shared WPF/RPF source tree.</summary>
public partial class MainWindow : Window
{
    /// <summary>Prevents overlapping scenario runs.</summary>
    private bool _running;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        PrimaryWorkspace.Configure("Primary selection workspace");
        SecondaryWorkspace.Configure("Secondary selection workspace");
        Loaded += OnLoaded;
    }

    /// <summary>Resolves optional deterministic receipt output.</summary>
    /// <returns>The requested receipt path, or null.</returns>
    private static string? GetReceiptPath()
    {
        var path = Environment.GetEnvironmentVariable("RPF_SELECTOR_RECEIPT_PATH");
        if (!string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        const string Prefix = "--receipt=";
        foreach (var argument in Environment.GetCommandLineArgs())
        {
            if (argument.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                return argument[Prefix.Length..];
            }
        }

        return null;
    }

    /// <summary>Gets whether command-line or environment automation requested the full scenario.</summary>
    /// <returns>Whether to start the deterministic scenario.</returns>
    private static bool ShouldRunFullScenario()
    {
        foreach (var argument in Environment.GetCommandLineArgs())
        {
            if (string.Equals(argument, "--full", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return string.Equals(Environment.GetEnvironmentVariable("RPF_SELECTOR_SCENARIO"), "full", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Compares workspace entries by retained reference identity.</summary>
    /// <param name="snapshot">The prior ordered entries.</param>
    /// <param name="current">The current ordered entries.</param>
    /// <returns>Whether both sequences contain the same instances in the same order.</returns>
    private static bool EntriesMatch(SelectionEntry[] snapshot, ObservableCollection<SelectionEntry> current)
    {
        if (snapshot.Length != current.Count)
        {
            return false;
        }

        for (var index = 0; index < snapshot.Length; index++)
        {
            if (!ReferenceEquals(snapshot[index], current[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Captures the current workspace entries without a LINQ allocation path.</summary>
    /// <param name="entries">The entries to capture.</param>
    /// <returns>An ordered reference snapshot.</returns>
    private static SelectionEntry[] SnapshotEntries(ObservableCollection<SelectionEntry> entries)
    {
        var snapshot = new SelectionEntry[entries.Count];
        entries.CopyTo(snapshot, 0);
        return snapshot;
    }

    /// <summary>Starts requested automation after the window is loaded.</summary>
    /// <param name="sender">The loaded window.</param>
    /// <param name="args">The routed event.</param>
    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        if (!ShouldRunFullScenario())
        {
            return;
        }

        await RunFullScenarioAsync();
    }

    /// <summary>Runs the shared-source compatibility scenario.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private async void OnRunFullScenario(object sender, RoutedEventArgs args) => await RunFullScenarioAsync();

    /// <summary>Allows physical keyboard validation on the primary nested combo.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnFocusCombo(object sender, RoutedEventArgs args) => _ = PrimaryWorkspace.FocusCombo();

    /// <summary>Records real backend keyboard delivery separately from deterministic routed events.</summary>
    /// <param name="sender">The route node.</param>
    /// <param name="args">The physical key event.</param>
    private void OnWindowKeyUp(object sender, KeyEventArgs args) =>
        PhysicalKeyStatus.Text = $"Physical key: {args.Key} | modifiers={Keyboard.Modifiers}";

    /// <summary>Records every semantic check and verifies that changing one workspace cannot alter the other.</summary>
    /// <returns>The asynchronous scenario operation.</returns>
    private async Task RunFullScenarioAsync()
    {
        if (_running)
        {
            return;
        }

        _running = true;
        string receipt;
        try
        {
            var secondarySelection = SecondaryWorkspace.Model.SelectedItem;
            var secondaryEntries = SnapshotEntries(SecondaryWorkspace.Model.Entries);
            var primary = await PrimaryWorkspace.RunScenarioAsync("primary");
            var secondaryUnchanged = ReferenceEquals(secondarySelection, SecondaryWorkspace.Model.SelectedItem) &&
                EntriesMatch(secondaryEntries, SecondaryWorkspace.Model.Entries);
            var primarySelection = PrimaryWorkspace.Model.SelectedItem;
            var primaryEntries = SnapshotEntries(PrimaryWorkspace.Model.Entries);
            var secondary = await SecondaryWorkspace.RunScenarioAsync("secondary");
            var primaryUnchanged = ReferenceEquals(primarySelection, PrimaryWorkspace.Model.SelectedItem) &&
                EntriesMatch(primaryEntries, PrimaryWorkspace.Model.Entries);
            var isolated = secondaryUnchanged && primaryUnchanged &&
                !ReferenceEquals(PrimaryWorkspace.Model.Entries, SecondaryWorkspace.Model.Entries);
            var pass = primary && secondary && isolated;
            receipt = $"RPF_SELECTOR_RECEIPT {(pass ? "PASS" : "FAIL")} | {PrimaryWorkspace.LastReceipt} | {SecondaryWorkspace.LastReceipt} | isolated={isolated}";
        }
        catch (Exception exception)
        {
            receipt = $"RPF_SELECTOR_RECEIPT FAIL | {exception.GetType().Name}: {exception.Message}";
        }
        finally
        {
            _running = false;
        }

        FullScenarioStatus.Text = receipt;
        var path = OperationsDashboard.ReceiptPath.Resolve(GetReceiptPath());
        if (!string.IsNullOrWhiteSpace(path))
        {
            await using var stream = new System.IO.FileStream(path, System.IO.FileMode.CreateNew, System.IO.FileAccess.Write, System.IO.FileShare.None);
        await using var writer = new System.IO.StreamWriter(stream);
        await writer.WriteAsync(receipt);
        }

        _ = PrimaryWorkspace.FocusCombo();
    }
}

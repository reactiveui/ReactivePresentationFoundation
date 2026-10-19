// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace CollectionViewWorkspaceSample;

/// <summary>Hosts two independent reusable collection-view workspaces.</summary>
public partial class MainWindow : Window
{
    /// <summary>Prevents overlapping scenario runs.</summary>
    private bool _running;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        PrimaryWorkspace.Configure("Primary collection workspace");
        SecondaryWorkspace.Configure("Secondary collection workspace");
        Loaded += OnLoaded;
    }

    /// <summary>Gets whether deterministic automation was requested.</summary>
    /// <returns>Whether the full scenario should run.</returns>
    private static bool ShouldRunFullScenario()
    {
        foreach (var argument in Environment.GetCommandLineArgs())
        {
            if (string.Equals(argument, "--full", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return string.Equals(Environment.GetEnvironmentVariable("RPF_COLLECTION_VIEW_SCENARIO"), "full", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Resolves the optional receipt output path.</summary>
    /// <returns>The requested path, or null.</returns>
    private static string? GetReceiptPath()
    {
        var path = Environment.GetEnvironmentVariable("RPF_COLLECTION_VIEW_RECEIPT_PATH");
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

    /// <summary>Runs requested deterministic automation once the visual tree is ready.</summary>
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

    /// <summary>Runs both workspaces from the visible command.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private async void OnRunFullScenario(object sender, RoutedEventArgs args) => await RunFullScenarioAsync();

    /// <summary>Runs both semantic scenarios and proves their state remains isolated.</summary>
    /// <returns>The asynchronous operation.</returns>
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
            receipt = await CreateReceiptAsync();
        }
        catch (Exception exception)
        {
            receipt = $"RPF_COLLECTION_VIEW_RECEIPT FAIL | {exception.GetType().Name}: {exception.Message}";
        }
        finally
        {
            _running = false;
        }

        FullScenarioStatus.Text = receipt;
        var path = GetReceiptPath();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        await System.IO.File.WriteAllTextAsync(path, receipt);
    }

    /// <summary>Runs both workspaces while retaining before-and-after isolation snapshots.</summary>
    /// <returns>The complete receipt.</returns>
    private async Task<string> CreateReceiptAsync()
    {
        var secondarySource = SecondaryWorkspace.Model.SourceOrder;
        var secondaryView = SecondaryWorkspace.Model.ViewOrder;
        var primary = await PrimaryWorkspace.RunScenarioAsync("primary");
        var secondaryUnaffected = SecondaryWorkspace.Model.SourceOrder == secondarySource && SecondaryWorkspace.Model.ViewOrder == secondaryView;
        var primarySource = PrimaryWorkspace.Model.SourceOrder;
        var primaryView = PrimaryWorkspace.Model.ViewOrder;
        var secondary = await SecondaryWorkspace.RunScenarioAsync("secondary");
        var primaryUnaffected = PrimaryWorkspace.Model.SourceOrder == primarySource && PrimaryWorkspace.Model.ViewOrder == primaryView;
        var isolated = primaryUnaffected && secondaryUnaffected &&
            !ReferenceEquals(PrimaryWorkspace.Model.Source, SecondaryWorkspace.Model.Source) &&
            !ReferenceEquals(PrimaryWorkspace.Model.View, SecondaryWorkspace.Model.View);
        var grouping = await GroupingExamples.RunScenarioAsync();
        var passed = primary && secondary && isolated && grouping;
        return $"RPF_COLLECTION_VIEW_RECEIPT {(passed ? "PASS" : "FAIL")} | {PrimaryWorkspace.LastReceipt} | {SecondaryWorkspace.LastReceipt} | isolated={isolated} | {GroupingExamples.LastReceipt}";
    }
}

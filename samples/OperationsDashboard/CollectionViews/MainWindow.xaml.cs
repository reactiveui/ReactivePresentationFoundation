// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Data;
using System.Windows;
using System.Windows.Data;

namespace CollectionViewWorkspaceSample;

/// <summary>Hosts two independent reusable collection-view workspaces.</summary>
public partial class MainWindow : Window
{
    /// <summary>Prevents overlapping scenario runs.</summary>
    private bool _running;

    /// <summary>A binding-list view over rows with a string filter.</summary>
    private readonly BindingListCollectionView _dataView;

    /// <summary>Whether the active-row filter is selected.</summary>
    private bool _filterActive;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        var table = new DataTable();
        _ = table.Columns.Add("Name", typeof(string));
        _ = table.Columns.Add("Active", typeof(bool));
        _ = table.Rows.Add("North", true);
        _ = table.Rows.Add("South", false);
        _ = table.Rows.Add("West", true);
        _dataView = new BindingListCollectionView(table.DefaultView);
        PrimaryWorkspace.Configure("Primary collection workspace");
        SecondaryWorkspace.Configure("Secondary collection workspace");
        PrimaryBoundSourceWorkspace.Configure("Primary declarative source workspace");
        SecondaryBoundSourceWorkspace.Configure("Secondary declarative source workspace");
        Loaded += OnLoaded;
    }

    /// <summary>Runs both semantic scenarios and proves their state remains isolated.</summary>
    /// <returns>The asynchronous operation.</returns>
    internal async Task RunFullScenarioAsync()
    {
        if (_running)
        {
            return;
        }

        _running = true;
        var receipt = await CreateReceiptWithFallbackAsync();
        await PublishReceiptAsync(receipt);
        CloseAfterReceiptIfRequested();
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

    /// <summary>Gets whether automation should close the window after writing its receipt.</summary>
    /// <returns>Whether the process should exit after the scenario.</returns>
    private static bool ShouldExitAfterReceipt()
    {
        foreach (var argument in Environment.GetCommandLineArgs())
        {
            if (string.Equals(argument, "--exit-after-receipt", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Toggles a custom filter supplied to an underlying binding-list view.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnToggleDataFilter(object sender, RoutedEventArgs args)
    {
        _filterActive = !_filterActive;
        _dataView.CustomFilter = _filterActive ? "Active = true" : null!;
        DataFilterStatus.Text = $"Data rows: {_dataView.Count}";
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

    /// <summary>Closes the automation window when the caller requested a bounded run.</summary>
    private void CloseAfterReceiptIfRequested()
    {
        if (!ShouldExitAfterReceipt())
        {
            return;
        }

        Close();
    }

    /// <summary>Creates the scenario receipt and converts scenario failures into a receipt.</summary>
    /// <returns>The scenario receipt.</returns>
    private async Task<string> CreateReceiptWithFallbackAsync()
    {
        try
        {
            return await CreateReceiptAsync();
        }
        catch (Exception exception)
        {
            return $"RPF_COLLECTION_VIEW_RECEIPT FAIL | {exception.GetType().Name}: {exception.Message}";
        }
        finally
        {
            _running = false;
        }
    }

    /// <summary>Displays the receipt and writes it to the requested path.</summary>
    /// <param name="receipt">The completed receipt.</param>
    /// <returns>A task that completes after the optional receipt file is written.</returns>
    private async Task PublishReceiptAsync(string receipt)
    {
        FullScenarioStatus.Text = receipt;
        var path = OperationsDashboard.ReceiptPath.Resolve(GetReceiptPath());
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        await using var stream = new System.IO.FileStream(path, System.IO.FileMode.CreateNew, System.IO.FileAccess.Write, System.IO.FileShare.None);
        await using var writer = new System.IO.StreamWriter(stream);
        await writer.WriteAsync(receipt);
    }

    /// <summary>Runs both workspaces while retaining before-and-after isolation snapshots.</summary>
    /// <returns>The complete receipt.</returns>
    private async Task<string> CreateReceiptAsync()
    {
        var classic = await RunClassicWorkspacesAsync();
        var bound = await RunBoundWorkspacesAsync();
        var grouping = await GroupingExamples.RunScenarioAsync();
        var editable = EditableCollectionExample.RunScenario();
        var xmlProvider = await XmlProviderExample.RunScenarioAsync();
        var composite = await CompositeExample.RunScenarioAsync();
        var currency = CurrencyNavigationExample.RunScenario();
        var passed = classic == (true, true, true) && bound == (true, true, true) &&
            grouping && editable && xmlProvider && composite && currency;
        return string.Join(" | ", new[]
        {
            $"RPF_COLLECTION_VIEW_RECEIPT {(passed ? "PASS" : "FAIL")}",
            PrimaryWorkspace.LastReceipt,
            SecondaryWorkspace.LastReceipt,
            $"isolated={classic.Isolated}",
            PrimaryBoundSourceWorkspace.LastReceipt,
            SecondaryBoundSourceWorkspace.LastReceipt,
            $"bound-isolated={bound.Isolated}",
            GroupingExamples.LastReceipt,
            EditableCollectionExample.LastReceipt,
            XmlProviderExample.LastReceipt,
            CompositeExample.LastReceipt,
            CurrencyNavigationExample.LastReceipt,
        });
    }

    /// <summary>Runs the original collection-view workspaces and checks instance isolation.</summary>
    /// <returns>The two scenario results and their isolation result.</returns>
    private async Task<(bool Primary, bool Secondary, bool Isolated)> RunClassicWorkspacesAsync()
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
        return (primary, secondary, isolated);
    }

    /// <summary>Runs the declaratively bound workspaces and checks instance isolation.</summary>
    /// <returns>The two scenario results and their isolation result.</returns>
    private async Task<(bool Primary, bool Secondary, bool Isolated)> RunBoundWorkspacesAsync()
    {
        var secondaryBoundSource = SecondaryBoundSourceWorkspace.Model.Source;
        var primaryBound = await PrimaryBoundSourceWorkspace.RunScenarioAsync("primary-bound");
        var secondaryBoundUnaffected = ReferenceEquals(secondaryBoundSource, SecondaryBoundSourceWorkspace.Model.Source);
        var primaryBoundSource = PrimaryBoundSourceWorkspace.Model.Source;
        var secondaryBound = await SecondaryBoundSourceWorkspace.RunScenarioAsync("secondary-bound");
        var primaryBoundUnaffected = ReferenceEquals(primaryBoundSource, PrimaryBoundSourceWorkspace.Model.Source);
        var boundIsolated = primaryBoundUnaffected && secondaryBoundUnaffected &&
            PrimaryBoundSourceWorkspace.IsIsolatedFrom(SecondaryBoundSourceWorkspace);
        return (primaryBound, secondaryBound, boundIsolated);
    }
}

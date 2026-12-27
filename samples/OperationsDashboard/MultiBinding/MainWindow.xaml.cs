// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace MultiBindingParitySample;

/// <summary>Hosts two independent workspaces and emits deterministic parity receipts.</summary>
public partial class MainWindow : Window
{
    /// <summary>Prevents overlapping scenario runs.</summary>
    private bool _running;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        PrimaryWorkspace.Configure("Primary name workspace");
        SecondaryWorkspace.Configure("Secondary name workspace");
        Loaded += OnLoaded;
    }

    /// <summary>Runs both workspaces and writes the visible, console and optional file receipt.</summary>
    /// <returns>The asynchronous operation.</returns>
    internal async Task RunFullScenarioAsync()
    {
        if (_running)
        {
            return;
        }

        _running = true;
        string receipt;
        try
        {
            var secondaryBefore = SecondaryWorkspace.Model.Snapshot;
            var primary = await PrimaryWorkspace.RunScenarioAsync("primary");
            var secondaryUnchanged = SecondaryWorkspace.Model.Snapshot == secondaryBefore;
            var primaryBefore = PrimaryWorkspace.Model.Snapshot;
            var secondary = await SecondaryWorkspace.RunScenarioAsync("secondary");
            var isolated = AreWorkspacesIndependent(secondaryUnchanged, primaryBefore);
            receipt = $"RPF_MULTI_BINDING_RECEIPT {(primary && secondary && isolated ? "PASS" : "FAIL")} | {PrimaryWorkspace.LastReceipt} | {SecondaryWorkspace.LastReceipt} | isolated={isolated}";
        }
        catch (Exception exception)
        {
            receipt = $"RPF_MULTI_BINDING_RECEIPT FAIL | {exception.GetType().Name}: {exception.Message}";
        }
        finally
        {
            _running = false;
        }

        FullScenarioStatus.Text = receipt;
        await WriteReceiptAsync(receipt);
    }

    /// <summary>Resolves the optional receipt output path.</summary>
    /// <returns>The requested file path, or null.</returns>
    private static string? GetReceiptPath()
    {
        const string Prefix = "--receipt=";
        foreach (var argument in Environment.GetCommandLineArgs())
        {
            if (argument.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                return argument[Prefix.Length..];
            }
        }

        return Environment.GetEnvironmentVariable("RPF_MULTI_BINDING_RECEIPT_PATH");
    }

    /// <summary>Checks whether command-line or environment automation was requested.</summary>
    /// <returns>Whether the complete scenario should start after loading.</returns>
    private static bool IsFullScenarioRequested()
    {
        foreach (var argument in Environment.GetCommandLineArgs())
        {
            if (string.Equals(argument, "--full", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return string.Equals(Environment.GetEnvironmentVariable("RPF_MULTI_BINDING_SCENARIO"), "full", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Persists an optional receipt and publishes it to debugger listeners.</summary>
    /// <param name="receipt">The complete semantic receipt.</param>
    /// <returns>The asynchronous file operation.</returns>
    private static async Task WriteReceiptAsync(string receipt)
    {
        System.Diagnostics.Trace.WriteLine(receipt);
        var path = OperationsDashboard.ReceiptPath.Resolve(GetReceiptPath());
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        await using var stream = new System.IO.FileStream(path, System.IO.FileMode.CreateNew, System.IO.FileAccess.Write, System.IO.FileShare.None);
        await using var writer = new System.IO.StreamWriter(stream);
        await writer.WriteAsync(receipt);
    }

    /// <summary>Starts requested automation when all controls have entered the visual tree.</summary>
    /// <param name="sender">The loaded window.</param>
    /// <param name="args">The routed event.</param>
    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        if (!IsFullScenarioRequested())
        {
            return;
        }

        await RunFullScenarioAsync();
    }

    /// <summary>Runs the full scenario from the visible command.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private async void OnRunFullScenario(object sender, RoutedEventArgs args) => await RunFullScenarioAsync();

    /// <summary>Checks source and expression ownership after both scenarios have completed.</summary>
    /// <param name="secondaryUnchanged">Whether the second model survived the first scenario.</param>
    /// <param name="primaryBeforeSecondary">The primary snapshot before the second scenario.</param>
    /// <returns>Whether both workspaces retained independent state.</returns>
    private bool AreWorkspacesIndependent(bool secondaryUnchanged, string primaryBeforeSecondary) =>
        secondaryUnchanged && PrimaryWorkspace.Model.Snapshot == primaryBeforeSecondary &&
        !ReferenceEquals(PrimaryWorkspace.Model, SecondaryWorkspace.Model) &&
        !ReferenceEquals(PrimaryWorkspace.Model.People, SecondaryWorkspace.Model.People) &&
        !ReferenceEquals(PrimaryWorkspace.Model.Person, SecondaryWorkspace.Model.Person) &&
        PrimaryWorkspace.ResourceExpression is not null && SecondaryWorkspace.ResourceExpression is not null &&
        !ReferenceEquals(PrimaryWorkspace.ResourceExpression, SecondaryWorkspace.ResourceExpression);
}

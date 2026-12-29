// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;
using System.Windows.Threading;

namespace RoutedCommandParitySample;

/// <summary>Hosts two reusable command routes from one shared WPF/RPF source tree.</summary>
public partial class MainWindow : System.Windows.Window
{
    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        PrimaryWorkspace.Configure("Primary command workspace", "primary ready");
        SecondaryWorkspace.Configure("Secondary command workspace", "secondary ready");
        Loaded += OnLoaded;
    }

    /// <summary>Writes an optional automation receipt without changing the interactive sample.</summary>
    /// <param name="receipt">The deterministic receipt.</param>
    private static void WriteReceipt(string receipt)
    {
        var path = OperationsDashboard.ReceiptPath.Resolve(GetReceiptPath());
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        using var stream = new System.IO.FileStream(path, System.IO.FileMode.CreateNew, System.IO.FileAccess.Write, System.IO.FileShare.None);
        using var writer = new System.IO.StreamWriter(stream);
        writer.Write(receipt);
    }

    /// <summary>Resolves the optional receipt path from the environment or command line.</summary>
    /// <returns>The requested receipt path, or null when automation output is disabled.</returns>
    private static string? GetReceiptPath()
    {
        var environmentPath = Environment.GetEnvironmentVariable("RPF_ROUTED_COMMAND_RECEIPT_PATH");
        if (!string.IsNullOrWhiteSpace(environmentPath))
        {
            return environmentPath;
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

    /// <summary>Starts the deterministic scenario after layout and command-source initialization.</summary>
    /// <param name="sender">The loaded window.</param>
    /// <param name="args">The routed event data.</param>
    private void OnLoaded(object sender, System.Windows.RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        _ = PrimaryWorkspace.FocusEditor();
        var runFull = string.Equals(
            Environment.GetEnvironmentVariable("RPF_ROUTED_COMMAND_SCENARIO"),
            "full",
            StringComparison.OrdinalIgnoreCase) ||
            Environment.GetCommandLineArgs().Contains("--full", StringComparer.OrdinalIgnoreCase);
        if (!runFull)
        {
            return;
        }

        _ = Dispatcher.BeginInvoke((Action)RunFullScenario, DispatcherPriority.ApplicationIdle);
    }

    /// <summary>Runs both independent command routes.</summary>
    /// <param name="sender">The scenario button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnRunFullScenario(object sender, System.Windows.RoutedEventArgs args) => RunFullScenario();

    /// <summary>Returns keyboard focus to the primary nested editor.</summary>
    /// <param name="sender">The focus button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnFocusPrimary(object sender, System.Windows.RoutedEventArgs args) => _ = PrimaryWorkspace.FocusEditor();

    /// <summary>Publishes the physical key identity and modifier state supplied by each backend.</summary>
    /// <param name="sender">The window route node.</param>
    /// <param name="args">The physical key state.</param>
    private void OnWindowKeyUp(object sender, KeyEventArgs args)
    {
        if (args.Key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or
            Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)
        {
            return;
        }

        PhysicalKeyStatus.Text = $"Physical key: {args.Key} | modifiers={Keyboard.Modifiers} | handled={args.Handled}";
    }

    /// <summary>Verifies two composed UserControls remain isolated while exposing identical behavior.</summary>
    private void RunFullScenario()
    {
        var primaryPass = PrimaryWorkspace.RunScenario("primary");
        var primaryReceipt = PrimaryWorkspace.LastReceipt;
        var secondaryPass = SecondaryWorkspace.RunScenario("secondary");
        var secondaryReceipt = SecondaryWorkspace.LastReceipt;
        var isolated = primaryReceipt.Contains("primary=PASS", StringComparison.Ordinal) &&
            secondaryReceipt.Contains("secondary=PASS", StringComparison.Ordinal) &&
            !primaryReceipt.Contains("secondary", StringComparison.Ordinal) &&
            !secondaryReceipt.Contains("primary", StringComparison.Ordinal);
        var pass = primaryPass && secondaryPass && isolated;
        FullScenarioStatus.Text = $"Full routed-command scenario: {(pass ? "PASS" : "FAIL")} | " +
            $"primary={primaryPass} | secondary={secondaryPass} | isolated={isolated}";
        WriteReceipt($"RPF_ROUTED_COMMAND_RECEIPT {(pass ? "PASS" : "FAIL")} | {primaryReceipt} | {secondaryReceipt} | isolated={isolated}");
    }
}

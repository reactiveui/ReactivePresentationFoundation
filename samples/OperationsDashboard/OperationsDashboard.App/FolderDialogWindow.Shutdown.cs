// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>Hosts a bounded dispatcher experiment without stopping the showcase's own dispatcher.</summary>
public sealed partial class FolderDialogWindow : IDisposable
{
    /// <summary>Stops owned experiments when their workspace closes.</summary>
    private readonly CancellationTokenSource _shutdownLifetime = new();

    /// <summary>The isolated process runner.</summary>
    private readonly FolderDialogShutdownRunner _shutdownRunner = new();

    /// <summary>The actual owned experiment action.</summary>
    private readonly Button _shutdownOwned = new() { Content = "Owned chooser shutdown", Padding = new Thickness(8) };

    /// <summary>The actual ownerless experiment action.</summary>
    private readonly Button _shutdownOwnerless = new() { Content = "Ownerless chooser shutdown", Padding = new Thickness(8), Margin = new Thickness(8, 0, 0, 0) };

    /// <summary>The bounded run's visible observation receipt.</summary>
    private readonly TextBlock _shutdownReport = new() { Text = "No isolated experiment has run.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black };

    /// <summary>Whether this workspace has released its experiment lifetime.</summary>
    private bool _shutdownDisposed;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_shutdownDisposed) return;
        _shutdownDisposed = true;
        StopShutdownExperiment(this, EventArgs.Empty);
    }

    /// <summary>Adds the same-application experiment to the existing folder workspace.</summary>
    /// <param name="panel">The existing workspace panel.</param>
    private void AddShutdownExperiment(Panel panel)
    {
        panel.Children.Add(new TextBlock { Text = "Isolated dispatcher shutdown", FontSize = 18, Foreground = Brushes.Black, Margin = new Thickness(0, 16, 0, 8) });
        panel.Children.Add(new TextBlock
        {
            Text = "Open a chooser in an isolated instance of this showcase. After two seconds it requests its own dispatcher shutdown. " +
                "Choose a folder or cancel to observe the result and lifecycle flags. The experiment uses Application.Run, so an active chooser may remain open until you respond. " +
                "A 30-second limit stops only that isolated instance; this showcase keeps running. Available on Windows and Linux.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Black,
        });
        var actions = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
        _shutdownOwned.Click += RunOwnedShutdown;
        _shutdownOwnerless.Click += RunOwnerlessShutdown;
        var supported = OperatingSystem.IsWindows() || OperatingSystem.IsLinux();
        _shutdownOwned.IsEnabled = supported;
        _shutdownOwnerless.IsEnabled = supported;
        actions.Children.Add(_shutdownOwned);
        actions.Children.Add(_shutdownOwnerless);
        panel.Children.Add(actions);
        panel.Children.Add(_shutdownReport);
        Closed += ShutdownWorkspaceClosed;
    }

    /// <summary>Runs the explicitly owned chooser scenario.</summary>
    /// <param name="sender">The action button.</param>
    /// <param name="args">The routed action.</param>
    private async void RunOwnedShutdown(object sender, RoutedEventArgs args) => await RunShutdownExperiment(true);

    /// <summary>Runs the ownerless chooser scenario.</summary>
    /// <param name="sender">The action button.</param>
    /// <param name="args">The routed action.</param>
    private async void RunOwnerlessShutdown(object sender, RoutedEventArgs args) => await RunShutdownExperiment(false);

    /// <summary>Publishes actual results without changing the showcase application lifetime.</summary>
    /// <param name="owned">Whether the isolated chooser receives an owner.</param>
    /// <returns>The bounded experiment task.</returns>
    private async Task RunShutdownExperiment(bool owned)
    {
        _shutdownOwned.IsEnabled = false;
        _shutdownOwnerless.IsEnabled = false;
        _shutdownReport.Text = "Isolated chooser running. Choose or cancel there; this workspace remains independent. The experiment stops after 30 seconds.";
        try
        {
            var result = await _shutdownRunner.RunAsync(owned, _shutdownLifetime.Token);
            var heading = result.Outcome switch
            {
                FolderShutdownOutcome.Completed => "Isolated instance completed",
                FolderShutdownOutcome.TimeLimit => "Time limit reached; isolated instance stopped (not a native chooser cancellation result)",
                FolderShutdownOutcome.Stopped => "Experiment stopped with the workspace",
                _ => "Isolated instance failed",
            };
            _shutdownReport.Text = $"{heading}; exit code {result.ExitCode}.{Environment.NewLine}{result.Transcript}{Environment.NewLine}Receipt: {result.ReceiptPath}";
        }
        catch (Exception exception)
        {
            _shutdownReport.Text = $"The isolated experiment could not complete: {exception.Message}";
        }
        finally
        {
            if (!_shutdownLifetime.IsCancellationRequested)
            {
                _shutdownOwned.IsEnabled = true;
                _shutdownOwnerless.IsEnabled = true;
            }
        }
    }

    private void ShutdownWorkspaceClosed(object? sender, EventArgs args) => Dispose();

    /// <summary>Stops only experiments launched by this workspace.</summary>
    /// <param name="sender">The workspace.</param>
    /// <param name="args">The close notification.</param>
    private void StopShutdownExperiment(object? sender, EventArgs args)
    {
        _shutdownOwned.Click -= RunOwnedShutdown;
        _shutdownOwnerless.Click -= RunOwnerlessShutdown;
        Closed -= ShutdownWorkspaceClosed;
        try
        {
            _shutdownLifetime.Cancel();
        }
        finally
        {
            _shutdownLifetime.Dispose();
        }
    }
}

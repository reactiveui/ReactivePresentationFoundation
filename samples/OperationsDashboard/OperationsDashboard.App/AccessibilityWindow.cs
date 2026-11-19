// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace OperationsDashboard.App;

/// <summary>Lets an operator start and stop the Linux accessibility bridge.</summary>
internal sealed class AccessibilityWindow : Window, IDisposable
{
    private readonly TextBox _address = new() { Width = 500, Margin = new Thickness(0, 8, 0, 8) };
    private readonly TextBlock _output = new() { Text = "Accessibility bridge stopped.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
    private readonly Button _start = new() { Content = "Start bridge", Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _watch = new() { Content = "Watch accessibility settings", Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 8, 0) };
    private readonly Button _stop = new() { Content = "Stop bridge", Padding = new Thickness(12, 4, 12, 4), IsEnabled = false };
    private readonly CancellationTokenSource _lifetime = new();
    private readonly System.Windows.Threading.DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(1) };
#if RPF_DASHBOARD_ATSPI
    private RPF.Linux.AtSpi.AtSpiBridge? _bridge;
    private RPF.Linux.AtSpi.AtSpiBridgeWatcher? _watcher;
#endif
    private Task _shutdown = Task.CompletedTask;
    private bool _busy;
    private bool _closed;

    /// <summary>Creates the accessibility workspace without connecting to a bus.</summary>
    internal AccessibilityWindow()
    {
        Title = "Accessibility bridge";
        Width = 760;
        Height = 420;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Accessibility bridge", FontSize = 24 });
        panel.Children.Add(new TextBlock { Text = "Expose this application to Linux assistive technology for this session.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) });
        panel.Children.Add(new TextBlock { Text = "Accessibility bus address (optional):" });
        panel.Children.Add(_address);
        var actions = new StackPanel { Orientation = Orientation.Horizontal };
        _start.Click += async (_, _) => await StartAsync();
        _watch.Click += async (_, _) => await WatchAsync();
        _stop.Click += async (_, _) => await StopAsync();
        _statusTimer.Tick += (_, _) => RefreshWatcherStatus();
        actions.Children.Add(_start);
        actions.Children.Add(_watch);
        actions.Children.Add(_stop);
        panel.Children.Add(actions);
        panel.Children.Add(_output);
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = panel };
        Closed += (_, _) => Dispose();
    }

    /// <summary>Gets the displayed status for the showcase probe.</summary>
    internal string Status => _output.Text;

    /// <summary>Gets or sets an optional private accessibility bus address.</summary>
    internal string Address { get => _address.Text; set => _address.Text = value; }

    /// <summary>Gets whether the bridge is currently serving.</summary>
    internal bool IsServing
    {
        get
        {
#if RPF_DASHBOARD_ATSPI
            return _bridge is not null || _watcher?.IsServing == true;
#else
            return false;
#endif
        }
    }

    /// <summary>Gets whether the workspace is watching accessibility settings.</summary>
    internal bool IsWatching
    {
        get
        {
#if RPF_DASHBOARD_ATSPI
            return _watcher is not null;
#else
            return false;
#endif
        }
    }

    /// <summary>Gets whether bridge startup is still in progress.</summary>
    internal bool IsStarting => _busy;

    /// <summary>Gets the asynchronous release of a watcher after the workspace closes.</summary>
    internal Task Shutdown => _shutdown;

    /// <summary>Starts the bridge and handles cancellation if the window closes during startup.</summary>
    /// <returns>The asynchronous start task.</returns>
    internal async Task StartAsync()
    {
        if (_busy || _closed || IsServing || IsWatching) return;
        _busy = true;
        UpdateButtons();
        _output.Text = "Starting accessibility bridge...";
        try
        {
#if RPF_DASHBOARD_ATSPI
            if (!OperatingSystem.IsLinux())
            {
                _output.Text = "The accessibility bridge is available on Linux.";
                return;
            }

            if (Application.Current is not { } application)
            {
                _output.Text = "No application is available to expose.";
                return;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            var options = new RPF.Linux.AtSpi.AtSpiBridgeOptions
            {
                ApplicationName = "Nexus Operations",
                BusAddress = string.IsNullOrWhiteSpace(_address.Text) ? null : _address.Text,
            };
            var bridge = await RPF.Linux.AtSpi.AtSpiBridge.StartAsync(application, options, timeout.Token);
            if (_closed)
            {
                bridge?.Dispose();
                return;
            }

            _bridge = bridge;
            _output.Text = IsServing ? "Accessibility bridge running." : "No accessibility bus is available.";
#else
            await Task.CompletedTask;
            _output.Text = "The accessibility bridge is available in the Linux portable build.";
#endif
        }
        catch (OperationCanceledException)
        {
            if (!_closed) _output.Text = "Starting the accessibility bridge was cancelled or timed out.";
        }
        catch (Exception error)
        {
            if (!_closed) _output.Text = $"Accessibility bridge failed: {error.Message}";
        }
        finally
        {
            _busy = false;
            if (_closed) _lifetime.Dispose();
            else
            {
                UpdateButtons();
            }
        }
    }

    /// <summary>Starts monitoring desktop accessibility settings.</summary>
    /// <returns>The asynchronous setup task.</returns>
    internal async Task WatchAsync()
    {
        if (_busy || _closed || IsServing || IsWatching) return;
        _busy = true;
        UpdateButtons();
        _output.Text = "Starting accessibility watcher...";
        try
        {
#if RPF_DASHBOARD_ATSPI
            if (!OperatingSystem.IsLinux() || Application.Current is not { } application)
            {
                _output.Text = "The accessibility watcher is available on Linux.";
                return;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            var options = new RPF.Linux.AtSpi.AtSpiBridgeOptions
            {
                ApplicationName = "Nexus Operations",
                BusAddress = string.IsNullOrWhiteSpace(_address.Text) ? null : _address.Text,
            };
            var watcher = await RPF.Linux.AtSpi.AtSpiBridgeWatcher.WatchAsync(application, options, timeout.Token);
            if (_closed)
            {
                if (watcher is not null) await watcher.DisposeAsync();
                return;
            }

            _watcher = watcher;
            if (watcher is null) _output.Text = "No session bus is available.";
            else
            {
                RefreshWatcherStatus();
                _statusTimer.Start();
            }
#else
            await Task.CompletedTask;
            _output.Text = "The accessibility watcher is available in the Linux portable build.";
#endif
        }
        catch (OperationCanceledException)
        {
            if (!_closed) _output.Text = "Starting the accessibility watcher was cancelled or timed out.";
        }
        catch (Exception error)
        {
            if (!_closed) _output.Text = $"Accessibility watcher failed: {error.Message}";
        }
        finally
        {
            _busy = false;
            if (_closed) _lifetime.Dispose();
            else UpdateButtons();
        }
    }

    /// <summary>Stops a running bridge or accessibility watcher.</summary>
    /// <returns>The asynchronous stop task.</returns>
    internal async Task StopAsync()
    {
        if (_closed || _busy) return;
        _busy = true;
        _statusTimer.Stop();
        UpdateButtons();
        try
        {
#if RPF_DASHBOARD_ATSPI
            _bridge?.Dispose();
            _bridge = null;
            var watcher = _watcher;
            _watcher = null;
            if (watcher is not null)
            {
                _shutdown = watcher.DisposeAsync().AsTask();
                await _shutdown;
            }
#else
            await Task.CompletedTask;
#endif
            if (!_closed) _output.Text = "Accessibility bridge stopped.";
        }
        catch (Exception error)
        {
            if (!_closed) _output.Text = $"Stopping accessibility failed: {error.Message}";
        }
        finally
        {
            _busy = false;
            if (_closed) _lifetime.Dispose();
            else UpdateButtons();
        }
    }

    /// <summary>Cancels startup and releases any running bridge.</summary>
    public void Dispose()
    {
        if (_closed) return;
        _closed = true;
        _lifetime.Cancel();
        _statusTimer.Stop();
#if RPF_DASHBOARD_ATSPI
        _bridge?.Dispose();
        _bridge = null;
        if (_watcher is { } watcher)
        {
            _watcher = null;
            _shutdown = watcher.DisposeAsync().AsTask();
        }
#endif
        if (!_busy) _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Reflects the active bridge or watcher in the available actions.</summary>
    private void UpdateButtons()
    {
        _start.IsEnabled = !_busy && !IsServing && !IsWatching;
        _watch.IsEnabled = !_busy && !IsServing && !IsWatching;
        _stop.IsEnabled = !_busy && (IsServing || IsWatching);
    }

    /// <summary>Refreshes the watcher's displayed state.</summary>
    private void RefreshWatcherStatus()
    {
        if (IsWatching) _output.Text = IsServing ? "Watching accessibility settings: bridge running." : "Watching accessibility settings: waiting for assistive technology.";
    }
}

public sealed partial class MainWindow
{
    /// <summary>Opens the accessibility bridge workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenAccessibility(object sender, RoutedEventArgs e)
    {
        var window = new AccessibilityWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }
}

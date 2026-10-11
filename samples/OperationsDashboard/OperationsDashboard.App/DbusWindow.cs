// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace OperationsDashboard.App;

/// <summary>Shows the result of a user-selected Linux D-Bus query.</summary>
internal sealed class DbusWindow : Window, IDisposable
{
    private readonly TextBox _address = new() { Width = 500, Margin = new Thickness(0, 8, 0, 8) };
    private readonly TextBlock _output = new() { Text = "Choose a bus to query.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
    private readonly CancellationTokenSource _lifetime = new();
    private bool _busy;
    private bool _closed;

    /// <summary>Creates the D-Bus workspace without opening a connection.</summary>
    internal DbusWindow()
    {
        Title = "Linux D-Bus";
        Width = 760;
        Height = 520;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Linux D-Bus", FontSize = 24 });
        panel.Children.Add(new TextBlock { Text = "Query the session bus, system bus, or an explicit address.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var target in new[] { "Session", "System", "Explicit address" })
        {
            var button = new Button { Content = target, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 8, 0) };
            button.Click += async (_, _) => await QueryAsync(target);
            buttons.Children.Add(button);
        }

        panel.Children.Add(buttons);
        panel.Children.Add(new TextBlock { Text = "Explicit bus address:" });
        panel.Children.Add(_address);
        panel.Children.Add(_output);
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = panel };
        Closed += (_, _) => Dispose();
    }

    /// <summary>Cancels an active query and releases the window's cancellation source.</summary>
    public void Dispose()
    {
        if (_closed) return;
        _closed = true;
        _lifetime.Cancel();
        if (!_busy) _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Gets the displayed result for the application smoke probe.</summary>
    internal string Status => _output.Text;

    /// <summary>Gets or sets the address used by the explicit-address option.</summary>
    internal string Address { get => _address.Text; set => _address.Text = value; }

    /// <summary>Queries one bus and disposes the connection after the query.</summary>
    /// <param name="target">The selected session, system, or explicit-address bus.</param>
    /// <returns>The asynchronous query task.</returns>
    internal async Task QueryAsync(string target)
    {
        if (_busy || _closed) return;
        _busy = true;
        _output.Text = "Connecting...";
        try
        {
#if RPF_DASHBOARD_DBUS
            if (!OperatingSystem.IsLinux())
            {
                _output.Text = "D-Bus queries are available on Linux.";
                return;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            using var bus = target switch
            {
                "Session" => await RPF.Linux.DBus.DBusConnection.ConnectSessionAsync(timeout.Token),
                "System" => await RPF.Linux.DBus.DBusConnection.ConnectSystemAsync(timeout.Token),
                "Explicit address" => await RPF.Linux.DBus.DBusConnection.ConnectAsync(_address.Text, timeout.Token),
                _ => throw new ArgumentException("Choose a known bus target.", nameof(target)),
            };
            var id = await bus.GetIdAsync(timeout.Token);
            var names = await bus.ListNamesAsync(timeout.Token);
            var daemonHasOwner = await bus.NameHasOwnerAsync("org.freedesktop.DBus", timeout.Token);
            if (!_closed)
            {
                _output.Text = $"Bus ID: {id}\nConnection name: {bus.ProtocolConnection.UniqueName}\n" +
                    $"Daemon has owner: {daemonHasOwner}\nNames:\n{string.Join("\n", names.Order(StringComparer.Ordinal))}";
            }
#else
            await Task.CompletedTask;
            _output.Text = "D-Bus queries are available in the Linux portable build.";
#endif
        }
        catch (OperationCanceledException)
        {
            if (!_closed) _output.Text = "The bus query was cancelled or timed out.";
        }
        catch (Exception error)
        {
            if (!_closed) _output.Text = $"Bus query failed: {error.Message}";
        }
        finally
        {
            _busy = false;
            if (_closed) _lifetime.Dispose();
        }
    }
}

public sealed partial class MainWindow
{
    /// <summary>Opens the Linux D-Bus workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenDbus(object sender, RoutedEventArgs e)
    {
        var window = new DbusWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }
}

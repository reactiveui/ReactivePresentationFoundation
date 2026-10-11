// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net.Sockets;
using System.Threading.Channels;
using System.Windows;
using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Linux.AtSpi;

/// <summary>
/// Runs the <see cref="AtSpiBridge"/> only while an assistive technology is switched on. An application with no screen reader pays for a
/// session bus connection and one signal subscription, and builds no mirror of its windows.
/// </summary>
public sealed class AtSpiBridgeWatcher : IAsyncDisposable
{
    /// <summary>Bounds retry traffic while the accessibility service is unavailable.</summary>
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    /// <summary>Carries "check the switch again" requests from the signal callback to the loop that acts on them.</summary>
    private readonly Channel<bool> _checks = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

    /// <summary>Ends the loop and any start in progress.</summary>
    private readonly CancellationTokenSource _lifetime = new();

    /// <summary>The application whose windows are served.</summary>
    private readonly Application _application;

    /// <summary>The settings handed to each bridge that is started.</summary>
    private readonly AtSpiBridgeOptions? _options;

    /// <summary>The session bus, which carries the switch and its change signal.</summary>
    private readonly OwnedBus _session;

    /// <summary>The subscription to switch changes.</summary>
    private readonly IDisposable _subscription;

    /// <summary>The loop that starts and stops the bridge.</summary>
    private Task _loop = Task.CompletedTask;

    /// <summary>The running bridge, or null while no assistive technology is on.</summary>
    private AtSpiBridge? _bridge;

    /// <summary>Whether disposal has begun, as 0 or 1.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="AtSpiBridgeWatcher"/> class.</summary>
    /// <param name="application">The application whose windows are served.</param>
    /// <param name="options">The settings for each bridge, or null for the defaults.</param>
    /// <param name="session">The session bus.</param>
    /// <param name="subscription">The subscription to switch changes.</param>
    private AtSpiBridgeWatcher(Application application, AtSpiBridgeOptions? options, OwnedBus session, IDisposable subscription)
    {
        _application = application;
        _options = options;
        _session = session;
        _subscription = subscription;
    }

    /// <summary>Gets a value indicating whether a bridge is running now.</summary>
    public bool IsServing => Volatile.Read(ref _bridge) is not null;

    /// <summary>Watches the session for an assistive technology and serves the application while one is on.</summary>
    /// <param name="application">The application whose windows are served.</param>
    /// <param name="options">The settings for each bridge, or null for the defaults.</param>
    /// <param name="cancellationToken">Cancels the setup.</param>
    /// <returns>The watcher, to dispose when the application stops serving, or null when the session has no bus.</returns>
    public static async Task<AtSpiBridgeWatcher?> WatchAsync(Application application, AtSpiBridgeOptions? options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(application);
        var session = await AtSpiSessionBus.TryConnectAsync(cancellationToken).ConfigureAwait(false);
        if (session is null)
        {
            return null;
        }

        AtSpiBridgeWatcher? watcher = null;
        try
        {
            var checks = new CheckRequest();
            var subscription = await session.ProtocolConnection.WatchSignalAsync(
                AtSpiNames.BusService,
                AtSpiNames.BusPath,
                AtSpiNames.PropertiesInterface,
                AtSpiNames.PropertiesChangedSignal,
                checks.OnSignal,
                (SynchronizationContext?)null,
                ObserverFlags.None,
                null).ConfigureAwait(false);
            watcher = new(application, options, session, subscription);
            checks.Attach(watcher._checks.Writer);
            watcher._loop = watcher.RunAsync();
            _ = watcher._checks.Writer.TryWrite(true);
            return watcher;
        }
        catch
        {
            if (watcher is null)
            {
                session.Dispose();
            }
            else
            {
                await watcher.DisposeAsync().ConfigureAwait(false);
            }

            throw;
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _subscription.Dispose();
        _ = _checks.Writer.TryComplete();
        await _lifetime.CancelAsync().ConfigureAwait(false);
        try
        {
            await _loop.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // The loop was cancelled on purpose to stop it.
        }
        finally
        {
            Interlocked.Exchange(ref _bridge, null)?.Dispose();
            _session.Dispose();
            _lifetime.Dispose();
        }
    }

    /// <summary>Starts or stops the bridge each time the switch may have changed.</summary>
    /// <returns>A task that finishes when the watcher is disposed.</returns>
    private async Task RunAsync()
    {
        var token = _lifetime.Token;
        await foreach (var unused in _checks.Reader.ReadAllAsync(token).ConfigureAwait(false))
        {
            _ = unused;
            var retry = false;
            try
            {
                retry = await ApplySwitchAsync(token).ConfigureAwait(false);
            }
            catch (Exception error) when (error is DBusErrorReplyException or DBusConnectionException or IOException or SocketException or TimeoutException)
            {
                retry = true;
            }

            if (retry)
            {
                await Task.Delay(RetryDelay, token).ConfigureAwait(false);
                _ = _checks.Writer.TryWrite(true);
            }
        }
    }

    /// <summary>Reads the switch and brings the bridge in line with it.</summary>
    /// <param name="cancellationToken">Cancels the read and any start.</param>
    /// <returns>Whether an enabled bridge needs another startup attempt.</returns>
    private async Task<bool> ApplySwitchAsync(CancellationToken cancellationToken)
    {
        var enabled = await AtSpiSessionBus.IsEnabledAsync(_session, cancellationToken).ConfigureAwait(false);
        if (enabled && Volatile.Read(ref _bridge) is null)
        {
            Volatile.Write(ref _bridge, await AtSpiBridge.StartAsync(_application, _options, cancellationToken).ConfigureAwait(false));
        }
        else if (!enabled)
        {
            Interlocked.Exchange(ref _bridge, null)?.Dispose();
        }

        return enabled && Volatile.Read(ref _bridge) is null;
    }

    /// <summary>Turns a signal into a check request, once the watcher exists to receive it.</summary>
    private sealed class CheckRequest
    {
        /// <summary>The writer of the watcher's request channel, or null before the watcher exists.</summary>
        private ChannelWriter<bool>? _writer;

        /// <summary>Connects the callback to the watcher's channel.</summary>
        /// <param name="writer">The writer.</param>
        internal void Attach(ChannelWriter<bool> writer) => Volatile.Write(ref _writer, writer);

        /// <summary>Asks the loop to read the switch again.</summary>
        /// <param name="notification">The signal, which is not read because any property change is a reason to check.</param>
        internal void OnSignal(Notification notification)
        {
            _ = notification;
            _ = Volatile.Read(ref _writer)?.TryWrite(true);
        }
    }
}

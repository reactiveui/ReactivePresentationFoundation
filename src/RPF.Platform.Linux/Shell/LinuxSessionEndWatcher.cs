// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net.Sockets;
using Microsoft.Win32.SafeHandles;
using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;
using ProtocolBus = Tmds.DBus.Protocol.DBusConnection;

namespace RPF.Platform.Linux;

/// <summary>
/// Listens for the end of the session on the two buses: the login manager on the system bus announces a shutdown or restart, and the
/// session manager of GNOME, which the application joins as a client, asks whether the session may end. The messages reach a
/// <see cref="LinuxSessionEndCoordinator"/> one at a time, in the order they arrive. A desktop that has neither service is left to the signals
/// of the process.
/// </summary>
internal sealed class LinuxSessionEndWatcher : IDisposable
{
    /// <summary>The name that the login manager shows for the delay inhibitor.</summary>
    private readonly string _who;

    /// <summary>The identifier that the session manager knows the application by.</summary>
    private readonly string _applicationId;

    /// <summary>The startup identifier that the session manager handed to the application, or an empty string.</summary>
    private readonly string _startupId;

    /// <summary>Opens the system bus.</summary>
    private readonly Func<CancellationToken, Task<OwnedBus>> _connectSystem;

    /// <summary>Opens the session bus.</summary>
    private readonly Func<CancellationToken, Task<OwnedBus>> _connectSession;

    /// <summary>Decides when the application is told.</summary>
    private readonly LinuxSessionEndCoordinator _coordinator;

    /// <summary>Stops the work when the watcher is disposed.</summary>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>Synchronizes the state below.</summary>
    private readonly Lock _gate = new();

    /// <summary>The subscriptions to the signals.</summary>
    private readonly List<IDisposable> _subscriptions = [];

    /// <summary>The task that handled the last message; the next message is handled after it.</summary>
    private Task _tail = Task.CompletedTask;

    /// <summary>The task that connects and subscribes.</summary>
    private Task _started = Task.CompletedTask;

    /// <summary>The system bus, once it is open.</summary>
    private OwnedBus? _system;

    /// <summary>The session bus, once it is open.</summary>
    private OwnedBus? _session;

    /// <summary>The delay inhibitor; the shutdown waits while it is open.</summary>
    private SafeFileHandle? _inhibitor;

    /// <summary>The object path of the client that the session manager created, or null before registration.</summary>
    private string? _clientPath;

    /// <summary>Whether the watcher was disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="LinuxSessionEndWatcher"/> class.</summary>
    /// <param name="who">The name of the application that the login manager shows.</param>
    /// <param name="applicationId">The identifier that the session manager knows the application by.</param>
    /// <param name="startupId">The startup identifier that the session manager handed to the application, or an empty string.</param>
    /// <param name="connectSystem">Opens the system bus.</param>
    /// <param name="connectSession">Opens the session bus.</param>
    /// <param name="coordinator">Decides when the application is told.</param>
    internal LinuxSessionEndWatcher(
        string who,
        string applicationId,
        string startupId,
        Func<CancellationToken, Task<OwnedBus>> connectSystem,
        Func<CancellationToken, Task<OwnedBus>> connectSession,
        LinuxSessionEndCoordinator coordinator)
    {
        _who = who;
        _applicationId = applicationId;
        _startupId = startupId;
        _connectSystem = connectSystem;
        _connectSession = connectSession;
        _coordinator = coordinator;
    }

    /// <summary>Gets a value indicating whether the delay inhibitor is held.</summary>
    internal bool HoldsInhibitor
    {
        get
        {
            lock (_gate)
            {
                return _inhibitor is not null;
            }
        }
    }

    /// <summary>Gets the object path of the client of the session manager, or null when the application is not registered.</summary>
    internal string? ClientPath
    {
        get
        {
            lock (_gate)
            {
                return _clientPath;
            }
        }
    }

    /// <summary>Gets a task that completes when the buses are connected and subscribed, or given up on, and the messages that arrived are handled.</summary>
    internal Task Completion
    {
        get
        {
            lock (_gate)
            {
                return DrainAsync(_started);
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        OwnedBus? system;
        OwnedBus? session;
        string? clientPath;
        IDisposable[] subscriptions;
        SafeFileHandle? inhibitor;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            system = _system;
            session = _session;
            clientPath = _clientPath;
            inhibitor = _inhibitor;
            subscriptions = [.. _subscriptions];
            _subscriptions.Clear();
            _system = null;
            _session = null;
            _inhibitor = null;
        }

        _stop.Cancel();
        for (var i = 0; i < subscriptions.Length; i++)
        {
            subscriptions[i].Dispose();
        }

        inhibitor?.Dispose();
        Unregister(session, clientPath);
        system?.Dispose();
        session?.Dispose();
        _stop.Dispose();
    }

    /// <summary>Connects to the two buses and subscribes. Nothing waits for the connection; a bus or a service that is not there is left out.</summary>
    internal void Start()
    {
        lock (_gate)
        {
            _started = Task.WhenAll(Task.Run(WatchLoginManagerAsync), Task.Run(WatchSessionManagerAsync));
        }
    }

    /// <summary>Tells whether an exception means that a bus or service is not usable, which leaves the application without that source.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>True for a failure of the connection or of the call.</returns>
    private static bool IsUnavailable(Exception exception) =>
        exception is DBusErrorReplyException or DBusConnectionException or IOException or SocketException or InvalidOperationException or OperationCanceledException or ObjectDisposedException;

    /// <summary>Subscribes to a signal of the client object.</summary>
    /// <param name="protocol">The session bus.</param>
    /// <param name="path">The object path of the client.</param>
    /// <param name="signal">The signal.</param>
    /// <param name="handler">Receives the signal.</param>
    /// <returns>The subscription.</returns>
    private static Task<IDisposable> WatchClientAsync(ProtocolBus protocol, string path, string signal, Action<Notification<bool>> handler) =>
        protocol.WatchSignalAsync(
            LinuxSessionEndMessages.SessionService,
            path,
            LinuxSessionEndMessages.ClientInterface,
            signal,
            static (_, _) => true,
            handler,
            null,
            ObserverFlags.None,
            null).AsTask();

    /// <summary>Removes the application from the clients of the session manager, as far as the bus allows.</summary>
    /// <param name="session">The session bus, or null.</param>
    /// <param name="clientPath">The object path of the client, or null.</param>
    private static void Unregister(OwnedBus? session, string? clientPath)
    {
        if (session is null || clientPath is null)
        {
            return;
        }

        try
        {
            var protocol = session.ProtocolConnection;
            _ = protocol.TrySendMessage(LinuxSessionEndMessages.UnregisterClient(protocol, clientPath));
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            // The connection is gone, and with it the registration.
        }
    }

    /// <summary>Waits for a task and then for every message that was queued.</summary>
    /// <param name="first">The first task.</param>
    /// <returns>The task.</returns>
    private async Task DrainAsync(Task first)
    {
        await first.ConfigureAwait(false);
        Task tail;
        do
        {
            lock (_gate)
            {
                tail = _tail;
            }

            await tail.ConfigureAwait(false);
            lock (_gate)
            {
                if (ReferenceEquals(tail, _tail))
                {
                    return;
                }
            }
        }
        while (true);
    }

    /// <summary>Subscribes to the shutdown announcement of the login manager and takes the delay inhibitor.</summary>
    /// <returns>The task.</returns>
    private async Task WatchLoginManagerAsync()
    {
        try
        {
            var bus = await _connectSystem(_stop.Token).ConfigureAwait(false);
            if (!Adopt(bus, system: true) || !await bus.NameHasOwnerAsync(LinuxSessionEndMessages.LoginService, _stop.Token).ConfigureAwait(false))
            {
                return;
            }

            var subscription = await bus.ProtocolConnection.WatchSignalAsync(
                LinuxSessionEndMessages.LoginService,
                LinuxSessionEndMessages.LoginPath,
                LinuxSessionEndMessages.LoginInterface,
                LinuxSessionEndMessages.PrepareForShutdown,
                static (message, _) => message.GetBodyReader().ReadBool(),
                OnPrepareForShutdown,
                null,
                ObserverFlags.None,
                null).ConfigureAwait(false);
            Track(subscription);
            await TakeInhibitorAsync(bus).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            // There is no login manager on this system; the signals of the process remain.
        }
    }

    /// <summary>Joins the session manager as a client and subscribes to its questions.</summary>
    /// <returns>The task.</returns>
    private async Task WatchSessionManagerAsync()
    {
        try
        {
            var bus = await _connectSession(_stop.Token).ConfigureAwait(false);
            if (!Adopt(bus, system: false) || !await bus.NameHasOwnerAsync(LinuxSessionEndMessages.SessionService, _stop.Token).ConfigureAwait(false))
            {
                return;
            }

            var protocol = bus.ProtocolConnection;
            var path = await protocol.CallMethodAsync(
                LinuxSessionEndMessages.RegisterClient(protocol, _applicationId, _startupId),
                static (message, _) => message.GetBodyReader().ReadObjectPathAsString()).WaitAsync(_stop.Token).ConfigureAwait(false);
            lock (_gate)
            {
                _clientPath = path;
            }

            Track(await WatchClientAsync(protocol, path, LinuxSessionEndMessages.QueryEndSession, notification => OnQuery(bus, path, notification)).ConfigureAwait(false));
            Track(await WatchClientAsync(protocol, path, LinuxSessionEndMessages.EndSession, notification => OnEnd(bus, path, notification)).ConfigureAwait(false));
            Track(await WatchClientAsync(protocol, path, LinuxSessionEndMessages.CancelEndSession, OnCancel).ConfigureAwait(false));
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            // There is no session manager of GNOME on this desktop; the login manager and the signals remain.
        }
    }

    /// <summary>Keeps a bus that was opened, unless the watcher was disposed meanwhile.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="system">True for the system bus, false for the session bus.</param>
    /// <returns>False when the watcher was disposed, in which case the bus is closed.</returns>
    private bool Adopt(OwnedBus bus, bool system)
    {
        lock (_gate)
        {
            if (!_disposed)
            {
                if (system)
                {
                    _system = bus;
                }
                else
                {
                    _session = bus;
                }

                return true;
            }
        }

        bus.Dispose();
        return false;
    }

    /// <summary>Keeps a subscription until the watcher is disposed.</summary>
    /// <param name="subscription">The subscription.</param>
    private void Track(IDisposable subscription)
    {
        lock (_gate)
        {
            if (!_disposed)
            {
                _subscriptions.Add(subscription);
                return;
            }
        }

        subscription.Dispose();
    }

    /// <summary>Takes a delay inhibitor, which keeps the login manager from shutting down until the application let go of it.</summary>
    /// <param name="bus">The system bus.</param>
    /// <returns>The task.</returns>
    private async Task TakeInhibitorAsync(OwnedBus bus)
    {
        var protocol = bus.ProtocolConnection;
        var handle = await protocol.CallMethodAsync(
            LinuxSessionEndMessages.Inhibit(protocol, _who),
            static (message, _) => message.GetBodyReader().ReadHandle<SafeFileHandle>()).WaitAsync(_stop.Token).ConfigureAwait(false);
        SafeFileHandle? replaced;
        lock (_gate)
        {
            if (_disposed)
            {
                replaced = handle;
            }
            else
            {
                replaced = _inhibitor;
                _inhibitor = handle;
            }
        }

        replaced?.Dispose();
    }

    /// <summary>Lets go of the delay inhibitor, so that the shutdown goes on.</summary>
    private void ReleaseInhibitor()
    {
        SafeFileHandle? inhibitor;
        lock (_gate)
        {
            inhibitor = _inhibitor;
            _inhibitor = null;
        }

        inhibitor?.Dispose();
    }

    /// <summary>Queues work after the work of the messages that arrived before.</summary>
    /// <param name="work">The work.</param>
    private void Enqueue(Func<Task> work)
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _tail = _tail.ContinueWith(static (_, state) => ((Func<Task>)state!)(), work, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default).Unwrap();
        }
    }

    /// <summary>Handles the announcement of a shutdown or its cancellation.</summary>
    /// <param name="notification">The announcement.</param>
    private void OnPrepareForShutdown(Notification<bool> notification)
    {
        if (!notification.HasValue)
        {
            return;
        }

        var starting = notification.Value;
        Enqueue(() => HandleShutdownAsync(starting));
    }

    /// <summary>Raises the event for a shutdown, and lets go of the inhibitor afterwards or takes it again when the shutdown was canceled.</summary>
    /// <param name="starting">True when the shutdown starts.</param>
    /// <returns>The task.</returns>
    private async Task HandleShutdownAsync(bool starting)
    {
        try
        {
            _ = _coordinator.PrepareForShutdown(starting);
            if (starting)
            {
                ReleaseInhibitor();
                return;
            }

            OwnedBus? system;
            lock (_gate)
            {
                system = _system;
            }

            if (system is not null)
            {
                await TakeInhibitorAsync(system).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            // The bus went away; a shutdown that has started does not wait for the application anyway.
        }
    }

    /// <summary>Handles the question of the session manager.</summary>
    /// <param name="bus">The session bus.</param>
    /// <param name="path">The object path of the client.</param>
    /// <param name="notification">The question.</param>
    private void OnQuery(OwnedBus bus, string path, Notification<bool> notification)
    {
        if (notification.HasValue)
        {
            Enqueue(() => RespondAsync(bus, path, ready: null));
        }
    }

    /// <summary>Handles the end of the session that the session manager announces.</summary>
    /// <param name="bus">The session bus.</param>
    /// <param name="path">The object path of the client.</param>
    /// <param name="notification">The announcement.</param>
    private void OnEnd(OwnedBus bus, string path, Notification<bool> notification)
    {
        if (notification.HasValue)
        {
            Enqueue(() => RespondAsync(bus, path, ready: true));
        }
    }

    /// <summary>Handles the cancellation of the end of the session by the session manager.</summary>
    /// <param name="notification">The cancellation.</param>
    private void OnCancel(Notification<bool> notification)
    {
        if (notification.HasValue)
        {
            Enqueue(CancelAsync);
        }
    }

    /// <summary>Forgets the session end that was under way.</summary>
    /// <returns>A completed task.</returns>
    private Task CancelAsync()
    {
        _coordinator.CancelEndSession();
        return Task.CompletedTask;
    }

    /// <summary>Raises the event if it was not raised yet and answers the session manager.</summary>
    /// <param name="bus">The session bus.</param>
    /// <param name="path">The object path of the client.</param>
    /// <param name="ready">The answer, or null to ask the application.</param>
    /// <returns>The task.</returns>
    private async Task RespondAsync(OwnedBus bus, string path, bool? ready)
    {
        try
        {
            var asked = _coordinator.QueryEndSession();
            var protocol = bus.ProtocolConnection;
            await protocol.CallMethodAsync(LinuxSessionEndMessages.EndSessionResponse(protocol, path, ready ?? asked)).WaitAsync(_stop.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            // The session manager went away or did not wait; it ends the session without the answer.
        }
    }
}

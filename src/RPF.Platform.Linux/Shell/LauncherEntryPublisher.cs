// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net.Sockets;
using System.Windows.Shell;
using RPF.Linux.DBus;
using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux;

/// <summary>
/// Publishes the progress and the quicklist of the application to the launcher over the session bus. The bus is opened when the first value is
/// published, no call waits for it, and the latest values win when several arrive while a message is on its way.
/// </summary>
internal sealed class LauncherEntryPublisher : IDisposable
{
    /// <summary>The ID of the desktop file the launcher knows the application by, or null when it cannot be found.</summary>
    private readonly string? _desktopId;

    /// <summary>Opens the session bus.</summary>
    private readonly Func<CancellationToken, Task<OwnedBus>> _connect;

    /// <summary>The object path the update signal comes from.</summary>
    private readonly string _updatePath;

    /// <summary>The menu that the launcher shows, served at <see cref="DbusMenuHandler.MenuPath"/>.</summary>
    private readonly DbusMenuHandler _menu = new();

    /// <summary>Synchronizes the state below.</summary>
    private readonly Lock _gate = new();

    /// <summary>Stops the work when the publisher is disposed.</summary>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The properties that were set last.</summary>
    private LauncherEntryProperties _properties;

    /// <summary>The menu that was set last, or null when there is none.</summary>
    private DbusMenuModel? _model;

    /// <summary>The revision of the menu that was last announced to the launcher.</summary>
    private uint _announcedRevision = uint.MaxValue;

    /// <summary>Whether values were set that are not sent yet.</summary>
    private bool _dirty;

    /// <summary>The task that sends the values, or a finished task when none runs.</summary>
    private Task _pump = Task.CompletedTask;

    /// <summary>Whether the task that sends the values runs.</summary>
    private bool _running;

    /// <summary>Whether the bus cannot be used, so that nothing more is attempted.</summary>
    private bool _unavailable;

    /// <summary>The connection, once it is open.</summary>
    private OwnedBus? _connection;

    /// <summary>Whether the menu handler is registered on the connection.</summary>
    private bool _menuRegistered;

    /// <summary>Initializes a new instance of the <see cref="LauncherEntryPublisher"/> class.</summary>
    /// <param name="desktopId">The desktop file ID of the application, or null when it is not known, which switches the publisher off.</param>
    /// <param name="connect">Opens the session bus.</param>
    internal LauncherEntryPublisher(string? desktopId, Func<CancellationToken, Task<OwnedBus>> connect)
    {
        _desktopId = desktopId;
        _connect = connect;
        _updatePath = $"{LauncherEntryMessages.PathPrefix}rpf{Environment.ProcessId}";
    }

    /// <summary>Gets whether values can be published.</summary>
    internal bool IsAvailable
    {
        get
        {
            lock (_gate)
            {
                return _desktopId is not null && !_unavailable;
            }
        }
    }

    /// <summary>Gets a task that completes when everything set so far was sent or given up on.</summary>
    internal Task Completion
    {
        get
        {
            lock (_gate)
            {
                return _pump;
            }
        }
    }

    /// <summary>Gets the menu handler, which tests call directly.</summary>
    internal DbusMenuHandler Menu => _menu;

    /// <inheritdoc/>
    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
        OwnedBus? connection;
        lock (_gate)
        {
            connection = _connection;
            _connection = null;
            _unavailable = true;
        }

        connection?.Dispose();
    }

    /// <summary>Sets the progress shown by the launcher.</summary>
    /// <param name="state">The progress state.</param>
    /// <param name="value">The progress value.</param>
    internal void SetProgress(TaskbarItemProgressState state, double value)
    {
        lock (_gate)
        {
            _properties = LauncherEntryProperties.From(state, value, _properties.Quicklist);
            MarkDirty();
        }
    }

    /// <summary>Sets the menu shown as the quicklist of the launcher.</summary>
    /// <param name="model">The menu, or an empty one to remove it.</param>
    internal void SetMenu(DbusMenuModel model)
    {
        lock (_gate)
        {
            _model = model.Entries.Count == 0 ? null : model;
            _menu.SetModel(model);
            _properties = _properties with { Quicklist = _model is null ? null : DbusMenuHandler.MenuPath };
            MarkDirty();
        }
    }

    /// <summary>Writes the signal that tells the launcher the layout of the menu changed.</summary>
    /// <param name="protocol">The connection.</param>
    /// <param name="revision">The new revision.</param>
    /// <returns>The message.</returns>
    private static MessageBuffer LayoutUpdated(Tmds.DBus.Protocol.DBusConnection protocol, uint revision)
    {
        var writer = protocol.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(null, DbusMenuHandler.MenuPath, DbusMenuHandler.InterfaceName, "LayoutUpdated", "ui");
            writer.WriteUInt32(revision);
            writer.WriteInt32(0);
            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Records that values are waiting and starts the task that sends them. The caller holds the lock.</summary>
    private void MarkDirty()
    {
        if (_desktopId is null || _unavailable)
        {
            return;
        }

        _dirty = true;
        if (_running)
        {
            return;
        }

        _running = true;
        _pump = Task.Run(PumpAsync);
    }

    /// <summary>Sends the values until none are waiting.</summary>
    /// <returns>The task.</returns>
    private async Task PumpAsync()
    {
        try
        {
            while (true)
            {
                LauncherEntryProperties properties;
                DbusMenuModel? model;
                lock (_gate)
                {
                    if (!_dirty)
                    {
                        _running = false;
                        return;
                    }

                    _dirty = false;
                    properties = _properties;
                    model = _model;
                }

                var connection = await ConnectAsync().ConfigureAwait(false);
                Send(connection, properties, model);
            }
        }
        catch (Exception ex) when (ex is DBusConnectionException or IOException or SocketException or InvalidOperationException or OperationCanceledException or ObjectDisposedException)
        {
            // There is no session bus or it went away, so the launcher is not told; the application is not affected.
            lock (_gate)
            {
                _unavailable = true;
                _running = false;
            }
        }
    }

    /// <summary>Opens the session bus when it is not open yet.</summary>
    /// <returns>The connection.</returns>
    private async Task<OwnedBus> ConnectAsync()
    {
        var existing = _connection;
        if (existing is not null)
        {
            return existing;
        }

        var opened = await _connect(_stop.Token).ConfigureAwait(false);
        lock (_gate)
        {
            _connection = opened;
        }

        return opened;
    }

    /// <summary>Sends the properties, registering the menu and announcing a changed layout first when the menu changed.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="properties">The properties.</param>
    /// <param name="model">The menu, or null for none.</param>
    private void Send(OwnedBus connection, in LauncherEntryProperties properties, DbusMenuModel? model)
    {
        var protocol = connection.ProtocolConnection;
        if (model is not null)
        {
            if (!_menuRegistered)
            {
                protocol.AddMethodHandler(_menu);
                _menuRegistered = true;
            }

            if (_announcedRevision != model.Revision)
            {
                _announcedRevision = model.Revision;
                _ = protocol.TrySendMessage(LayoutUpdated(protocol, model.Revision));
            }
        }

        _ = protocol.TrySendMessage(LauncherEntryMessages.Update(protocol, _updatePath, LauncherDesktopId.ToApplicationUri(_desktopId!), in properties));
    }
}

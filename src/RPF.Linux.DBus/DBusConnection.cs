// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using Tmds.DBus.Protocol;
using ProtocolBus = Tmds.DBus.Protocol.DBusConnection;

namespace RPF.Linux.DBus;

/// <summary>Owns an explicitly opened Linux D-Bus connection without a global connection cache.</summary>
/// <remarks>This concrete resource handle is sealed so ownership and disposal cannot be overridden.</remarks>
public sealed partial class DBusConnection : IDisposable
{
    /// <summary>The standard daemon destination and interface.</summary>
    private const string Daemon = "org.freedesktop.DBus";

    /// <summary>The standard daemon object path.</summary>
    private const string DaemonPath = "/org/freedesktop/DBus";

    /// <summary>The owned protocol connection.</summary>
    private readonly ProtocolBus _protocol;

    /// <summary>Records whether this owner has disposed its connection.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="DBusConnection"/> class.</summary>
    /// <param name="address">The explicitly selected bus address.</param>
    /// <param name="protocol">The owned, connected protocol implementation.</param>
    private DBusConnection(string address, ProtocolBus protocol)
    {
        Address = address;
        _protocol = protocol;
    }

    /// <summary>Gets the selected address; reading it never opens another connection.</summary>
    public string Address { get; }

    /// <summary>Gets the unique name assigned by the connected bus, or null for a peer connection.</summary>
    public string? UniqueName => ProtocolConnection.UniqueName;

    /// <summary>Gets the owned Tmds protocol connection for other methods, signals and service export.</summary>
    /// <remarks>Its lifetime belongs to this owner. Closing it directly also closes this owner's transport.</remarks>
    public ProtocolBus ProtocolConnection
    {
        get
        {
            ThrowIfDisposed();
            return _protocol;
        }
    }

    /// <summary>Opens a new connection to the current DBUS_SESSION_BUS_ADDRESS.</summary>
    /// <param name="cancellationToken">Cancels connection establishment and releases its resources.</param>
    /// <returns>A new owned connection.</returns>
    /// <remarks>No X11 lookup, auto-launch, cached address or shared connection is used.</remarks>
    [SuppressMessage("Style", "SST2309", Justification = "Optional tokens always mean no cancellation; this default is a permanent API contract.")]
    public static Task<DBusConnection> ConnectSessionAsync(CancellationToken cancellationToken = default)
    {
        EnsureLinux();
        var address = Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS");
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new InvalidOperationException("DBUS_SESSION_BUS_ADDRESS is not set. Supply an explicit bus address instead.");
        }

        return ConnectAsync(address, cancellationToken);
    }

    /// <summary>Opens a new system-bus connection using its current environment override or standard Linux socket.</summary>
    /// <param name="cancellationToken">Cancels connection establishment and releases its resources.</param>
    /// <returns>A new owned connection.</returns>
    [SuppressMessage("Style", "SST2309", Justification = "Optional tokens always mean no cancellation; this default is a permanent API contract.")]
    public static Task<DBusConnection> ConnectSystemAsync(CancellationToken cancellationToken = default)
    {
        EnsureLinux();
        var address = Environment.GetEnvironmentVariable("DBUS_SYSTEM_BUS_ADDRESS");
        return ConnectAsync(string.IsNullOrWhiteSpace(address) ? "unix:path=/run/dbus/system_bus_socket" : address, cancellationToken);
    }

    /// <summary>Opens a new connection to an explicit D-Bus address, including a dedicated accessibility bus.</summary>
    /// <param name="address">The address understood by Tmds.DBus.Protocol.</param>
    /// <param name="cancellationToken">Cancels connection establishment and releases its resources.</param>
    /// <returns>A new owned connection.</returns>
    [SuppressMessage("Style", "SST2309", Justification = "Optional tokens always mean no cancellation; this default is a permanent API contract.")]
    public static async Task<DBusConnection> ConnectAsync(string address, CancellationToken cancellationToken = default)
    {
        EnsureLinux();
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        cancellationToken.ThrowIfCancellationRequested();
        var protocol = new ProtocolBus(address);
        try
        {
            await using (cancellationToken.UnsafeRegister(static state => ((ProtocolBus)state!).Dispose(), protocol).ConfigureAwait(false))
            {
                await protocol.ConnectAsync().ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();
            return new(address, protocol);
        }
        catch
        {
            protocol.Dispose();
            cancellationToken.ThrowIfCancellationRequested();
            throw;
        }
    }

    /// <summary>Reads the daemon's bus identifier.</summary>
    /// <param name="cancellationToken">Cancels the wait; the remote operation may still complete.</param>
    /// <returns>The daemon identifier.</returns>
    [SuppressMessage("Style", "SST2309", Justification = "Optional tokens always mean no cancellation; this default is a permanent API contract.")]
    public Task<string> GetIdAsync(CancellationToken cancellationToken = default)
    {
        PrepareCall(cancellationToken);
        return WithCancellation(_protocol.CallMethodAsync(CreateCall("GetId"), ReadString), cancellationToken);
    }

    /// <summary>Lists names currently registered on the bus.</summary>
    /// <param name="cancellationToken">Cancels the wait; the remote operation may still complete.</param>
    /// <returns>The daemon's current names.</returns>
    [SuppressMessage("Style", "SST2309", Justification = "Optional tokens always mean no cancellation; this default is a permanent API contract.")]
    public Task<string[]> ListNamesAsync(CancellationToken cancellationToken = default)
    {
        PrepareCall(cancellationToken);
        return WithCancellation(_protocol.CallMethodAsync(CreateCall("ListNames"), static (message, _) => message.GetBodyReader().ReadArrayOfString()), cancellationToken);
    }

    /// <summary>Checks whether a bus name currently has an owner.</summary>
    /// <param name="name">The well-known or unique bus name.</param>
    /// <param name="cancellationToken">Cancels the wait; the remote operation may still complete.</param>
    /// <returns>Whether the bus reports an owner.</returns>
    [SuppressMessage("Style", "SST2309", Justification = "Optional tokens always mean no cancellation; this default is a permanent API contract.")]
    public Task<bool> NameHasOwnerAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        PrepareCall(cancellationToken);
        return WithCancellation(_protocol.CallMethodAsync(CreateCall("NameHasOwner", name), static (message, _) => message.GetBodyReader().ReadBool()), cancellationToken);
    }

    /// <summary>Gets the unique connection name that currently owns a well-known bus name.</summary>
    /// <param name="name">The well-known bus name.</param>
    /// <param name="cancellationToken">Cancels the wait; the remote operation may still complete.</param>
    /// <returns>The unique owner name, or null when the name has no owner or the daemon cannot resolve it.</returns>
    [SuppressMessage("Style", "SST2309", Justification = "Optional tokens always mean no cancellation; this default is a permanent API contract.")]
    public async Task<string?> GetNameOwnerAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        PrepareCall(cancellationToken);
        try
        {
            return await WithCancellation(_protocol.CallMethodAsync(CreateCall("GetNameOwner", name), ReadString), cancellationToken).ConfigureAwait(false);
        }
        catch (DBusErrorReplyException)
        {
            return null;
        }
    }

    /// <summary>Waits for the owned connection to close.</summary>
    /// <param name="cancellationToken">Cancels only this wait, leaving the connection open.</param>
    /// <returns>The protocol's disconnect reason, if any.</returns>
    [SuppressMessage("Style", "SST2309", Justification = "Optional tokens always mean no cancellation; this default is a permanent API contract.")]
    public Task<Exception?> WaitForDisconnectAsync(CancellationToken cancellationToken = default)
    {
        PrepareCall(cancellationToken);
        return WithCancellation(_protocol.DisconnectedAsync(), cancellationToken);
    }

    /// <summary>Closes this connection once, including its active protocol subscriptions.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _protocol.Dispose();
    }

    /// <summary>Reads a single string reply through the mature protocol reader.</summary>
    /// <param name="message">The reply.</param>
    /// <param name="state">Unused reader state.</param>
    /// <returns>The decoded string.</returns>
    private static string ReadString(Message message, object? state) => message.GetBodyReader().ReadString();

    /// <summary>Rejects transport use outside Linux.</summary>
    private static void EnsureLinux()
    {
        if (OperatingSystem.IsLinux())
        {
            return;
        }

        throw new PlatformNotSupportedException("RPF.Linux.DBus connections are supported on Linux.");
    }

    /// <summary>Returns the original task when no cancellation adapter is required.</summary>
    /// <typeparam name="T">The reply type.</typeparam>
    /// <param name="operation">The in-flight operation.</param>
    /// <param name="cancellationToken">The wait cancellation.</param>
    /// <returns>The original or cancellable task.</returns>
    private static Task<T> WithCancellation<T>(Task<T> operation, CancellationToken cancellationToken) =>
        cancellationToken.CanBeCanceled ? CancelWaitAsync(operation, cancellationToken) : operation;

    /// <summary>Cancels an await without disconnecting unrelated operations or abandoning an eventual fault.</summary>
    /// <typeparam name="T">The reply type.</typeparam>
    /// <param name="operation">The in-flight operation.</param>
    /// <param name="cancellationToken">The wait cancellation.</param>
    /// <returns>The reply.</returns>
    private static async Task<T> CancelWaitAsync<T>(Task<T> operation, CancellationToken cancellationToken)
    {
        try
        {
            return await operation.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _ = ObserveCompletionAsync(operation);
            throw;
        }
    }

    /// <summary>Observes a late reply failure after the caller has already canceled its wait.</summary>
    /// <param name="operation">The operation whose result can no longer be returned to that caller.</param>
    /// <returns>A task that observes completion without publishing a second failure.</returns>
    [SuppressMessage("Style", "SST1429", Justification = "The canceled caller has left; all late operation failures must be observed without escaping a fire-and-forget task.")]
    private static async Task ObserveCompletionAsync(Task operation)
    {
        try
        {
            await operation.ConfigureAwait(false);
        }
        catch (Exception)
        {
            // The canceled caller no longer consumes this reply. Prevent an unobserved task fault.
        }
    }

    /// <summary>Checks ownership and wait cancellation before allocating or sending a message.</summary>
    /// <param name="cancellationToken">The wait cancellation.</param>
    private void PrepareCall(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        cancellationToken.ThrowIfCancellationRequested();
    }

    /// <summary>Rejects calls after this owner has closed the protocol.</summary>
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

    /// <summary>Builds a standard daemon call using the library's message writer and ownership transfer.</summary>
    /// <param name="member">The daemon member.</param>
    /// <param name="argument">The optional single-string argument.</param>
    /// <returns>A protocol-owned message buffer consumed by CallMethodAsync.</returns>
    private MessageBuffer CreateCall(string member, string? argument = null)
    {
        using var writer = _protocol.GetMessageWriter();
        writer.WriteMethodCallHeader(destination: Daemon, path: DaemonPath, @interface: Daemon, member: member, signature: argument is null ? null : "s");
        if (argument is not null)
        {
            writer.WriteString(argument);
        }

        return writer.CreateMessage();
    }
}

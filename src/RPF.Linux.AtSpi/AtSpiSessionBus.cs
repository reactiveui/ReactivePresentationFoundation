// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net.Sockets;
using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Linux.AtSpi;

/// <summary>Asks the session bus about accessibility: whether a screen reader is switched on and where the accessibility bus is.</summary>
internal static class AtSpiSessionBus
{
    /// <summary>Opens the session bus, or reports that there is none.</summary>
    /// <param name="cancellationToken">Cancels the connection.</param>
    /// <returns>The connection, or null when the session has no bus.</returns>
    internal static async Task<OwnedBus?> TryConnectAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await OwnedBus.ConnectSessionAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is InvalidOperationException or DBusConnectionException or IOException or SocketException)
        {
            return null;
        }
    }

    /// <summary>Checks whether a screen reader or another assistive technology is switched on.</summary>
    /// <param name="session">The session bus.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>Whether either switch is on.</returns>
    internal static async Task<bool> IsEnabledAsync(OwnedBus session, CancellationToken cancellationToken)
    {
        var enabled = await ReadFlagAsync(session, AtSpiNames.IsEnabledProperty, cancellationToken).ConfigureAwait(false);
        return enabled || await ReadFlagAsync(session, AtSpiNames.ScreenReaderEnabledProperty, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Asks the session bus for the address of the accessibility bus.</summary>
    /// <param name="session">The session bus.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The address, or null when the session has no accessibility bus.</returns>
    internal static async Task<string?> GetBusAddressAsync(OwnedBus session, CancellationToken cancellationToken)
    {
        var protocol = session.ProtocolConnection;
        MessageBuffer message;
        using (var writer = protocol.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(AtSpiNames.BusService, AtSpiNames.BusPath, AtSpiNames.BusInterface, AtSpiNames.GetAddressMethod);
            message = writer.CreateMessage();
        }

        try
        {
            return await protocol.CallMethodAsync(message, static (reply, _) => reply.GetBodyReader().ReadString()).WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DBusErrorReplyException)
        {
            return null;
        }
    }

    /// <summary>Reads one of the accessibility service's switches.</summary>
    /// <param name="session">The session bus.</param>
    /// <param name="property">The switch.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>Whether it is on.</returns>
    internal static async Task<bool> ReadFlagAsync(OwnedBus session, string property, CancellationToken cancellationToken)
    {
        var protocol = session.ProtocolConnection;
        MessageBuffer message;
        using (var writer = protocol.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(AtSpiNames.BusService, AtSpiNames.BusPath, AtSpiNames.PropertiesInterface, "Get", "ss");
            writer.WriteString(AtSpiNames.StatusInterface);
            writer.WriteString(property);
            message = writer.CreateMessage();
        }

        try
        {
            return await protocol.CallMethodAsync(message, static (reply, _) => reply.GetBodyReader().ReadVariantValue().GetBool()).WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DBusErrorReplyException)
        {
            return false;
        }
    }
}

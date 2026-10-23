// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>Stands in for the AT-SPI registry: it owns the registry name and accepts the call that attaches an application.</summary>
internal static class FakeRegistry
{
    /// <summary>The service name of the registry.</summary>
    private const string ServiceName = "org.a11y.atspi.Registry";

    /// <summary>Starts a connection that owns the registry name and accepts the embed call.</summary>
    /// <param name="address">The bus address.</param>
    /// <returns>The connection, to dispose at the end of the test.</returns>
    internal static async Task<DBusConnection> StartAsync(string address)
    {
        var connection = new DBusConnection(address);
        await connection.ConnectAsync();
        connection.AddMethodHandler(new EmbedHandler());
        await connection.RequestNameAsync(ServiceName, RequestNameOptions.Default);
        return connection;
    }

    /// <summary>Accepts the embed call and answers nothing else.</summary>
    private sealed class EmbedHandler : IPathMethodHandler
    {
        /// <inheritdoc/>
        public string Path => AtSpiNames.RootPath;

        /// <inheritdoc/>
        public bool HandlesChildPaths => false;

        /// <inheritdoc/>
        public ValueTask HandleMethodAsync(MethodContext context)
        {
            using var writer = context.CreateReplyWriter("(so)");
            writer.WriteStructureStart();
            writer.WriteString(string.Empty);
            writer.WriteObjectPath(AtSpiNames.NullPath);
            context.Reply(writer.CreateMessage());
            return ValueTask.CompletedTask;
        }
    }
}

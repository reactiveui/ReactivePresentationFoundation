// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;

namespace RPF.Printing.Tests;

/// <summary>Tests the local print server against the print system of the test process, which starts without print queues.</summary>
[NotInParallel(nameof(LocalPrintServerTests))]
public sealed class LocalPrintServerTests
{
    /// <summary>The name of the queue the default queue test installs.</summary>
    private const string DefaultQueue = "LocalPrintServerTests default";

    /// <summary>The name of the queue the connection test installs.</summary>
    private const string SharedQueue = "LocalPrintServerTests shared";

    /// <summary>The kinds that list connections.</summary>
    private static readonly EnumeratedPrintQueueTypes[] Connections = [EnumeratedPrintQueueTypes.Connections];

    /// <summary>The settings a filter names.</summary>
    private static readonly LocalPrintServerIndexedProperty[] BeepAndDefault = [LocalPrintServerIndexedProperty.BeepEnabled, LocalPrintServerIndexedProperty.DefaultPrintQueue];

    /// <summary>The names of the settings a filter names.</summary>
    private static readonly string[] PopupOnly = [nameof(PrintServer.NetPopup)];

    /// <summary>Verifies a machine without a default print queue reports that as a print server failure.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MissingDefaultQueueFails()
    {
        using var server = new LocalPrintServer();

        var failure = PrintSystemProbe.Catch<PrintServerException>(() => _ = server.DefaultPrintQueue);
        var staticFailure = PrintSystemProbe.Catch<PrintServerException>(static () => _ = LocalPrintServer.GetDefaultPrintQueue());
        var refresh = PrintSystemProbe.Catch<PrintServerException>(server.Refresh);

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.ServerName).IsEqualTo(server.Name);
        await Assert.That(staticFailure).IsNotNull();
        await Assert.That(refresh).IsNotNull();
    }

    /// <summary>Verifies the default print queue is set on commit, read by other servers and cleared when the queue is removed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultQueueIsSetReadAndRemoved()
    {
        using var server = new LocalPrintServer();
        using var queue = PrintSystemProbe.Install(server, DefaultQueue);
        bool deleted;
        string? beforeCommit;
        string defaultName;
        string hostName;
        bool kept;
        try
        {
            server.DefaultPrintQueue = queue;
            beforeCommit = PrintSystemProbe.Catch<PrintServerException>(static () => _ = LocalPrintServer.GetDefaultPrintQueue())?.ServerName;
            server.Commit();
            using var found = LocalPrintServer.GetDefaultPrintQueue();
            defaultName = found.Name;
            hostName = found.HostingPrintServer.Name;
            kept = ReferenceEquals(server.DefaultPrintQueue, queue);
        }
        finally
        {
            deleted = PrintServer.DeletePrintQueue(queue);
        }

        var deletedAgain = PrintServer.DeletePrintQueue(DefaultQueue);
        var afterDelete = PrintSystemProbe.Catch<PrintServerException>(static () => _ = LocalPrintServer.GetDefaultPrintQueue());

        await Assert.That(beforeCommit).IsEqualTo(server.Name);
        await Assert.That(defaultName).IsEqualTo(DefaultQueue);
        await Assert.That(hostName).IsEqualTo(server.Name);
        await Assert.That(kept).IsTrue();
        await Assert.That(deleted).IsTrue();
        await Assert.That(deletedAgain).IsFalse();
        await Assert.That(afterDelete).IsNotNull();
        await Assert.That(static () => PrintServer.DeletePrintQueue((PrintQueue)null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the machine connects to a shared queue, lists the connection and removes it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SharedQueueIsConnectedListedAndDisconnected()
    {
        using var server = new LocalPrintServer();
        using var queue = PrintSystemProbe.Install(server, SharedQueue, PrintQueueAttributes.Shared);
        var path = server.Name + '\\' + SharedQueue;
        bool connected;
        bool connectedAgain;
        bool disconnected;
        List<string> listed = [];
        List<string> hosts = [];
        PrintServerException? missing;
        PrintServerException? notConnected;
        try
        {
            connected = server.ConnectToPrintQueue(path);
            connectedAgain = server.ConnectToPrintQueue(queue);
            using var connections = server.GetPrintQueues(Connections);
            foreach (var connection in connections)
            {
                listed.Add(connection.Name);
                hosts.Add(connection.HostingPrintServer.Name);
            }

            disconnected = server.DisconnectFromPrintQueue(queue);
            notConnected = PrintSystemProbe.Catch<PrintServerException>(() => server.DisconnectFromPrintQueue(path));
            missing = PrintSystemProbe.Catch<PrintServerException>(() => server.ConnectToPrintQueue(server.Name + @"\No such queue"));
        }
        finally
        {
            _ = PrintServer.DeletePrintQueue(SharedQueue);
        }

        await Assert.That(connected).IsTrue();
        await Assert.That(connectedAgain).IsTrue();
        await Assert.That(listed).IsEquivalentTo([SharedQueue]);
        await Assert.That(hosts).IsEquivalentTo([server.Name]);
        await Assert.That(disconnected).IsTrue();
        await Assert.That(notConnected).IsNotNull();
        await Assert.That(missing).IsNotNull();
    }

    /// <summary>Verifies the constructors with a filter read the named settings at once and every local server has the default queue property.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FiltersReadTheNamedSettings()
    {
        using var indexed = new LocalPrintServer(BeepAndDefault);
        using var named = new LocalPrintServer(PopupOnly, PrintSystemDesiredAccess.EnumerateServer);
        using var indexedWithAccess = new LocalPrintServer(BeepAndDefault, PrintSystemDesiredAccess.EnumerateServer);
        using var namedOnly = new LocalPrintServer(PopupOnly);
        using var administrator = new LocalPrintServer(PrintSystemDesiredAccess.AdministrateServer);
        LocalPrintServer[] servers = [indexed, named, indexedWithAccess, namedOnly, administrator];
        List<bool> hasDefaultProperty = [];
        foreach (var server in servers)
        {
            hasDefaultProperty.Add(server.PropertiesCollection.GetProperty(nameof(LocalPrintServer.DefaultPrintQueue)) is not null);
        }

        bool[] read =
        [
            indexed.PropertiesCollection.GetProperty(nameof(PrintServer.BeepEnabled)).IsInitialized,
            indexed.PropertiesCollection.GetProperty(nameof(PrintServer.NetPopup)).IsInitialized,
            named.PropertiesCollection.GetProperty(nameof(PrintServer.NetPopup)).IsInitialized,
            named.PropertiesCollection.GetProperty(nameof(PrintServer.BeepEnabled)).IsInitialized,
            administrator.PropertiesCollection.GetProperty(nameof(PrintServer.BeepEnabled)).IsInitialized,
        ];
        Action[] calls =
        [
            () => _ = indexed.DefaultPrintQueue,
            () => indexed.DefaultPrintQueue = null,
            indexed.Commit,
            indexed.Refresh,
            () => indexed.ConnectToPrintQueue("x"),
            () => indexed.DisconnectFromPrintQueue("x"),
        ];
        var rejected = PrintSystemProbe.CountRejectedOnOtherThread(calls);

        await Assert.That(hasDefaultProperty).DoesNotContain(false);
        await Assert.That(read).IsEquivalentTo([true, false, true, false, false]);
        await Assert.That(rejected).IsEqualTo(calls.Length);
    }
}

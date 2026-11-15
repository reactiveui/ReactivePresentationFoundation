// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.IndexedProperties;

namespace RPF.Printing.Tests;

/// <summary>Tests the print server object against a print system inside the test process.</summary>
public sealed class PrintServerTests
{
    /// <summary>A spool directory.</summary>
    private const string SpoolDirectory = "/var/spool/tests";

    /// <summary>A restart timeout in seconds.</summary>
    private const int Timeout = 120;

    /// <summary>The major version the test print system reports.</summary>
    private const int MajorVersion = 3;

    /// <summary>The HRESULT WPF reports for every Win32 failure of the print system.</summary>
    private const int Win32Failure = unchecked((int)0x80070000);

    /// <summary>The settings a filter names.</summary>
    private static readonly PrintServerIndexedProperty[] BeepOnly = [PrintServerIndexedProperty.BeepEnabled];

    /// <summary>Verifies a print server reports its name and the settings of the print system.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ServerReportsNameAndSettings()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        var name = server.Name;
        var beep = server.BeepEnabled;
        var popup = server.NetPopup;
        var major = server.MajorVersion;
        var minor = server.MinorVersion;
        var subsystem = server.SubSystemVersion;
        var directory = server.DefaultSpoolDirectory;
        var restart = server.RestartJobOnPoolEnabled;
        ThreadPriority[] priorities = [server.PortThreadPriority, server.DefaultPortThreadPriority, server.SchedulerPriority, server.DefaultSchedulerPriority];
        var logging = server.EventLog;
        var nameProperty = (string)server.PropertiesCollection.GetProperty(nameof(PrintServer.Name)).Value;

        await Assert.That(name).IsEqualTo(PrintSystemProbe.ServerName);
        await Assert.That(nameProperty).IsEqualTo(PrintSystemProbe.ServerName);
        await Assert.That(beep).IsFalse();
        await Assert.That(popup).IsFalse();
        await Assert.That(major).IsEqualTo(MajorVersion);
        await Assert.That(minor).IsEqualTo(0);
        await Assert.That(subsystem).IsEqualTo((byte)0);
        await Assert.That(directory).IsNotEmpty();
        await Assert.That(restart).IsTrue();
        await Assert.That(priorities).All().Satisfy(static priority => priority.IsEqualTo(ThreadPriority.Normal));
        await Assert.That(logging).IsEqualTo(PrintServerEventLoggingTypes.LogPrintingWarningEvents);
    }

    /// <summary>Verifies changed settings reach the print system on commit and another server object reads them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChangedSettingsCommitToThePrintSystem()
    {
        var spooler = PrintSystemProbe.CreateSpooler();
        using var server = PrintSystemProbe.OpenServer(spooler, PrintSystemDesiredAccess.AdministrateServer);
        using var reader = PrintSystemProbe.OpenServer(spooler);
        var before = reader.BeepEnabled;

        server.BeepEnabled = true;
        server.RestartJobOnPoolTimeout = Timeout;
        server.DefaultSpoolDirectory = SpoolDirectory;
        server.EventLog = PrintServerEventLoggingTypes.LogAllPrintingEvents;
        server.SchedulerPriority = ThreadPriority.AboveNormal;
        var dirty = server.PropertiesCollection.GetProperty(nameof(PrintServer.BeepEnabled)).IsDirty;
        server.Commit();
        var clean = !server.PropertiesCollection.GetProperty(nameof(PrintServer.BeepEnabled)).IsDirty;
        var stale = reader.BeepEnabled;
        reader.Refresh();

        await Assert.That(before).IsFalse();
        await Assert.That(dirty).IsTrue();
        await Assert.That(clean).IsTrue();
        await Assert.That(stale).IsFalse();
        await Assert.That(reader.BeepEnabled).IsTrue();
        await Assert.That(reader.RestartJobOnPoolTimeout).IsEqualTo(Timeout);
        await Assert.That(reader.DefaultSpoolDirectory).IsEqualTo(SpoolDirectory);
        await Assert.That(reader.EventLog).IsEqualTo(PrintServerEventLoggingTypes.LogAllPrintingEvents);
        await Assert.That(reader.SchedulerPriority).IsEqualTo(ThreadPriority.AboveNormal);
    }

    /// <summary>Verifies a commit through a server that was not opened to administer it reports what was refused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CommitWithoutAdministerAccessReportsTheRefusedSettings()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        server.NetPopup = true;
        server.RestartJobOnPoolEnabled = false;

        var failure = PrintSystemProbe.Catch<PrintCommitAttributesException>(server.Commit);

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.HResult).IsEqualTo(Win32Failure);
        await Assert.That(failure.CommittedAttributesCollection).IsEmpty();
        await Assert.That(failure.FailedAttributesCollection).IsEquivalentTo([nameof(PrintServer.NetPopup), nameof(PrintServer.RestartJobOnPoolEnabled)]);
    }

    /// <summary>Verifies a value written to the property collection becomes the setting of the server.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertyCollectionWritesReachTheServerObject()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());

        server.PropertiesCollection.GetProperty(nameof(PrintServer.NetPopup)).Value = true;
        using var replacement = new PrintInt32Property(nameof(PrintServer.RestartJobOnPoolTimeout), Timeout);
        server.PropertiesCollection.SetProperty(nameof(PrintServer.RestartJobOnPoolTimeout), replacement);

        await Assert.That(server.NetPopup).IsTrue();
        await Assert.That(server.RestartJobOnPoolTimeout).IsEqualTo(Timeout);
        await Assert.That(server.PropertiesCollection.GetProperty(nameof(PrintServer.RestartJobOnPoolTimeout)).IsDirty).IsTrue();
    }

    /// <summary>Verifies code cannot change the name or the version of a print server.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task NameAndVersionBelongToThePrintSystem()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        var major = server.MajorVersion;

        var name = PrintSystemProbe.Catch<PrintServerException>(() => server.PropertiesCollection.GetProperty(nameof(PrintServer.Name)).Value = "Other");
        var version = PrintSystemProbe.Catch<PrintServerException>(() => server.PropertiesCollection.GetProperty(nameof(PrintServer.MajorVersion)).Value = major + 1);
        var minor = PrintSystemProbe.Catch<PrintServerException>(() => server.PropertiesCollection.GetProperty(nameof(PrintServer.MinorVersion)).Value = 1);

        await Assert.That(name).IsNotNull();
        await Assert.That(name!.ServerName).IsEqualTo(PrintSystemProbe.ServerName);
        await Assert.That(version).IsNotNull();
        await Assert.That(minor).IsNotNull();
        await Assert.That(server.Name).IsEqualTo(PrintSystemProbe.ServerName);
        await Assert.That(server.MajorVersion).IsEqualTo(major);
    }

    /// <summary>Verifies a server created with a filter reads the named settings at once and the others when asked.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [NotInParallel(nameof(LocalPrintServerTests))]
    public async Task FilterReadsTheNamedSettingsAtOnce()
    {
        using var filtered = new PrintServer(null, BeepOnly);
        using var delayed = new PrintServer();
        var beepRead = filtered.PropertiesCollection.GetProperty(nameof(PrintServer.BeepEnabled)).IsInitialized;
        var popupRead = filtered.PropertiesCollection.GetProperty(nameof(PrintServer.NetPopup)).IsInitialized;
        var delayedRead = delayed.PropertiesCollection.GetProperty(nameof(PrintServer.BeepEnabled)).IsInitialized;

        _ = filtered.NetPopup;
        _ = delayed.NetPopup;

        await Assert.That(beepRead).IsTrue();
        await Assert.That(popupRead).IsFalse();
        await Assert.That(delayedRead).IsFalse();
        await Assert.That(filtered.PropertiesCollection.GetProperty(nameof(PrintServer.NetPopup)).IsInitialized).IsTrue();
        await Assert.That(delayed.PropertiesCollection.GetProperty(nameof(PrintServer.BeepEnabled)).IsInitialized).IsTrue();
        await Assert.That(delayed.Name).IsEqualTo(@"\\" + Environment.MachineName);
    }

    /// <summary>Verifies a print server that cannot be reached fails with the name of the server.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [NotInParallel(nameof(LocalPrintServerTests))]
    public async Task UnreachableServerFails()
    {
        const string missing = @"\\no-such-print-server";

        var failure = PrintSystemProbe.Catch<PrintServerException>(static () => _ = new PrintServer(missing));

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.ServerName).IsEqualTo(missing);
        await Assert.That(failure.HResult).IsEqualTo(Win32Failure);
        await Assert.That(static () => new PrintServer(null, (PrintServerIndexedProperty[])null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a print server rejects calls from another thread and releases its properties when disposed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ServerBelongsToItsThreadAndDisposes()
    {
        var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        Action[] calls =
        [
            () => _ = server.BeepEnabled,
            () => server.BeepEnabled = true,
            server.Commit,
            server.Refresh,
            () => _ = server.GetPrintQueues(),
            () => _ = server.GetPrintQueue("Any"),
        ];

        var rejected = PrintSystemProbe.CountRejectedOnOtherThread(calls);
        server.Dispose();
        server.Dispose();

        await Assert.That(rejected).IsEqualTo(calls.Length);
        await Assert.That(server.PropertiesCollection).IsNull();
        await Assert.That(server.Name).IsEqualTo(PrintSystemProbe.ServerName);
    }
}

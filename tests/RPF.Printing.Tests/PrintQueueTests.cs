// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.IndexedProperties;

namespace RPF.Printing.Tests;

/// <summary>Tests print queues and their collections against a print system inside the test process.</summary>
public sealed class PrintQueueTests
{
    /// <summary>The name of a queue.</summary>
    private const string QueueName = "Office";

    /// <summary>The name of another queue.</summary>
    private const string OtherQueue = "Lab";

    /// <summary>A share name.</summary>
    private const string Share = "OfficeShare";

    /// <summary>A comment.</summary>
    private const string Comment = "Second floor";

    /// <summary>A location.</summary>
    private const string Location = "Room 2.14";

    /// <summary>A separator page file.</summary>
    private const string Separator = "separator.sep";

    /// <summary>A queue priority.</summary>
    private const int Priority = 7;

    /// <summary>A default job priority.</summary>
    private const int DefaultPriority = 3;

    /// <summary>A minute of the day.</summary>
    private const int StartMinute = 480;

    /// <summary>A later minute of the day.</summary>
    private const int UntilMinute = 1020;

    /// <summary>A number of copies.</summary>
    private const int Copies = 3;

    /// <summary>Another number of copies.</summary>
    private const int MoreCopies = 5;

    /// <summary>The HRESULT WPF reports for every Win32 failure of the print system.</summary>
    private const int Win32Failure = unchecked((int)0x80070000);

    /// <summary>A filter that names the comment.</summary>
    private static readonly string[] CommentOnly = [nameof(PrintQueue.Comment)];

    /// <summary>The kinds that list shared queues.</summary>
    private static readonly EnumeratedPrintQueueTypes[] SharedQueues = [EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Shared];

    /// <summary>The kinds that list connections.</summary>
    private static readonly EnumeratedPrintQueueTypes[] Connections = [EnumeratedPrintQueueTypes.Connections];

    /// <summary>Verifies an installed queue reports the settings it was installed with.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InstalledQueueReportsItsSettings()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());

        using var queue = server.InstallPrintQueue(
            QueueName,
            PrintSystemProbe.Driver,
            PrintSystemProbe.Ports,
            PrintSystemProbe.Processor,
            PrintQueueAttributes.Shared | PrintQueueAttributes.Queued,
            Share,
            Comment,
            Location,
            Separator,
            Priority,
            DefaultPriority);
        string[] texts = [queue.Name, queue.FullName, queue.ShareName, queue.Comment, queue.Location, queue.SeparatorFile, queue.Description];
        string[] parts = [queue.QueueDriver.Name, queue.QueuePort.Name, queue.QueuePrintProcessor.Name];
        int[] numbers = [queue.Priority, queue.DefaultPriority, queue.StartTimeOfDay, queue.UntilTimeOfDay, queue.NumberOfJobs, queue.AveragePagesPerMinute];
        bool[] flags = [queue.IsShared, queue.IsQueued, queue.IsDirect, queue.IsHidden, queue.IsPaused, queue.HasToner, queue.IsXpsDevice];
        var hosting = queue.HostingPrintServer;
        var attributes = queue.QueueAttributes;
        var status = queue.QueueStatus;
        var schema = queue.ClientPrintSchemaVersion;

        await Assert.That(texts).IsEquivalentTo([QueueName, QueueName, Share, Comment, Location, Separator, $"{QueueName},{PrintSystemProbe.Driver},{Location}"]);
        await Assert.That(parts).IsEquivalentTo([PrintSystemProbe.Driver, "LPT1:,LPT2:", PrintSystemProbe.Processor]);
        await Assert.That(numbers).IsEquivalentTo([Priority, DefaultPriority, 0, 0, 0, 0]);
        await Assert.That(flags).IsEquivalentTo([true, true, false, false, false, true, true]);
        await Assert.That(hosting).IsSameReferenceAs(server);
        await Assert.That(attributes).IsEqualTo(PrintQueueAttributes.Shared | PrintQueueAttributes.Queued);
        await Assert.That(status).IsEqualTo(PrintQueueStatus.None);
        await Assert.That(schema).IsEqualTo(1);
        await Assert.That(PrintQueue.MaxPrintSchemaVersion).IsEqualTo(1);
    }

    /// <summary>Verifies the installation with one text property stores the comment, the location or the share name.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InstallationStoresTheNamedTextProperty()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        var comment = new PrintQueueStringProperty { Name = Comment, Type = PrintQueueStringPropertyType.Comment };
        var location = new PrintQueueStringProperty { Name = Location, Type = PrintQueueStringPropertyType.Location };
        var unknown = new PrintQueueStringProperty { Name = Comment, Type = (PrintQueueStringPropertyType)Priority };

        using var first = InstallWithText(server, QueueName, comment, Priority, DefaultPriority);
        using var second = InstallWithText(server, OtherQueue, location, 1, 0);
        var refused = PrintSystemProbe.Catch<PrintServerException>(() => InstallWithText(server, Share, unknown, 1, 0));
        string?[] stored = [first.Comment, first.Location, second.Comment, second.Location];
        int[] priorities = [first.Priority, first.DefaultPriority];

        await Assert.That(stored).IsEquivalentTo([Comment, null, null, Location]);
        await Assert.That(priorities).IsEquivalentTo([Priority, DefaultPriority]);
        await Assert.That(refused).IsNotNull();
    }

    /// <summary>Verifies the installation from a property collection stores the properties and opens the queue to administer it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InstallationFromPropertiesAdministersTheQueue()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var parameters = new PrintPropertyDictionary();
        using var comment = new PrintStringProperty(nameof(PrintQueue.Comment), Comment);
        using var priority = new PrintInt32Property(nameof(PrintQueue.Priority), Priority);
        using var ignored = new PrintStringProperty(nameof(PrintQueue.Name), OtherQueue);
        var ticket = new PrintTicket { CopyCount = Copies };
        using var defaults = new PrintTicketProperty(nameof(PrintQueue.DefaultPrintTicket), ticket);
        parameters.Add(comment);
        parameters.Add(priority);
        parameters.Add(ignored);
        parameters.Add(defaults);

        using var queue = server.InstallPrintQueue(QueueName, PrintSystemProbe.Driver, PrintSystemProbe.Ports, PrintSystemProbe.Processor, parameters);
        var nothing = server.InstallPrintQueue(OtherQueue, null, PrintSystemProbe.Ports, PrintSystemProbe.Processor, parameters);
        queue.Pause();
        queue.Refresh();
        var copies = queue.DefaultPrintTicket.CopyCount;

        await Assert.That(nothing).IsNull();
        await Assert.That(queue.Name).IsEqualTo(QueueName);
        await Assert.That(queue.Comment).IsEqualTo(Comment);
        await Assert.That(queue.Priority).IsEqualTo(Priority);
        await Assert.That(queue.IsPaused).IsTrue();
        await Assert.That(copies).IsEqualTo(Copies);
    }

    /// <summary>Verifies installing a queue twice and opening a queue that does not exist fail with the print system exceptions.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DuplicateAndMissingQueuesFail()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var queue = PrintSystemProbe.Install(server, QueueName);

        var duplicate = PrintSystemProbe.Catch<PrintServerException>(() => PrintSystemProbe.Install(server, QueueName));
        var missing = PrintSystemProbe.Catch<PrintQueueException>(() => server.GetPrintQueue(OtherQueue));
        var notInstalled = PrintSystemProbe.Catch<PrintQueueException>(() => server.InstallPrintQueue(OtherQueue, null, PrintSystemProbe.Ports, PrintSystemProbe.Processor, PrintQueueAttributes.None));
        using var reopened = server.InstallPrintQueue(QueueName, null, null, null, PrintQueueAttributes.None);

        await Assert.That(duplicate).IsNotNull();
        await Assert.That(duplicate!.ServerName).IsEqualTo(PrintSystemProbe.ServerName);
        await Assert.That(missing).IsNotNull();
        await Assert.That(missing!.PrinterName).IsEqualTo(OtherQueue);
        await Assert.That(missing.HResult).IsEqualTo(Win32Failure);
        await Assert.That(notInstalled).IsNotNull();
        await Assert.That(reopened.Name).IsEqualTo(QueueName);
        await Assert.That(static () => new PrintQueue(null!, QueueName)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies changed properties reach the print system on commit and a new queue object reads them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChangedPropertiesCommitToThePrintSystem()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var installed = PrintSystemProbe.Install(server, QueueName);
        using var queue = new PrintQueue(server, QueueName, PrintSystemDesiredAccess.AdministratePrinter);
        using var driver = new PrintDriver("Other Driver");
        using var port = new PrintPort("FILE:");
        using var processor = new PrintProcessor("other");

        queue.Comment = Comment;
        queue.Location = Location;
        queue.SeparatorFile = Separator;
        queue.Priority = Priority;
        queue.DefaultPriority = DefaultPriority;
        queue.StartTimeOfDay = StartMinute;
        queue.UntilTimeOfDay = UntilMinute;
        queue.QueueDriver = driver;
        queue.QueuePort = port;
        queue.QueuePrintProcessor = processor;
        var dirty = queue.PropertiesCollection.GetProperty(nameof(PrintQueue.Comment)).IsDirty;
        var stale = installed.Comment;
        queue.Commit();
        var clean = !queue.PropertiesCollection.GetProperty(nameof(PrintQueue.Comment)).IsDirty;
        installed.Refresh();
        string[] texts = [installed.Comment, installed.Location, installed.SeparatorFile, installed.QueueDriver.Name, installed.QueuePort.Name, installed.QueuePrintProcessor.Name];
        int[] numbers = [installed.Priority, installed.DefaultPriority, installed.StartTimeOfDay, installed.UntilTimeOfDay];

        await Assert.That(dirty).IsTrue();
        await Assert.That(stale).IsNull();
        await Assert.That(clean).IsTrue();
        await Assert.That(texts).IsEquivalentTo([Comment, Location, Separator, "Other Driver", "FILE:", "other"]);
        await Assert.That(numbers).IsEquivalentTo([Priority, DefaultPriority, StartMinute, UntilMinute]);
    }

    /// <summary>Verifies a queue that was only opened to use it cannot commit changes or be paused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QueueOpenedToUseItCannotBeChanged()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var queue = PrintSystemProbe.Install(server, QueueName);
        queue.Comment = Comment;
        queue.Priority = Priority;

        var commit = PrintSystemProbe.Catch<PrintCommitAttributesException>(queue.Commit);
        var pause = PrintSystemProbe.Catch<PrintQueueException>(queue.Pause);
        var resume = PrintSystemProbe.Catch<PrintQueueException>(queue.Resume);
        var purge = PrintSystemProbe.Catch<PrintQueueException>(queue.Purge);

        await Assert.That(commit).IsNotNull();
        await Assert.That(commit!.FailedAttributesCollection).IsEquivalentTo([nameof(PrintQueue.Comment), nameof(PrintQueue.Priority)]);
        await Assert.That(commit.CommittedAttributesCollection).IsEmpty();
        await Assert.That(pause).IsNotNull();
        await Assert.That(pause!.PrinterName).IsEqualTo(QueueName);
        await Assert.That(resume).IsNotNull();
        await Assert.That(purge).IsNotNull();
    }

    /// <summary>Verifies a share name shares the queue and no share name stops sharing it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ShareNameSharesTheQueue()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var installed = PrintSystemProbe.Install(server, QueueName, PrintQueueAttributes.Queued);
        using var queue = new PrintQueue(server, QueueName, PrintSystemDesiredAccess.AdministratePrinter);

        queue.ShareName = Share;
        var sharedBeforeCommit = queue.IsShared;
        queue.Commit();
        installed.Refresh();
        var shared = installed.IsShared;
        var attributes = installed.QueueAttributes;
        queue.ShareName = null;
        queue.Commit();
        installed.Refresh();

        await Assert.That(sharedBeforeCommit).IsTrue();
        await Assert.That(shared).IsTrue();
        await Assert.That(attributes).IsEqualTo(PrintQueueAttributes.Queued | PrintQueueAttributes.Shared);
        await Assert.That(installed.IsShared).IsFalse();
        await Assert.That(installed.ShareName).IsNull();
        await Assert.That(installed.QueueAttributes).IsEqualTo(PrintQueueAttributes.Queued);
    }

    /// <summary>Verifies a queue pauses and resumes, and a refresh discards changes that were not committed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QueuePausesResumesAndRefreshes()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var installed = PrintSystemProbe.Install(server, QueueName);
        using var queue = new PrintQueue(server, QueueName, PrintSystemDesiredAccess.AdministratePrinter);

        queue.Pause();
        var staleStatus = queue.IsPaused;
        queue.Refresh();
        var paused = queue.IsPaused;
        var status = queue.QueueStatus;
        queue.Resume();
        queue.Purge();
        queue.Comment = Comment;
        queue.Refresh();

        await Assert.That(staleStatus).IsFalse();
        await Assert.That(paused).IsTrue();
        await Assert.That(status).IsEqualTo(PrintQueueStatus.Paused);
        await Assert.That(queue.IsPaused).IsFalse();
        await Assert.That(queue.Comment).IsNull();
        await Assert.That(queue.PropertiesCollection.GetProperty(nameof(PrintQueue.Comment)).IsDirty).IsFalse();
    }

    /// <summary>Verifies a queue created with a filter reads the named properties at once and the others when asked.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FilterReadsTheNamedPropertiesAtOnce()
    {
        var spooler = PrintSystemProbe.CreateSpooler();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var installed = server.InstallPrintQueue(
            QueueName,
            PrintSystemProbe.Driver,
            PrintSystemProbe.Ports,
            PrintSystemProbe.Processor,
            PrintQueueAttributes.None,
            null,
            Comment,
            Location,
            null,
            1,
            0);
        using var writer = new PrintQueue(server, QueueName, PrintSystemDesiredAccess.AdministratePrinter);

        using var queue = new PrintQueue(server, QueueName, CommentOnly);
        using var indexed = new PrintQueue(server, QueueName, [PrintQueueIndexedProperty.Location]);
        var commentRead = queue.PropertiesCollection.GetProperty(nameof(PrintQueue.Comment)).IsInitialized;
        var locationRead = queue.PropertiesCollection.GetProperty(nameof(PrintQueue.Location)).IsInitialized;
        var indexedRead = indexed.PropertiesCollection.GetProperty(nameof(PrintQueue.Location)).IsInitialized;
        var location = queue.Location;
        writer.Location = Share;
        writer.Commit();
        queue.Refresh();

        await Assert.That(commentRead).IsTrue();
        await Assert.That(locationRead).IsFalse();
        await Assert.That(indexedRead).IsTrue();
        await Assert.That(location).IsEqualTo(Location);
        await Assert.That(queue.Location).IsEqualTo(Share);
    }

    /// <summary>Verifies a queue is renamed through its name property and removed through the print server.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QueueIsRenamedThroughItsNameProperty()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var installed = PrintSystemProbe.Install(server, QueueName);
        using var queue = new PrintQueue(server, QueueName, PrintSystemDesiredAccess.AdministratePrinter);

        queue.PropertiesCollection.GetProperty(nameof(PrintQueue.Name)).Value = OtherQueue;
        var nameBeforeCommit = queue.Name;
        var fullNameBeforeCommit = queue.FullName;
        queue.Commit();
        using var renamed = server.GetPrintQueue(OtherQueue);
        var old = PrintSystemProbe.Catch<PrintQueueException>(() => server.GetPrintQueue(QueueName));

        await Assert.That(nameBeforeCommit).IsEqualTo(OtherQueue);
        await Assert.That(fullNameBeforeCommit).IsEqualTo(QueueName);
        await Assert.That(queue.FullName).IsEqualTo(OtherQueue);
        await Assert.That(renamed.Name).IsEqualTo(OtherQueue);
        await Assert.That(old).IsNotNull();
    }

    /// <summary>Verifies the print tickets of a queue are read, replaced and written, also when a ticket is changed in place.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PrintTicketsAreReadAndWritten()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var installed = PrintSystemProbe.Install(server, QueueName);
        using var queue = new PrintQueue(server, QueueName, PrintSystemDesiredAccess.AdministratePrinter);
        var defaultCopies = queue.DefaultPrintTicket.CopyCount;
        var settings = queue.CurrentJobSettings;
        var settingsTicket = settings.CurrentPrintTicket;
        var userTicket = queue.UserPrintTicket;

        queue.UserPrintTicket = new() { CopyCount = Copies };
        queue.Commit();
        installed.Refresh();
        var userCopies = installed.UserPrintTicket.CopyCount;
        var untouchedDefault = installed.DefaultPrintTicket.CopyCount;
        queue.DefaultPrintTicket.CopyCount = MoreCopies;
        queue.Commit();
        installed.Refresh();

        await Assert.That(defaultCopies).IsEqualTo(1);
        await Assert.That(settingsTicket).IsSameReferenceAs(userTicket);
        await Assert.That(queue.CurrentJobSettings).IsSameReferenceAs(settings);
        await Assert.That(userCopies).IsEqualTo(Copies);
        await Assert.That(untouchedDefault).IsEqualTo(1);
        await Assert.That(installed.DefaultPrintTicket.CopyCount).IsEqualTo(MoreCopies);
        await Assert.That(installed.UserPrintTicket.CopyCount).IsEqualTo(Copies);
    }

    /// <summary>Verifies the print server lists its queues by kind and a collection holds the queues added to it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ServerListsQueuesByKind()
    {
        var spooler = PrintSystemProbe.CreateSpooler();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var plain = PrintSystemProbe.Install(server, QueueName);
        using var shared = PrintSystemProbe.Install(server, OtherQueue, PrintQueueAttributes.Shared);
        _ = spooler.Connect(PrintSystemProbe.ServerName + '\\' + OtherQueue);

        using var all = server.GetPrintQueues();
        using var sharedOnly = server.GetPrintQueues(SharedQueues);
        using var connections = server.GetPrintQueues(CommentOnly, Connections);
        using var indexed = server.GetPrintQueues([PrintQueueIndexedProperty.Comment]);
        using var empty = new PrintQueueCollection { plain };
        var names = Names(all);
        var sharedNames = Names(sharedOnly);
        var connectionNames = Names(connections);
        var indexedNames = Names(indexed);
        var added = Names(empty);
        var untyped = 0;
        var enumerator = all.GetNonGenericEnumerator();
        while (enumerator.MoveNext())
        {
            untyped++;
        }

        var rejected = PrintSystemProbe.CountRejectedOnOtherThread([() => empty.Add(shared), () => _ = empty.GetEnumerator()]);
        empty.Dispose();
        var afterDispose = Names(empty);

        await Assert.That(names).IsEquivalentTo([QueueName, OtherQueue]);
        await Assert.That(sharedNames).IsEquivalentTo([OtherQueue]);
        await Assert.That(connectionNames).IsEquivalentTo([OtherQueue]);
        await Assert.That(indexedNames).IsEquivalentTo([QueueName, OtherQueue]);
        await Assert.That(added).IsEquivalentTo([QueueName]);
        await Assert.That(untyped).IsEqualTo(names.Count);
        await Assert.That(rejected).IsEqualTo(names.Count);
        await Assert.That(afterDispose).IsEmpty();
        await Assert.That(PrintQueueCollection.SyncRoot).IsSameReferenceAs(PrintQueueCollection.SyncRoot);
    }

    /// <summary>Verifies a queue rejects calls from another thread, fails once it is removed and releases its properties when disposed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QueueBelongsToItsThreadAndDisposes()
    {
        var spooler = PrintSystemProbe.CreateSpooler();
        using var server = PrintSystemProbe.OpenServer(spooler);
        var queue = PrintSystemProbe.Install(server, QueueName);
        Action[] calls =
        [
            () => _ = queue.Comment,
            () => queue.Comment = Comment,
            () => _ = queue.FullName,
            () => _ = queue.IsPaused,
            () => _ = queue.IsXpsDevice,
            () => _ = queue.CurrentJobSettings,
            () => queue.PrintingIsCancelled = true,
            () => queue.InPartialTrust = true,
            queue.Commit,
            queue.Refresh,
            queue.Pause,
        ];

        var rejected = PrintSystemProbe.CountRejectedOnOtherThread(calls);
        queue.PrintingIsCancelled = true;
        queue.InPartialTrust = true;
        bool[] plain = [queue.PrintingIsCancelled, queue.InPartialTrust];
        _ = spooler.FindQueue(QueueName).Delete();
        var removed = PrintSystemProbe.Catch<PrintQueueException>(queue.Refresh);
        queue.Dispose();
        queue.Dispose();

        await Assert.That(rejected).IsEqualTo(calls.Length);
        await Assert.That(plain).IsEquivalentTo([true, true]);
        await Assert.That(removed).IsNotNull();
        await Assert.That(queue.PropertiesCollection).IsNull();
        await Assert.That(queue.Name).IsEqualTo(QueueName);
    }

    /// <summary>Installs a queue with one text property and its priorities.</summary>
    /// <param name="server">The print server.</param>
    /// <param name="name">The name of the queue.</param>
    /// <param name="text">The text property.</param>
    /// <param name="priority">The priority of the queue.</param>
    /// <param name="defaultPriority">The priority of new jobs.</param>
    /// <returns>The queue.</returns>
    private static PrintQueue InstallWithText(PrintServer server, string name, PrintQueueStringProperty text, int priority, int defaultPriority) =>
        server.InstallPrintQueue(name, PrintSystemProbe.Driver, PrintSystemProbe.Ports, PrintSystemProbe.Processor, PrintQueueAttributes.None, text, priority, defaultPriority);

    /// <summary>Reads the names of the queues of a collection.</summary>
    /// <param name="queues">The collection.</param>
    /// <returns>The names, in the order of the collection.</returns>
    private static List<string> Names(PrintQueueCollection queues)
    {
        List<string> names = [];
        foreach (var queue in queues)
        {
            names.Add(queue.Name);
        }

        return names;
    }
}

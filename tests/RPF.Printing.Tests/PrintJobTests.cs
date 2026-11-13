// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Xps.Packaging;

namespace RPF.Printing.Tests;

/// <summary>Tests print jobs, their collection and the stream that spools them, against a print system inside the test process.</summary>
public sealed class PrintJobTests
{
    /// <summary>The name of the queue.</summary>
    private const string QueueName = "Office";

    /// <summary>The name of a job.</summary>
    private const string JobName = "Report";

    /// <summary>The name of another job.</summary>
    private const string OtherJob = "Invoice";

    /// <summary>The name WPF gives a job the caller did not name.</summary>
    private const string DefaultJobName = "Print System Document";

    /// <summary>A number of copies.</summary>
    private const int Copies = 4;

    /// <summary>The number of jobs the file copy test leaves in the queue.</summary>
    private const int CopiedJobs = 2;

    /// <summary>The priority the queue gives new jobs.</summary>
    private const int QueueJobPriority = 42;

    /// <summary>The time the fixed clock of the print system shows.</summary>
    private static readonly DateTimeOffset Now = new(2026, 11, 13, 9, 30, 0, TimeSpan.Zero);

    /// <summary>The document of a job.</summary>
    private static readonly byte[] Document = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];

    /// <summary>More data of a document.</summary>
    private static readonly byte[] Trailer = [11, 12, 13, 14, 15];

    /// <summary>Verifies an added job spools the document written to its stream and reports its values.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AddedJobSpoolsItsDocument()
    {
        var observed = Run();

        await Assert.That(observed.Identifier).IsEqualTo(1);
        await Assert.That(observed.Spooling).IsTrue();
        await Assert.That(observed.Texts).IsEquivalentTo([JobName, JobName, Environment.UserName]);
        await Assert.That(observed.Numbers).IsEquivalentTo([Document.Length, 1, 0, 0, 0, 0, 0]);
        await Assert.That(observed.Flags).DoesNotContain(true);
        await Assert.That(observed.Submitted).IsEqualTo(Now.UtcDateTime);
        await Assert.That(observed.Priority).IsEqualTo(PrintJobPriority.Default);
        await Assert.That(observed.Status).IsEqualTo(PrintJobStatus.None);
        await Assert.That(observed.HostsMatch).IsTrue();
        await Assert.That(observed.Jobs).IsEqualTo(1);
        await Assert.That(observed.Spooled).IsEquivalentTo(Document);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (int Identifier, bool Spooling, string[] Texts, int[] Numbers, bool[] Flags, DateTime Submitted,
            PrintJobPriority Priority, PrintJobStatus Status, bool HostsMatch, int Jobs, byte[] Spooled) Run()
        {
            var spooler = PrintSystemProbe.CreateSpooler(Now);
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = PrintSystemProbe.Install(server, QueueName);
            using var job = queue.AddJob(JobName);
            var identifier = job.JobIdentifier;
            var spooling = job.IsSpooling;
            var stream = job.JobStream;
            stream.Write(Document, 0, Document.Length);
            stream.Close();
            job.Refresh();
            queue.Refresh();
            string[] texts = [job.Name, job.JobName, job.Submitter];
            int[] numbers = [job.JobSize, job.PositionInPrintQueue, job.NumberOfPages, job.NumberOfPagesPrinted, job.StartTimeOfDay, job.UntilTimeOfDay, job.TimeSinceStartedPrinting];
            bool[] flags = [job.IsSpooling, job.IsPaused, job.IsDeleted, job.IsPrinting, job.IsCompleted, job.IsInError];
            var queueProperty = job.PropertiesCollection.GetProperty(nameof(PrintSystemJobInfo.HostingPrintQueue)).Value;
            var hostsMatch = ReferenceEquals(job.HostingPrintQueue, queue) && ReferenceEquals(job.HostingPrintServer, server) && ReferenceEquals(queueProperty, queue);
            var spooled = spooler.FindQueue(QueueName).Jobs.GetDocument(identifier);
            return (identifier, spooling, texts, numbers, flags, job.TimeJobSubmitted, job.Priority, job.JobStatus, hostsMatch, queue.NumberOfJobs, spooled);
        }
    }

    /// <summary>Verifies a job without a name gets the default name, and the print ticket and priority the queue or the caller supplies.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task JobGetsDefaultNameTicketAndPriority()
    {
        var spooler = PrintSystemProbe.CreateSpooler();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var installed = PrintSystemProbe.Install(server, QueueName);
        using var queue = new PrintQueue(server, QueueName, PrintSystemDesiredAccess.AdministratePrinter);
        queue.UserPrintTicket = new() { CopyCount = Copies };
        queue.DefaultPriority = QueueJobPriority;
        queue.Commit();

        using var unnamed = queue.AddJob();
        using var named = queue.AddJob(JobName, new PrintTicket { CopyCount = 1 });
        var jobs = spooler.FindQueue(QueueName).Jobs;
        var userCopies = jobs.GetTicket(unnamed.JobIdentifier)?.CopyCount;
        var callerCopies = jobs.GetTicket(named.JobIdentifier)?.CopyCount;
        named.JobName = OtherJob;

        await Assert.That(unnamed.Name).IsEqualTo(DefaultJobName);
        await Assert.That(unnamed.JobName).IsEqualTo(DefaultJobName);
        await Assert.That(unnamed.Priority).IsEqualTo((PrintJobPriority)QueueJobPriority);
        await Assert.That(userCopies).IsEqualTo(Copies);
        await Assert.That(callerCopies).IsEqualTo(1);
        await Assert.That(named.JobName).IsEqualTo(OtherJob);
        await Assert.That(named.Name).IsEqualTo(JobName);
        await Assert.That(named.JobIdentifier).IsEqualTo(unnamed.JobIdentifier + 1);
    }

    /// <summary>Verifies a job whose stream is closed without data is given up.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task JobWithoutDataIsGivenUp()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var queue = PrintSystemProbe.Install(server, QueueName);
        using var job = queue.AddJob(JobName);

        job.JobStream.Close();
        job.Refresh();
        queue.Refresh();
        var paused = PrintSystemProbe.Catch<PrintJobException>(job.Pause);

        await Assert.That(job.IsDeleted).IsTrue();
        await Assert.That(job.JobStatus).IsEqualTo(PrintJobStatus.Deleted);
        await Assert.That(queue.NumberOfJobs).IsEqualTo(0);
        await Assert.That(paused).IsNotNull();
    }

    /// <summary>Verifies a job is paused, resumed, restarted and canceled, and a canceled job takes no more commands.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task JobIsControlled()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var queue = PrintSystemProbe.Install(server, QueueName);
        using var job = Spool(queue, JobName);
        using var observer = queue.GetJob(job.JobIdentifier);

        job.Pause();
        var paused = job.IsPaused;
        observer.Refresh();
        var observedPause = observer.IsPaused;
        job.Resume();
        var resumed = !job.IsPaused;
        job.Restart();
        var restarted = job.IsRestarted;
        job.Cancel();
        var canceled = job.IsDeleted;
        observer.Refresh();
        var observedCancel = observer.IsDeleted;
        var again = PrintSystemProbe.Catch<PrintJobException>(job.Cancel);
        var resume = PrintSystemProbe.Catch<PrintJobException>(job.Resume);
        var restart = PrintSystemProbe.Catch<PrintJobException>(job.Restart);
        var gone = PrintSystemProbe.Catch<PrintJobException>(() => queue.GetJob(job.JobIdentifier));
        var commit = PrintSystemProbe.Catch<NotSupportedException>(job.Commit);
        bool[] outcomes = [paused, observedPause, resumed, restarted, canceled, observedCancel];

        await Assert.That(outcomes).DoesNotContain(false);
        await Assert.That(again).IsNotNull();
        await Assert.That(resume).IsNotNull();
        await Assert.That(restart).IsNotNull();
        await Assert.That(gone).IsNotNull();
        await Assert.That(commit).IsNotNull();
    }

    /// <summary>Verifies the queue lists its jobs in order, purges them, and a collection holds the jobs added to it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QueueListsAndPurgesItsJobs()
    {
        using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
        using var installed = PrintSystemProbe.Install(server, QueueName);
        using var queue = new PrintQueue(server, QueueName, PrintSystemDesiredAccess.AdministratePrinter);
        using var first = Spool(queue, JobName);
        using var second = Spool(queue, OtherJob);

        using var jobs = queue.GetPrintJobInfoCollection();
        List<string> names = [];
        List<int> positions = [];
        foreach (var job in jobs)
        {
            names.Add(job.JobName);
            positions.Add(job.PositionInPrintQueue);
        }

        var untyped = 0;
        var enumerator = jobs.GetNonGenericEnumerator();
        while (enumerator.MoveNext())
        {
            untyped++;
        }

        jobs.Add(first);
        var afterAdd = CountJobs(jobs);
        var rejected = PrintSystemProbe.CountRejectedOnOtherThread([() => jobs.Add(second), () => _ = jobs.GetEnumerator()]);
        jobs.Dispose();
        var afterDispose = CountJobs(jobs);
        queue.Purge();
        queue.Refresh();
        using var purged = queue.GetPrintJobInfoCollection();
        first.Refresh();
        var missingQueue = PrintSystemProbe.Catch<PrintJobException>(static () => PrintSystemJobInfo.Get(null!, 1));

        await Assert.That(names).IsEquivalentTo([JobName, OtherJob]);
        await Assert.That(positions).IsEquivalentTo([1, names.Count]);
        await Assert.That(untyped).IsEqualTo(names.Count);
        await Assert.That(afterAdd).IsEqualTo(names.Count + 1);
        await Assert.That(rejected).IsEqualTo(names.Count);
        await Assert.That(afterDispose).IsEqualTo(0);
        await Assert.That(queue.NumberOfJobs).IsEqualTo(0);
        await Assert.That(CountJobs(purged)).IsEqualTo(0);
        await Assert.That(first.IsDeleted).IsTrue();
        await Assert.That(missingQueue).IsNotNull();
        await Assert.That(missingQueue!.InnerException).IsTypeOf<ArgumentNullException>();
        await Assert.That(static () => new PrintJobInfoCollection(null!, [])).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a job rejects calls from another thread and ends its job when it is disposed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task JobBelongsToItsThreadAndDisposes()
    {
        var spooler = PrintSystemProbe.CreateSpooler();
        using var server = PrintSystemProbe.OpenServer(spooler);
        using var queue = PrintSystemProbe.Install(server, QueueName);
        var job = queue.AddJob(JobName);
        var identifier = job.JobIdentifier;
        Action[] calls =
        [
            () => _ = job.JobName,
            () => job.JobName = OtherJob,
            () => _ = job.JobIdentifier,
            () => _ = job.JobStream,
            () => _ = job.IsPaused,
            () => _ = job.HostingPrintQueue,
            () => _ = job.HostingPrintServer,
            job.Pause,
            job.Refresh,
            job.Commit,
        ];

        var rejected = PrintSystemProbe.CountRejectedOnOtherThread(calls);
        WriteDocument(job);
        job.Dispose();
        job.Dispose();
        var spooled = spooler.FindQueue(QueueName).Jobs.GetDocument(identifier);

        await Assert.That(rejected).IsEqualTo(calls.Length);
        await Assert.That(spooled).IsEquivalentTo(Document);
        await Assert.That(job.PropertiesCollection).IsNull();
    }

    /// <summary>Verifies a print queue stream that commits on close is read, positioned and spooled as a whole.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StreamThatCommitsOnCloseSpoolsEverything()
    {
        var observed = Run();

        await Assert.That(observed.Identifier).IsEqualTo(1);
        await Assert.That(observed.Abilities).DoesNotContain(false);
        await Assert.That(observed.Positions).IsEquivalentTo([Document.Length, Document.Length, 1L]);
        await Assert.That(observed.Read).IsEquivalentTo([Document[1], Document[2]]);
        await Assert.That(observed.Failures).DoesNotContain(false);
        await Assert.That(observed.SizeBeforeClose).IsEqualTo(0);
        await Assert.That(observed.AfterClose).IsEqualTo(0);
        await Assert.That(observed.Spooled).IsEquivalentTo([.. Document, .. Trailer]);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (int Identifier, bool[] Abilities, long[] Positions, byte[] Read, bool[] Failures, int SizeBeforeClose, int AfterClose, byte[] Spooled) Run()
        {
            var spooler = PrintSystemProbe.CreateSpooler();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = PrintSystemProbe.Install(server, QueueName);
            using var stream = new PrintQueueStream(queue, JobName, true);
            var identifier = stream.JobIdentifier;
            bool[] abilities = [stream.CanRead, stream.CanSeek, stream.CanWrite];
            stream.Write(Document, 0, Document.Length);
            stream.Flush();
            long[] positions = [stream.Length, stream.Position, stream.Seek(1, SeekOrigin.Begin)];
            var read = new byte[2];
            stream.ReadExactly(read, 0, read.Length);
            stream.Position = stream.Length;
            stream.Write(Trailer, 0, Trailer.Length);
            var setLength = PrintSystemProbe.Catch<NotSupportedException>(() => stream.SetLength(1)) is not null;
            var sizeBeforeClose = (int)spooler.FindQueue(QueueName).Jobs.GetValue(identifier, nameof(PrintSystemJobInfo.JobSize))!;
            stream.Close();
            stream.Close();
            stream.Write(Document, 0, Document.Length);
            var disposedLength = PrintSystemProbe.Catch<ObjectDisposedException>(() => _ = stream.Length) is not null;
            return (identifier, abilities, positions, read, [setLength, disposedLength], sizeBeforeClose, stream.JobIdentifier, spooler.FindQueue(QueueName).Jobs.GetDocument(identifier));
        }
    }

    /// <summary>Verifies a print queue stream hands a finished page to the queue and the rest when it is closed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StreamCommitsPageByPage()
    {
        var observed = Run(this);

        await Assert.That(observed.Sizes).IsEquivalentTo([0, Document.Length, Document.Length + Trailer.Length]);
        await Assert.That(observed.Pages).IsEquivalentTo([1, 1]);
        await Assert.That(observed.Spooling).IsEquivalentTo([true, false]);
        await Assert.That(observed.Copies).IsEqualTo(Copies);
        await Assert.That(observed.MissingArguments).IsTrue();

        // The print objects belong to one thread, so the print work runs without awaits.
        static (int[] Sizes, int[] Pages, bool[] Spooling, int? Copies, bool MissingArguments) Run(object sender)
        {
            var spooler = PrintSystemProbe.CreateSpooler();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = PrintSystemProbe.Install(server, QueueName);
            using var stream = new PrintQueueStream(queue, JobName, false, new PrintTicket { CopyCount = Copies });
            using var job = queue.GetJob(stream.JobIdentifier);
            stream.Write(Document, 0, Document.Length);
            var sizeBeforePage = job.JobSize;
            stream.HandlePackagingProgressEvent(sender, new(PackagingAction.FixedPageCompleted, 1));
            job.Refresh();
            var sizeAfterPage = job.JobSize;
            var pagesAfterPage = job.NumberOfPages;
            var spoolingBeforeClose = job.IsSpooling;
            stream.HandlePackagingProgressEvent(sender, new(PackagingAction.AddingFixedPage, 1));
            stream.Write(Trailer, 0, Trailer.Length);
            var missingArguments = PrintSystemProbe.Catch<ArgumentNullException>(() => stream.HandlePackagingProgressEvent(sender, null!)) is not null;
            stream.Close();
            job.Refresh();
            var copies = spooler.FindQueue(QueueName).Jobs.GetTicket(job.JobIdentifier)?.CopyCount;
            return ([sizeBeforePage, sizeAfterPage, job.JobSize], [pagesAfterPage, job.NumberOfPages], [spoolingBeforeClose, job.IsSpooling], copies, missingArguments);
        }
    }

    /// <summary>Verifies canceling printing on the queue gives the job up and fails the writes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CanceledPrintingGivesTheJobUp()
    {
        var observed = Run();

        await Assert.That(observed.Canceled).DoesNotContain(false);
        await Assert.That(observed.Reset).IsTrue();
        await Assert.That(observed.Deleted).IsTrue();
        await Assert.That(observed.BadArguments).DoesNotContain(false);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (bool[] Canceled, bool Reset, bool Deleted, bool[] BadArguments) Run()
        {
            using var server = PrintSystemProbe.OpenServer(PrintSystemProbe.CreateSpooler());
            using var queue = PrintSystemProbe.Install(server, QueueName);
            using var stream = new PrintQueueStream(queue, JobName);
            using var job = queue.GetJob(stream.JobIdentifier);
            stream.Write(Document, 0, Document.Length);
            queue.PrintingIsCancelled = true;
            var beginWrite = PrintSystemProbe.Catch<PrintingCanceledException>(() => stream.BeginWrite(Document, 0, Document.Length, null, null)) is not null;
            var endWrite = PrintSystemProbe.Catch<PrintingCanceledException>(() => stream.EndWrite(null!)) is not null;
            var write = PrintSystemProbe.Catch<PrintingCanceledException>(() => stream.Write(Document, 0, Document.Length)) is not null;
            var reset = !queue.PrintingIsCancelled;
            job.Refresh();
            var badBuffer = PrintSystemProbe.Catch<ArgumentNullException>(() => stream.BeginWrite(null!, 0, 1, null, null)) is not null;
            var emptyWrite = PrintSystemProbe.Catch<ArgumentNullException>(() => stream.BeginWrite(Document, 0, 0, null, null)) is not null;
            var noResult = PrintSystemProbe.Catch<ArgumentNullException>(() => stream.EndWrite(null!)) is not null;
            return ([beginWrite, endWrite, write], reset, job.IsDeleted, [badBuffer, emptyWrite, noResult]);
        }
    }

    /// <summary>Verifies a write started on another thread reaches the job, and a job canceled in the queue fails the next page.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BackgroundWritesAndCanceledJobs()
    {
        var observed = Run(this);

        await Assert.That(observed.Spooled).IsEquivalentTo(Document);
        await Assert.That(observed.PageFailed).IsTrue();

        // The print objects belong to one thread, so the print work runs without awaits.
        static (byte[] Spooled, bool PageFailed) Run(object sender)
        {
            var spooler = PrintSystemProbe.CreateSpooler();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = PrintSystemProbe.Install(server, QueueName);
            using var stream = new PrintQueueStream(queue, JobName);
            using var canceled = new PrintQueueStream(queue, OtherJob);
            using var job = queue.GetJob(canceled.JobIdentifier);
            var identifier = stream.JobIdentifier;
            var pending = stream.BeginWrite(Document, 0, Document.Length, null, null);
            stream.EndWrite(pending);
            stream.Close();
            canceled.Write(Document, 0, Document.Length);
            job.Cancel();
            var page = PrintSystemProbe.Catch<PrintingCanceledException>(() => canceled.HandlePackagingProgressEvent(sender, new(PackagingAction.FixedPageCompleted, 1)));
            return (spooler.FindQueue(QueueName).Jobs.GetDocument(identifier), page is not null);
        }
    }

    /// <summary>Verifies an XPS document file is copied to a queue that takes XPS documents, and failures are reported as job failures.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DocumentFileIsCopiedToTheQueue()
    {
        var observed = Run();

        await Assert.That(observed.Spooled).IsEquivalentTo(Document);
        await Assert.That(observed.SpooledWithTicket).IsEquivalentTo(Document);
        await Assert.That(observed.HasJobStream).IsFalse();
        await Assert.That(observed.Name).IsEqualTo(DefaultJobName);
        await Assert.That(observed.Copies).IsEqualTo(Copies);
        await Assert.That(observed.Missing).IsTypeOf<FileNotFoundException>();
        await Assert.That(observed.SlowCopyFailed).IsTrue();
        await Assert.That(observed.Jobs).IsEqualTo(CopiedJobs);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (byte[] Spooled, byte[] SpooledWithTicket, bool HasJobStream, string Name, int? Copies, Exception? Missing, bool SlowCopyFailed, int Jobs) Run()
        {
            var spooler = PrintSystemProbe.CreateSpooler();
            using var server = PrintSystemProbe.OpenServer(spooler);
            using var queue = PrintSystemProbe.Install(server, QueueName);
            var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                File.WriteAllBytes(path, Document);
                using var job = queue.AddJob(JobName, path, true);
                using var withTicket = queue.AddJob(null, path, true, new() { CopyCount = Copies });
                var jobs = spooler.FindQueue(QueueName).Jobs;
                var spooled = jobs.GetDocument(job.JobIdentifier);
                var spooledWithTicket = jobs.GetDocument(withTicket.JobIdentifier);
                var copies = jobs.GetTicket(withTicket.JobIdentifier)?.CopyCount;
                var missing = PrintSystemProbe.Catch<PrintJobException>(() => queue.AddJob(JobName, $"{path}.missing", true));
                var slowCopy = PrintSystemProbe.Catch<PrintJobException>(() => queue.AddJob(JobName, path, false));
                queue.Refresh();
                return (spooled, spooledWithTicket, job.JobStream is not null, withTicket.JobName, copies, missing?.InnerException, slowCopy is not null, queue.NumberOfJobs);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }

    /// <summary>Writes the document to the stream of a job. The print objects belong to one thread, so the write is not awaited.</summary>
    /// <param name="job">The job.</param>
    private static void WriteDocument(PrintSystemJobInfo job) => job.JobStream.Write(Document, 0, Document.Length);

    /// <summary>Counts the jobs of a collection.</summary>
    /// <param name="jobs">The collection.</param>
    /// <returns>The number of jobs.</returns>
    private static int CountJobs(PrintJobInfoCollection jobs)
    {
        var count = 0;
        foreach (var job in jobs)
        {
            count += job is null ? 0 : 1;
        }

        return count;
    }

    /// <summary>Adds a job with a document and ends it.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="name">The name of the job.</param>
    /// <returns>The job.</returns>
    private static PrintSystemJobInfo Spool(PrintQueue queue, string name)
    {
        var job = queue.AddJob(name);
        WriteDocument(job);
        job.JobStream.Close();
        job.Refresh();
        return job;
    }
}

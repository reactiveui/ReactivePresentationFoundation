// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.Spooling.Ipp;

namespace RPF.Printing.Tests;

/// <summary>Checks real CUPS job enumeration through the public collection.</summary>
[NotInParallel]
public sealed class NativePrintJobInfoCollectionTests
{
    /// <summary>Checks that a newly created job is present in typed and untyped enumerations.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EnumeratesSubmittedJob()
    {
        var observed = Run();
        await Assert.That(observed.Typed).IsTrue();
        await Assert.That(observed.Untyped).IsTrue();

        static (bool Typed, bool Untyped) Run()
        {
            using var transport = DisposableCupsJobs.OpenTransport();
            using var server = PrintSystemProbe.OpenServer(new IppPrintSpooler(transport, Environment.MachineName));
            using var queue = server.GetPrintQueue("RPF-CI");
            using var job = queue.AddJob($"RPF collection {Guid.NewGuid()}");
            try
            {
                using var jobs = new PrintJobInfoCollection(queue, ["JobIdentifier", "JobName"]);
                var typed = false;
                foreach (var listed in jobs)
                {
                    typed |= listed.JobIdentifier == job.JobIdentifier && listed.JobName == job.JobName;
                }

                var untyped = false;
                var enumerator = jobs.GetNonGenericEnumerator();
                while (enumerator.MoveNext())
                {
                    using var listed = (PrintSystemJobInfo)enumerator.Current;
                    untyped |= listed.JobIdentifier == job.JobIdentifier;
                }

                (enumerator as IDisposable)?.Dispose();
                return (typed, untyped);
            }
            finally
            {
                job.Cancel();
            }
        }
    }
}

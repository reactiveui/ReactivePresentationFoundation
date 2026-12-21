// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.Spooling.Ipp;

namespace RPF.Printing.Tests;

/// <summary>Checks lookup, refresh and cancellation of real disposable CUPS jobs.</summary>
[NotInParallel]
public sealed class NativePrintSystemJobInfoTests
{
    /// <summary>Looks up a created job and confirms cancellation updates its public status.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LooksUpRefreshesAndCancelsJob()
    {
        var observed = Run();
        await Assert.That(observed.Identifier).IsGreaterThan(0);
        await Assert.That(observed.NameMatches).IsTrue();
        await Assert.That(observed.HostMatches).IsTrue();
        await Assert.That(observed.Deleted).IsTrue();

        static (int Identifier, bool NameMatches, bool HostMatches, bool Deleted) Run()
        {
            using var transport = DisposableCupsJobs.OpenTransport();
            using var server = PrintSystemProbe.OpenServer(new IppPrintSpooler(transport, Environment.MachineName));
            using var queue = server.GetPrintQueue("RPF-CI");
            using var job = queue.AddJob($"RPF job {Guid.NewGuid()}");
            var cancelled = false;
            try
            {
                using var lookup = PrintSystemJobInfo.Get(queue, job.JobIdentifier);
                lookup.Refresh();
                var nameMatches = lookup.JobName == job.JobName;
                var hostMatches = ReferenceEquals(lookup.HostingPrintQueue, queue);
                lookup.Cancel();
                cancelled = true;
                return (lookup.JobIdentifier, nameMatches, hostMatches, lookup.IsDeleted);
            }
            finally
            {
                if (!cancelled)
                {
                    job.Cancel();
                }
            }
        }
    }
}

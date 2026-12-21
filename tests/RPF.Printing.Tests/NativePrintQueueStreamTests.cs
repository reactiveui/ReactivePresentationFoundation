// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Printing;
using System.Printing.Spooling.Ipp;

namespace RPF.Printing.Tests;

/// <summary>Exercises document spooling against the explicitly opted-in disposable local queue.</summary>
[NotInParallel]
public sealed class NativePrintQueueStreamTests
{
    /// <summary>Verifies seekable spooling and submission of a document to CUPS.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StreamSubmitsDocumentOnClose()
    {
        const int documentLength = 5;
        var observed = Run();
        await Assert.That(observed.Identifier).IsGreaterThan(0);
        await Assert.That(observed.Length).IsEqualTo((long)documentLength);
        await Assert.That(observed.FirstByte).IsEqualTo((int)'%');
        await Assert.That(observed.ClosedIdentifier).IsEqualTo(0);

        static (int Identifier, long Length, int FirstByte, int ClosedIdentifier) Run()
        {
            using var transport = DisposableCupsJobs.OpenTransport();
            using var server = PrintSystemProbe.OpenServer(new IppPrintSpooler(transport, Environment.MachineName));
            using var queue = server.GetPrintQueue("RPF-CI");
            using var stream = new PrintQueueStream(queue, $"RPF stream {Guid.NewGuid()}", true);
            var identifier = stream.JobIdentifier;
            try
            {
                stream.Write("%!PS\n"u8.ToArray(), 0, documentLength);
                var length = stream.Length;
                _ = stream.Seek(0, SeekOrigin.Begin);
                var first = stream.ReadByte();
                stream.Close();
                return (identifier, length, first, stream.JobIdentifier);
            }
            finally
            {
                stream.Close();
                using var job = PrintSystemJobInfo.Get(queue, identifier);
                job.Cancel();
            }
        }
    }
}

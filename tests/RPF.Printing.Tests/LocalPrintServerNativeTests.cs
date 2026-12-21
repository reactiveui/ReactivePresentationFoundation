// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.Spooling;

namespace RPF.Printing.Tests;

/// <summary>Reads the configured queue through the native local server.</summary>
[NotInParallel(nameof(LocalPrintServerTests))]
public sealed class LocalPrintServerNativeTests
{
    /// <summary>Checks local server queue resolution without changing the default printer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalServerResolvesConfiguredQueue()
    {
        var name = NativePrintingFixture.QueueName();
        using var transport = NativePrintingFixture.CreateTransport();
        var previous = PrintSpooler.Current;
        string actual;
        try
        {
            PrintSpooler.Current = NativePrintingFixture.CreateSpooler(transport);
            using var server = new LocalPrintServer(PrintSystemDesiredAccess.EnumerateServer);
            using var queue = server.GetPrintQueue(name);
            queue.Refresh();
            actual = queue.Name;
        }
        finally
        {
            PrintSpooler.Current = previous;
        }

        await Assert.That(actual).IsEqualTo(name);
    }
}

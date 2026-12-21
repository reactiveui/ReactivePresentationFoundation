// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;

namespace RPF.Printing.Tests;

/// <summary>Exercises native print server enumeration and queue lookup.</summary>
public sealed class PrintServerNativeTests
{
    /// <summary>Checks filtered server enumeration agrees with direct queue lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FilteredEnumerationContainsConfiguredQueue()
    {
        var name = NativePrintingFixture.QueueName();
        using var transport = NativePrintingFixture.CreateTransport();
        using var server = new PrintServer(NativePrintingFixture.CreateSpooler(transport), null!);
        using var queues = server.GetPrintQueues([nameof(PrintQueue.Name)]);
        var found = false;
        foreach (var queue in queues)
        {
            using (queue)
            {
                found |= string.Equals(queue.Name, name, StringComparison.Ordinal);
            }
        }

        using var direct = server.GetPrintQueue(name);
        var actual = direct.Name;
        await Assert.That(found).IsTrue();
        await Assert.That(actual).IsEqualTo(name);
    }
}

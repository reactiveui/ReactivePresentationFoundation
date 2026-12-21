// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;

namespace RPF.Printing.Tests;

/// <summary>Exercises collection enumeration over real local queues.</summary>
public sealed class PrintQueueCollectionNativeTests
{
    /// <summary>Checks generic and non-generic enumerators expose the same native queue objects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratorsExposeSameNativeQueues()
    {
        var name = NativePrintingFixture.QueueName();
        using var transport = NativePrintingFixture.CreateTransport();
        using var server = new PrintServer(NativePrintingFixture.CreateSpooler(transport), null!);
        using var queues = new PrintQueueCollection(server, [nameof(PrintQueue.Name)]);
        var names = new List<string>();
        foreach (var queue in queues)
        {
            names.Add(queue.Name);
        }

        var second = new List<string>();
        var enumerator = queues.GetNonGenericEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                second.Add(((PrintQueue)enumerator.Current).Name);
            }
        }
        finally
        {
            (enumerator as IDisposable)?.Dispose();
            foreach (var queue in queues)
            {
                queue.Dispose();
            }
        }

        await Assert.That(names).Contains(name);
        await Assert.That(second).IsEquivalentTo(names);
    }
}

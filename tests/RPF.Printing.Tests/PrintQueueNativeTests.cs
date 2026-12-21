// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;

namespace RPF.Printing.Tests;

/// <summary>Reads queue metadata from the Windows spooler or local CUPS.</summary>
public sealed class PrintQueueNativeTests
{
    /// <summary>Checks refreshing a native queue retains identity and exposes its job count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefreshReadsNativeQueueMetadata()
    {
        var name = NativePrintingFixture.QueueName();
        using var transport = NativePrintingFixture.CreateTransport();
        using var server = new PrintServer(NativePrintingFixture.CreateSpooler(transport), null!);
        using var queue = new PrintQueue(server, name, PrintSystemDesiredAccess.UsePrinter);
        queue.Refresh();
        var actual = queue.Name;
        var fullName = queue.FullName;
        var jobs = queue.NumberOfJobs;
        var driver = queue.QueueDriver.Name;
        queue.Refresh();
        var refreshedName = queue.Name;
        await Assert.That(actual).IsEqualTo(name);
        await Assert.That(refreshedName).IsEqualTo(actual);
        await Assert.That(fullName).IsNotNullOrEmpty();
        await Assert.That(driver).IsNotNullOrEmpty();
        await Assert.That(jobs).IsGreaterThanOrEqualTo(0);
    }
}

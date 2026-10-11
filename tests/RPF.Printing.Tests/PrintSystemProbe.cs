// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.Spooling;
using System.Printing.Spooling.Schema;

namespace RPF.Printing.Tests;

/// <summary>Helpers for tests of the print system objects, which belong to the thread that created them.</summary>
internal static class PrintSystemProbe
{
    /// <summary>The name of the machine of the print systems the tests create.</summary>
    internal const string Machine = "TESTBOX";

    /// <summary>The name of the print server of the print systems the tests create.</summary>
    internal const string ServerName = @"\\" + Machine;

    /// <summary>The driver of the queues the tests install.</summary>
    internal const string Driver = "Test Driver";

    /// <summary>The print processor of the queues the tests install.</summary>
    internal const string Processor = "winprint";

    /// <summary>The ports of the queues the tests install.</summary>
    private static readonly string[] PortNames = ["LPT1:", "LPT2:"];

    /// <summary>Gets a copy of the ports of the queues the tests install.</summary>
    internal static string[] Ports => [.. PortNames];

    /// <summary>Creates a print system of its own, so that tests do not see the queues of each other. Its printers default to A4 media.</summary>
    /// <returns>The print system.</returns>
    internal static MemoryPrintSpooler CreateSpooler() => new(Machine, null, PrintDeviceDescription.CreateGeneric(true));

    /// <summary>Creates a print system of its own whose printers are described by the caller.</summary>
    /// <param name="device">What the printers can do.</param>
    /// <returns>The print system.</returns>
    internal static MemoryPrintSpooler CreateSpooler(PrintDeviceDescription device) => new(Machine, null, device);

    /// <summary>Creates a print system of its own whose clock stands still.</summary>
    /// <param name="now">The time the clock shows.</param>
    /// <returns>The print system.</returns>
    internal static MemoryPrintSpooler CreateSpooler(DateTimeOffset now) => new(Machine, new FixedClock(now), PrintDeviceDescription.CreateGeneric(true));

    /// <summary>Opens the print server of a print system.</summary>
    /// <param name="spooler">The print system.</param>
    /// <param name="access">The access to open the server with.</param>
    /// <returns>The print server.</returns>
    internal static PrintServer OpenServer(IPrintSpooler spooler, PrintSystemDesiredAccess access = PrintSystemDesiredAccess.None) => new(spooler, null, access);

    /// <summary>Installs a queue with the test driver, ports and print processor.</summary>
    /// <param name="server">The print server.</param>
    /// <param name="name">The name of the queue.</param>
    /// <param name="attributes">The attributes of the queue.</param>
    /// <returns>The queue, opened to use it.</returns>
    internal static PrintQueue Install(PrintServer server, string name, PrintQueueAttributes attributes = PrintQueueAttributes.None) =>
        server.InstallPrintQueue(name, Driver, Ports, Processor, attributes);

    /// <summary>Runs an action and returns the exception of the given type it throws.</summary>
    /// <typeparam name="T">The type of the exception.</typeparam>
    /// <param name="action">The action.</param>
    /// <returns>The exception; null when the action throws nothing of that type.</returns>
    internal static T? Catch<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T failure)
        {
            return failure;
        }

        return null;
    }

    /// <summary>Runs calls on a thread other than the calling one and counts those that fail because another thread owns the object.</summary>
    /// <param name="calls">The calls to run.</param>
    /// <returns>The number of calls that threw <see cref="InvalidOperationException"/>.</returns>
    internal static int CountRejectedOnOtherThread(Action[] calls)
    {
        var rejected = 0;
        var thread = new Thread(() =>
        {
            foreach (var call in calls)
            {
                rejected += Catch<InvalidOperationException>(call) is null ? 0 : 1;
            }
        });
        thread.Start();
        thread.Join();
        return rejected;
    }

    /// <summary>A clock that stands still.</summary>
    /// <param name="now">The time the clock shows.</param>
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        /// <inheritdoc/>
        public override DateTimeOffset GetUtcNow() => now;
    }
}

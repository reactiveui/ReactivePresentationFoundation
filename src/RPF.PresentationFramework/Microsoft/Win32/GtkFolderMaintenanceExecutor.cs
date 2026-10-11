// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Bounds blocking GTK folder maintenance independently of snapshot reads.</summary>
internal static class GtkFolderMaintenanceExecutor
{
    /// <summary>The maximum number of maintenance operations that can block simultaneously.</summary>
    private const int WorkerCount = 2;

    /// <summary>Protects the global FIFO and wakeup state.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Pending operations, removable when their owning dialog closes.</summary>
    private static readonly LinkedList<Ticket> Pending = [];

    /// <summary>Wakes a worker when pending work is available.</summary>
    private static readonly SemaphoreSlim Ready = new(0);

    /// <summary>Whether a wakeup has already been issued.</summary>
    private static bool _signalled;

    /// <summary>Starts a fixed number of background threads outside the shared thread pool.</summary>
    static GtkFolderMaintenanceExecutor()
    {
        for (var index = 0; index < WorkerCount; index++)
        {
            var thread = new Thread(WorkLoop) { IsBackground = true, Name = "RPF GTK folder maintenance" };
            thread.Start();
        }
    }

    /// <summary>Adds an operation to the global FIFO.</summary>
    /// <param name="action">The maintenance operation.</param>
    /// <returns>A ticket that can remove the operation before it starts.</returns>
    /// <remarks>The action must capture its failures rather than let them escape a worker thread.</remarks>
    internal static Ticket Enqueue(Action action)
    {
        var ticket = new Ticket(action);
        lock (Gate)
        {
            ticket.Node = Pending.AddLast(ticket);
            Signal();
        }

        return ticket;
    }

    /// <summary>Issues at most one outstanding wakeup while holding the gate.</summary>
    private static void Signal()
    {
        if (_signalled || Pending.Count == 0)
        {
            return;
        }

        _signalled = true;
        _ = Ready.Release();
    }

    /// <summary>Executes queued operations without holding the global gate during maintenance work.</summary>
    private static void WorkLoop()
    {
        while (true)
        {
            Ready.Wait();
            Ticket? ticket = null;
            lock (Gate)
            {
                _signalled = false;
                if (Pending.First is { } first)
                {
                    ticket = first.Value;
                    Pending.RemoveFirst();
                    ticket.Node = null;
                }

                Signal();
            }

            ticket?.Run();
        }
    }

    /// <summary>A queued operation that can be cancelled without stopping a running operation.</summary>
    /// <param name="action">The maintenance operation.</param>
    internal sealed class Ticket(Action action)
    {
        /// <summary>Gets or sets the linked queue node while the operation is pending.</summary>
        internal LinkedListNode<Ticket>? Node { get; set; }

        /// <summary>Removes a pending operation, or leaves an already running operation alone.</summary>
        /// <returns>Whether the operation was removed before starting.</returns>
        internal bool Cancel()
        {
            lock (Gate)
            {
                if (Node is { } node)
                {
                    Pending.Remove(node);
                    Node = null;
                    return true;
                }

                return false;
            }
        }

        /// <summary>Runs the operation after the queue has released its gate.</summary>
        internal void Run() => action();
    }
}

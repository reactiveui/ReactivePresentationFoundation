// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Bounds custom shortcut preflight independently of other GTK filesystem workers.</summary>
internal static class GtkFolderCustomPlacesExecutor
{
    /// <summary>The maximum number of filesystem reads that can block simultaneously.</summary>
    private const int WorkerCount = 2;

    /// <summary>Protects the global FIFO and wakeup state.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Pending reads, removable when their owning dialog closes.</summary>
    private static readonly LinkedList<Ticket> Pending = [];

    /// <summary>Wakes a worker when pending work is available.</summary>
    private static readonly SemaphoreSlim Ready = new(0);

    /// <summary>Whether a wakeup has already been issued.</summary>
    private static bool _signalled;

    /// <summary>Starts a fixed number of background threads outside the shared thread pool.</summary>
    static GtkFolderCustomPlacesExecutor()
    {
        for (var index = 0; index < WorkerCount; index++)
        {
            var thread = new Thread(WorkLoop) { IsBackground = true, Name = "RPF GTK folder custom places" };
            thread.Start();
        }
    }

    /// <summary>Adds a read to the global FIFO.</summary>
    /// <param name="action">The read operation.</param>
    /// <returns>A ticket that can remove the operation before it starts.</returns>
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

    /// <summary>Executes queued reads without holding the global gate during filesystem work.</summary>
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
                    ticket.Running = true;
                }

                Signal();
            }

            ticket?.Run();
        }
    }

    /// <summary>A queued operation that can be cancelled without stopping a running read.</summary>
    /// <param name="action">The read operation.</param>
    internal sealed class Ticket(Action action)
    {
        /// <summary>Workers still inside a read after their dialog was closed.</summary>
        private static int _abandoned;

        /// <summary>Whether the running read has already been abandoned.</summary>
        private bool _cancelled;

        /// <summary>Gets or sets a value indicating whether a worker owns this ticket, under the queue lock.</summary>
        internal bool Running { get; set; }

        /// <summary>Gets or sets the linked queue node while the operation is pending.</summary>
        internal LinkedListNode<Ticket>? Node { get; set; }

        /// <summary>Withdraws optional shortcuts only when every worker is serving a closed dialog.</summary>
        /// <returns>Whether the unstarted read was removed from the queue.</returns>
        internal bool TryWithdrawIfExhausted()
        {
            if (Volatile.Read(ref _abandoned) != WorkerCount)
            {
                return false;
            }

            lock (Gate)
            {
                if (_abandoned != WorkerCount || Node is not { } node)
                {
                    return false;
                }

                Pending.Remove(node);
                Node = null;
                return true;
            }
        }

        /// <summary>Removes a pending operation or records an abandoned running read.</summary>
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

                if (Running && !_cancelled)
                {
                    _cancelled = true;
                    Volatile.Write(ref _abandoned, _abandoned + 1);
                }

                return false;
            }
        }

        /// <summary>Runs the operation after the queue has released its gate.</summary>
        internal void Run()
        {
            try
            {
                action();
            }
            finally
            {
                lock (Gate)
                {
                    Running = false;
                    if (_cancelled)
                    {
                        Volatile.Write(ref _abandoned, _abandoned - 1);
                    }
                }
            }
        }
    }
}

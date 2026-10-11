// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Bounds blocking watch preparations across all GTK folder dialog lifetimes.</summary>
internal static class GtkFolderWatchExecutor
{
    /// <summary>The maximum number of watch preparations that can block simultaneously in each lane.</summary>
    private const int WorkerCount = 2;

    /// <summary>Protects both FIFOs and their wakeup state.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Pending watch preparations, removable when their owning dialog closes.</summary>
    private static readonly LinkedList<Ticket> Pending = [];

    /// <summary>Pending periodic watch preparations, isolated from foreground work.</summary>
    private static readonly LinkedList<Ticket> PeriodicPending = [];

    /// <summary>Wakes a worker when pending work is available.</summary>
    private static readonly SemaphoreSlim Ready = new(0);

    /// <summary>Wakes a periodic worker when pending work is available.</summary>
    private static readonly SemaphoreSlim PeriodicReady = new(0);

    /// <summary>Whether a wakeup has already been issued.</summary>
    private static bool _signalled;

    /// <summary>Whether a periodic wakeup has already been issued.</summary>
    private static bool _periodicSignalled;

    /// <summary>Whether the periodic workers have been started.</summary>
    private static bool _periodicStarted;

    /// <summary>Starts a fixed number of background threads outside the shared thread pool.</summary>
    static GtkFolderWatchExecutor()
    {
        for (var index = 0; index < WorkerCount; index++)
        {
            var thread = new Thread(static () => WorkLoop(false)) { IsBackground = true, Name = "RPF GTK folder watch preparation" };
            thread.Start();
        }
    }

    /// <summary>Adds a watch preparation to the appropriate global FIFO.</summary>
    /// <param name="action">The watch preparation.</param>
    /// <param name="periodic">Whether the operation belongs to the periodic lane.</param>
    /// <returns>A ticket that can remove the operation before it starts.</returns>
    internal static Ticket Enqueue(Action action, bool periodic = false)
    {
        var ticket = new Ticket(action, periodic);
        lock (Gate)
        {
            if (periodic && !_periodicStarted)
            {
                for (var index = 0; index < WorkerCount; index++)
                {
                    var thread = new Thread(static () => WorkLoop(true)) { IsBackground = true, Name = "RPF GTK folder periodic watch preparation" };
                    thread.Start();
                }

                _periodicStarted = true;
            }

            ticket.Node = (periodic ? PeriodicPending : Pending).AddLast(ticket);
            Signal(periodic);
        }

        return ticket;
    }

    /// <summary>Issues at most one outstanding wakeup while holding the gate.</summary>
    /// <param name="periodic">Whether the periodic lane should be signalled.</param>
    private static void Signal(bool periodic)
    {
        if (periodic)
        {
            if (!_periodicSignalled && PeriodicPending.Count != 0)
            {
                _periodicSignalled = true;
                _ = PeriodicReady.Release();
            }

            return;
        }

        if (_signalled || Pending.Count == 0)
        {
            return;
        }

        _signalled = true;
        _ = Ready.Release();
    }

    /// <summary>Executes queued preparations without holding the global gate during filesystem work.</summary>
    /// <param name="periodic">Whether to serve the periodic lane.</param>
    private static void WorkLoop(bool periodic)
    {
        var ready = periodic ? PeriodicReady : Ready;
        var pending = periodic ? PeriodicPending : Pending;
        while (true)
        {
            ready.Wait();
            Ticket? ticket = null;
            lock (Gate)
            {
                if (periodic)
                {
                    _periodicSignalled = false;
                }
                else
                {
                    _signalled = false;
                }

                if (pending.First is { } first)
                {
                    ticket = first.Value;
                    pending.RemoveFirst();
                    ticket.Node = null;
                }

                Signal(periodic);
            }

            ticket?.Run();
        }
    }

    /// <summary>A queued operation that can be cancelled without stopping a running preparation.</summary>
    /// <param name="action">The watch preparation.</param>
    /// <param name="periodic">Whether the operation belongs to the periodic lane.</param>
    internal sealed class Ticket(Action action, bool periodic)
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
                    (periodic ? PeriodicPending : Pending).Remove(node);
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

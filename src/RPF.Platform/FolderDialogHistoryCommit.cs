// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace RPF.Platform;

/// <summary>Persists accepted folders on bounded workers independent of startup reads.</summary>
internal sealed class FolderDialogHistoryCommit : IDisposable
{
    /// <summary>The maximum number of simultaneous history writes.</summary>
    private const int WorkerCount = 2;

    /// <summary>Protects the pending FIFO.</summary>
    private static readonly Lock QueueGate = new();

    /// <summary>Pending writes, removable before execution.</summary>
    private static readonly LinkedList<FolderDialogHistoryCommit> Pending = [];

    /// <summary>Clients whose writes are currently running.</summary>
    private static readonly HashSet<Guid> ActiveClients = [];

    /// <summary>Wakes an available writer.</summary>
    private static readonly SemaphoreSlim Ready = new(0);

    /// <summary>Whether a worker wakeup is already pending.</summary>
    private static bool _signalled;

    /// <summary>Protects completion and disposal.</summary>
    private readonly Lock _gate = new();

    /// <summary>The accepted history owner.</summary>
    private readonly FolderDialogHistory _history;

    /// <summary>The captured client.</summary>
    private readonly Guid _client;

    /// <summary>The first accepted folder.</summary>
    private readonly string _folder;

    /// <summary>The pending queue node, protected by the queue gate.</summary>
    private LinkedListNode<FolderDialogHistoryCommit>? _node;

    /// <summary>The captured worker failure.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Whether the operation has completed.</summary>
    private bool _completed;

    /// <summary>Whether the owner has abandoned delivery.</summary>
    private bool _disposed;

    /// <summary>Starts bounded background writers while preserving order within each client.</summary>
    static FolderDialogHistoryCommit()
    {
        for (var index = 0; index < WorkerCount; index++)
        {
            var thread = new Thread(WorkLoop) { IsBackground = true, Name = "RPF Cocoa folder history" };
            thread.Start();
        }
    }

    /// <summary>Initializes a new instance of the <see cref="FolderDialogHistoryCommit"/> class.</summary>
    /// <param name="history">The history service.</param>
    /// <param name="client">The captured client identifier.</param>
    /// <param name="folder">The first accepted path.</param>
    internal FolderDialogHistoryCommit(FolderDialogHistory history, Guid client, string folder)
    {
        _history = history;
        _client = client;
        _folder = folder;
        lock (QueueGate)
        {
            _node = Pending.AddLast(this);
            Signal();
        }
    }

    /// <summary>Removes queued work and abandons a running write without waiting for I/O.</summary>
    public void Dispose()
    {
        lock (QueueGate)
        {
            if (_node is { } node)
            {
                Pending.Remove(node);
                _node = null;
            }
        }

        lock (_gate)
        {
            _disposed = true;
            _failure = null;
        }
    }

    /// <summary>Checks whether persistence completed, rethrowing a worker failure.</summary>
    /// <returns>Whether the accepted history is committed.</returns>
    internal bool TryTake()
    {
        lock (_gate)
        {
            if (_disposed || !_completed)
            {
                return false;
            }

            _failure?.Throw();
            return true;
        }
    }

    /// <summary>Issues at most one pending worker wakeup while holding the queue gate.</summary>
    private static void Signal()
    {
        if (_signalled || FindRunnable() is null)
        {
            return;
        }

        _signalled = true;
        _ = Ready.Release();
    }

    /// <summary>Finds the earliest pending write whose client is not already active.</summary>
    /// <returns>A runnable queue node, or null.</returns>
    private static LinkedListNode<FolderDialogHistoryCommit>? FindRunnable()
    {
        for (var node = Pending.First; node is not null; node = node.Next)
        {
            if (!ActiveClients.Contains(node.Value._client))
            {
                return node;
            }
        }

        return null;
    }

    /// <summary>Processes writes without holding the queue lock during I/O.</summary>
    private static void WorkLoop()
    {
        while (true)
        {
            Ready.Wait();
            FolderDialogHistoryCommit? work = null;
            lock (QueueGate)
            {
                _signalled = false;
                if (FindRunnable() is { } first)
                {
                    work = first.Value;
                    Pending.Remove(first);
                    work._node = null;
                    _ = ActiveClients.Add(work._client);
                }

                Signal();
            }

            if (work is not null)
            {
                try
                {
                    work.Run();
                }
                finally
                {
                    lock (QueueGate)
                    {
                        _ = ActiveClients.Remove(work._client);
                        Signal();
                    }
                }
            }
        }
    }

    /// <summary>Writes accepted history and publishes the result when still observed.</summary>
    private void Run()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }
        }

        ExceptionDispatchInfo? failure = null;
        try
        {
            _history.Remember(_client, [_folder]);
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }

        lock (_gate)
        {
            if (!_disposed)
            {
                _failure = failure;
                _completed = true;
            }
        }
    }
}

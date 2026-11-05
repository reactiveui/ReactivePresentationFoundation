// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace RPF.Platform;

/// <summary>Persists accepted folders on an ordered worker independent of startup reads.</summary>
internal sealed class FolderDialogHistoryCommit : IDisposable
{
    /// <summary>Protects the pending FIFO.</summary>
    private static readonly Lock QueueGate = new();

    /// <summary>Pending writes, removable before execution.</summary>
    private static readonly LinkedList<FolderDialogHistoryCommit> Pending = [];

    /// <summary>Wakes the single ordered writer.</summary>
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

    /// <summary>Starts one background writer to preserve acceptance order across clients.</summary>
    static FolderDialogHistoryCommit()
    {
        var thread = new Thread(WorkLoop) { IsBackground = true, Name = "RPF Cocoa folder history" };
        thread.Start();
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
        if (_signalled || Pending.Count == 0)
        {
            return;
        }

        _signalled = true;
        _ = Ready.Release();
    }

    /// <summary>Processes accepted folders in queue order without holding the queue lock during I/O.</summary>
    private static void WorkLoop()
    {
        while (true)
        {
            Ready.Wait();
            FolderDialogHistoryCommit? work = null;
            lock (QueueGate)
            {
                _signalled = false;
                if (Pending.First is { } first)
                {
                    work = first.Value;
                    Pending.RemoveFirst();
                    work._node = null;
                }

                Signal();
            }

            work?.Run();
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

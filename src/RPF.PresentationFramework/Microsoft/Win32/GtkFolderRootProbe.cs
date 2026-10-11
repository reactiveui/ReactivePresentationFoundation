// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <summary>Discovers a usable folder tree root without blocking the owner thread.</summary>
internal sealed class GtkFolderRootProbe : IDisposable
{
    /// <summary>Protects result publication and disposal.</summary>
    private readonly Lock _gate = new();

    /// <summary>The filesystem operation, without any GTK state.</summary>
    private readonly Func<string, bool> _exists;

    /// <summary>The filesystem-aware path resolver.</summary>
    private readonly Func<string, Func<bool>, string?> _resolve;

    /// <summary>The cancellable pending operation, if any.</summary>
    private readonly ProbeExecutor.Ticket? _ticket;

    /// <summary>The normalized result, if the hint was usable.</summary>
    private string? _root;

    /// <summary>An unexpected failure to rethrow on the owner thread.</summary>
    private ExceptionDispatchInfo? _error;

    /// <summary>Whether a result is waiting to be consumed.</summary>
    private bool _ready;

    /// <summary>Whether owner-thread delivery has been stopped.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="GtkFolderRootProbe"/> class.</summary>
    /// <param name="root">The requested root hint.</param>
    /// <param name="exists">An optional filesystem operation for testing.</param>
    /// <param name="resolve">An optional path resolver for testing.</param>
    /// <param name="useCapturedDirectory">Whether to use the supplied startup directory.</param>
    /// <param name="capturedDirectory">The startup directory, if it was available.</param>
    internal GtkFolderRootProbe(string root, Func<string, bool>? exists = null, Func<string, Func<bool>, string?>? resolve = null, bool useCapturedDirectory = false, string? capturedDirectory = null)
    {
        _exists = exists ?? Directory.Exists;
        _resolve = resolve ?? ResolveRoot;
        try
        {
            root = FolderDialogNameSyntax.InitialName(root);
            GtkFileSystemPath.Validate(root);
            if (string.IsNullOrEmpty(root))
            {
                _ready = true;
                return;
            }

            // Preserve parent components for the filesystem check while capturing
            // relative roots before another caller can change the process directory.
            var path = Path.IsPathFullyQualified(root)
                ? root
                : Path.Combine(useCapturedDirectory ? capturedDirectory ?? throw new IOException("The startup directory is unavailable.") : Environment.CurrentDirectory, root);
            _ticket = ProbeExecutor.Enqueue(() => Read(path));
        }
        catch (IOException)
        {
            _ready = true;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _closed = true;
            _ready = false;
            _root = null;
            _error = null;
            _ = _ticket?.Cancel();
        }
    }

    /// <summary>Consumes one result on the owner thread without waiting for filesystem work.</summary>
    /// <param name="root">The normalized root, or null when the hint was unusable.</param>
    /// <returns>Whether the probe completed.</returns>
    internal bool TryTake(out string? root)
    {
        lock (_gate)
        {
            root = null;
            if (_closed || !_ready)
            {
                return false;
            }

            _ready = false;
            var error = _error;
            _error = null;
            root = _root;
            _root = null;
            error?.Throw();
            return true;
        }
    }

    /// <summary>Resolves a root while allowing disposal between native filesystem lookups.</summary>
    /// <param name="root">The absolute root path.</param>
    /// <param name="isClosed">Reports whether the probe has ended.</param>
    /// <returns>The resolved root, or null.</returns>
    private static string? ResolveRoot(string root, Func<bool> isClosed) => UnixFileSystemPath.ResolveEntryCancellable(root, null, isClosed);

    /// <summary>Resolves parent traversal before checking the resulting directory.</summary>
    /// <param name="folder">The captured root path.</param>
    private void Read(string folder)
    {
        lock (_gate)
        {
            if (_closed)
            {
                return;
            }
        }

        string? root = null;
        ExceptionDispatchInfo? error = null;
        try
        {
            string? resolved;
            try
            {
                resolved = _resolve(folder, IsClosed);
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
            {
                // Invalid optional hints remain unavailable, as with Directory.Exists.
                resolved = null;
            }

            if (resolved is not null && !IsClosed() && _exists(resolved))
            {
                root = resolved;
            }
        }
        catch (IOException)
        {
            // An unrepresentable or unavailable root remains an optional hint.
        }
        catch (Exception exception)
        {
            error = ExceptionDispatchInfo.Capture(exception);
        }

        lock (_gate)
        {
            if (!_closed)
            {
                _root = root;
                _error = error;
                _ready = true;
            }
        }
    }

    /// <summary>Checks whether the owner has discarded this probe.</summary>
    /// <returns>Whether further work should stop.</returns>
    private bool IsClosed()
    {
        lock (_gate)
        {
            return _closed;
        }
    }

    /// <summary>Runs root checks independently of snapshots and other filesystem operations.</summary>
    internal static class ProbeExecutor
    {
        /// <summary>The maximum number of simultaneously blocked root checks.</summary>
        private const int WorkerCount = 2;

        /// <summary>Protects the queue and wakeup state.</summary>
        private static readonly Lock Gate = new();

        /// <summary>Pending checks, removable when their owning dialog closes.</summary>
        private static readonly LinkedList<Ticket> Pending = [];

        /// <summary>Wakes a worker when pending work is available.</summary>
        private static readonly SemaphoreSlim Ready = new(0);

        /// <summary>Whether a wakeup has already been issued.</summary>
        private static bool _signalled;

        /// <summary>Starts a fixed number of background workers.</summary>
        static ProbeExecutor()
        {
            for (var index = 0; index < WorkerCount; index++)
            {
                var thread = new Thread(WorkLoop) { IsBackground = true, Name = "RPF GTK folder root probe" };
                thread.Start();
            }
        }

        /// <summary>Queues a root check.</summary>
        /// <param name="action">The check to run.</param>
        /// <returns>A ticket that can remove the check before it starts.</returns>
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

        /// <summary>Runs checks without holding the queue gate during filesystem work.</summary>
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

        /// <summary>A queued operation that can be cancelled before it starts.</summary>
        /// <param name="action">The operation to run.</param>
        internal sealed class Ticket(Action action)
        {
            /// <summary>Gets or sets the linked queue node while pending.</summary>
            internal LinkedListNode<Ticket>? Node { get; set; }

            /// <summary>Removes a pending operation without waiting for a running check.</summary>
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
}

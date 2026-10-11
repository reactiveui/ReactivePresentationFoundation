// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Provides deterministic control of the shared two-worker startup lane.</summary>
public sealed partial class GtkFileInitialSelectionProbeTests
{
    /// <summary>Holds one startup worker while the other drains the queue.</summary>
    private sealed class StartupLaneBlocker : IDisposable
    {
        /// <summary>Releases the occupied worker.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Signals entry to the worker operation.</summary>
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Signals completion of the worker operation.</summary>
        private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The queued operation.</summary>
        private readonly GtkFolderInitialDirectoryExecutor.Ticket _ticket;

        /// <summary>Whether disposal has completed.</summary>
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="StartupLaneBlocker"/> class.</summary>
        internal StartupLaneBlocker() => _ticket = GtkFolderInitialDirectoryExecutor.Enqueue(Block);

        /// <summary>Gets the signal that a worker is occupied.</summary>
        internal Task Started => _started.Task;

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _release.Set();
            if (!_ticket.Cancel() && !_finished.Task.Wait(Timeout))
            {
                return;
            }

            _release.Dispose();
        }

        /// <summary>Holds a worker until released.</summary>
        private void Block()
        {
            _started.SetResult();
            try
            {
                _release.Wait();
            }
            finally
            {
                _finished.SetResult();
            }
        }
    }
}

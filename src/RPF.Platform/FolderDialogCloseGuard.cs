// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Tracks nested dialog leases that reject native user-close requests.</summary>
internal sealed class FolderDialogCloseGuard
{
    /// <summary>The number of active modal intervals.</summary>
    private int _depth;

    /// <summary>Gets whether a native user-close request can proceed.</summary>
    internal bool AllowsUserClose => Volatile.Read(ref _depth) == 0;

    /// <summary>Begins a modal interval that suppresses native user-close requests.</summary>
    /// <returns>An idempotent lease.</returns>
    internal IDisposable Enter()
    {
        _ = Interlocked.Increment(ref _depth);
        return new Lease(this);
    }

    /// <summary>Releases one modal interval.</summary>
    private void Exit() => _ = Interlocked.Decrement(ref _depth);

    /// <summary>Releases a guard at most once.</summary>
    /// <param name="owner">The guarded window state.</param>
    private sealed class Lease(FolderDialogCloseGuard owner) : IDisposable
    {
        /// <summary>The remaining guard reference.</summary>
        private FolderDialogCloseGuard? _owner = owner;

        /// <inheritdoc />
        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.Exit();
    }
}

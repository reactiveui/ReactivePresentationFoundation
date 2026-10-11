// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Dispatch seam for lifecycle delivery; one awaited callback bounds queued work.</summary>
internal interface IMediaDispatcher
{
    /// <summary>Occurs when idle session ownership must be cancelled.</summary>
    event EventHandler ShutdownStarted;

    /// <summary>Gets whether owner shutdown has started.</summary>
    bool HasShutdownStarted { get; }

    /// <summary>Requires access from the creating dispatcher thread.</summary>
    void VerifyAccess();

    /// <summary>Awaits bounded owner dispatch; user-handler faults belong to the dispatcher.</summary>
    /// <param name="action">The owner-thread callback.</param>
    /// <param name="cancellationToken">Source lifetime cancellation.</param>
    /// <returns>Owner callback completion, cancelled when shutdown or source cancellation wins.</returns>
    ValueTask InvokeAsync(Action action, CancellationToken cancellationToken);
}

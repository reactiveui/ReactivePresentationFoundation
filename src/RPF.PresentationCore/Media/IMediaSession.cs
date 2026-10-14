// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>A single demux/decode/audio ownership boundary, with independent retained frame allocations.</summary>
public interface IMediaSession : IAsyncDisposable
{
    /// <summary>Gets immutable metadata. No decoding or device wait is permitted.</summary>
    MediaMetadata Metadata { get; }

    /// <summary>Gets the consistent state captured when asynchronous open succeeds.</summary>
    MediaSnapshot InitialSnapshot { get; }

    /// <summary>Tries to accept an owner-thread command without waiting for queue capacity.</summary>
    /// <param name="command">A stamped request.</param>
    /// <returns>The immediate acceptance result.</returns>
    MediaCommandResult TryCommand(MediaCommand command);

    /// <summary>Reads bounded ordered lifecycle records from one asynchronous consumer.</summary>
    /// <param name="cancellationToken">Cancellation of this consumer.</param>
    /// <returns>Records with current generation identity. Coalesce frames and replaceable state only; preserve lifecycle edges.</returns>
    IAsyncEnumerable<MediaEvent> ReadEventsAsync(CancellationToken cancellationToken);

    /// <summary>Acquires the newest due frame on the owner thread, without decoding or waiting.</summary>
    /// <returns>A scoped lease, or null when no frame is available.</returns>
    IMediaFrameLease? TryAcquireFrame();

    /// <summary>Interrupts open/read/seek/audio teardown from any thread, without blocking.</summary>
    void Cancel();
}

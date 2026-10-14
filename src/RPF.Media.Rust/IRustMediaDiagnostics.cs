// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Rust;

/// <summary>Optional provider-specific measurements with nonblocking counters and explicit asynchronous actor queries.</summary>
public interface IRustMediaDiagnostics
{
    /// <summary>Gets the most recent consistent native measurement snapshot, or null before opening.</summary>
    RustMediaStatistics? Statistics { get; }

    /// <summary>Requests one acknowledged native snapshot without cancelling this caller's wait.</summary>
    /// <returns>The actual acknowledged source state from the owning native-client actor.</returns>
    ValueTask<MediaSnapshot> GetSnapshotAsync();

    /// <summary>Requests one consistent acknowledged native snapshot on the owning native-client actor.</summary>
    /// <remarks>Concurrent callers share one pending query; no native handle is exposed or caller thread blocked.</remarks>
    /// <param name="cancellationToken">Cancellation of this caller's wait, without cancelling other query consumers.</param>
    /// <returns>The actual acknowledged source state, even while ordered lifecycle delivery is backpressured.</returns>
    ValueTask<MediaSnapshot> GetSnapshotAsync(CancellationToken cancellationToken);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>An optional decode/audio provider installed by desktop platform integration.</summary>
public interface IMediaProvider
{
    /// <summary>Probes and prerolls without blocking the owning dispatcher.</summary>
    /// <param name="request">Immutable source and initial settings.</param>
    /// <param name="cancellationToken">Installed before open/probe; must interrupt blocked IO.</param>
    /// <returns>A session with validated metadata; cancellation never publishes it.</returns>
    ValueTask<IMediaSession> OpenAsync(MediaOpenRequest request, CancellationToken cancellationToken);
}

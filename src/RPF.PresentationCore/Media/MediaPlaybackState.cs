// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Actual provider lifecycle state.</summary>
public enum MediaPlaybackState
{
    /// <summary>No source is open.</summary>
    Closed,

    /// <summary>The source is being probed or prerolled.</summary>
    Opening,

    /// <summary>The source is ready but not advancing.</summary>
    Paused,

    /// <summary>The source is advancing.</summary>
    Playing,

    /// <summary>The source has stopped at its beginning.</summary>
    Stopped,

    /// <summary>All decoders, audio and video have drained.</summary>
    Ended,

    /// <summary>The current source failed.</summary>
    Failed,
}

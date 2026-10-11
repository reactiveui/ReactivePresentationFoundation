// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Requested independent-mode transport; actual state is acknowledged separately.</summary>
public enum MediaTransport
{
    /// <summary>Preroll without advancing time.</summary>
    Pause,

    /// <summary>Advance playback.</summary>
    Play,

    /// <summary>Return to the beginning without advancing.</summary>
    Stop,
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Command carried by the bounded provider queue.</summary>
public enum MediaCommandKind
{
    /// <summary>Update desired transport.</summary>
    Transport,

    /// <summary>Seek and establish a new acknowledged traversal.</summary>
    Seek,

    /// <summary>Update gain settings.</summary>
    Mix,

    /// <summary>Update rate.</summary>
    Rate,

    /// <summary>Update paused-frame publication.</summary>
    Scrubbing,
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Ordered provider notification kinds. Frame availability is coalesced.</summary>
public enum MediaEventKind
{
    /// <summary>A consistent state snapshot changed.</summary>
    State,

    /// <summary>The current due frame changed; acquire the latest on the owner thread.</summary>
    FrameAvailable,

    /// <summary>All output has drained for this traversal.</summary>
    Ended,

    /// <summary>A terminal generation failure occurred.</summary>
    Failed,

    /// <summary>The media carries a command that is due at the current position; the event holds its type and parameter.</summary>
    ScriptCommand,
}

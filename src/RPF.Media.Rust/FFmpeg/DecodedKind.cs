// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>The kinds of result a decoding step can produce.</summary>
internal enum DecodedKind
{
    /// <summary>Nothing is ready; call again.</summary>
    NeedInput,

    /// <summary>The stream ended.</summary>
    End,

    /// <summary>Blocking work was cancelled.</summary>
    Interrupted,

    /// <summary>A video picture is ready.</summary>
    Video,

    /// <summary>Audio samples are ready.</summary>
    Audio,

    /// <summary>A late video frame was dropped or held.</summary>
    DroppedVideo,
}

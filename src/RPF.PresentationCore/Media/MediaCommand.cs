// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>A generation/serial stamped request; only fields selected by Kind are significant.</summary>
/// <param name="SourceGeneration">The source identity.</param>
/// <param name="Serial">Monotonic request serial.</param>
/// <param name="Kind">The selected operation.</param>
/// <param name="Transport">Desired transport.</param>
/// <param name="Position">Seek target.</param>
/// <param name="Mix">Gain settings.</param>
/// <param name="SpeedRatio">Playback rate.</param>
/// <param name="ScrubbingEnabled">Paused-frame publication policy.</param>
public readonly record struct MediaCommand(
    ulong SourceGeneration,
    ulong Serial,
    MediaCommandKind Kind,
    MediaTransport Transport,
    TimeSpan Position,
    MediaMix Mix,
    double SpeedRatio,
    bool ScrubbingEnabled);

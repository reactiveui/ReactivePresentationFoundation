// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>What a source contains.</summary>
/// <param name="Width">The video width in pixels; zero without video.</param>
/// <param name="Height">The video height in pixels; zero without video.</param>
/// <param name="Aspect">The display aspect ratio.</param>
/// <param name="Duration">The duration in ticks, or null when unknown.</param>
/// <param name="HasAudio">Whether an audio stream will be played.</param>
/// <param name="HasVideo">Whether a video stream will be shown.</param>
/// <param name="Seekable">Whether the source can seek.</param>
internal sealed record MediaMetadata(int Width, int Height, double Aspect, long? Duration, bool HasAudio, bool HasVideo, bool Seekable);

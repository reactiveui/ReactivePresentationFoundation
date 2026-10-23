// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>A decoded video frame as tightly packed RGBA pixels in pinned memory.</summary>
/// <param name="Pixels">The pinned RGBA bytes.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Pts">The presentation time in ticks.</param>
/// <param name="Duration">The display duration in ticks.</param>
/// <param name="DiscardedLate">Whether an earlier held late frame was discarded for this one.</param>
/// <param name="LatePreview">Whether this frame is a preview shown while decoding lags.</param>
internal sealed record VideoPicture(byte[] Pixels, int Width, int Height, long Pts, long Duration, bool DiscardedLate, bool LatePreview);

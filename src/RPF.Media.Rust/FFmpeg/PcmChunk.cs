// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>Interleaved 32-bit float audio samples at the output device's rate and channel count.</summary>
/// <param name="Samples">The interleaved samples.</param>
/// <param name="Pts">The presentation time of the first frame in ticks.</param>
/// <param name="Rate">The sample rate.</param>
/// <param name="Channels">The channel count.</param>
internal sealed record PcmChunk(float[] Samples, long Pts, int Rate, int Channels)
{
    /// <summary>Gets the presentation time after leading frames were trimmed.</summary>
    internal long Start { get; init; } = Pts;

    /// <summary>Gets the index of the first sample that has not been trimmed.</summary>
    internal int Offset { get; init; }

    /// <summary>Gets the number of samples left after trimming.</summary>
    internal int Remaining => Samples.Length - Offset;

    /// <summary>Removes leading frames.</summary>
    /// <param name="frames">The number of frames to drop.</param>
    /// <returns>The chunk without those frames.</returns>
    internal PcmChunk Trim(int frames)
    {
        var samples = Math.Min(frames * Channels, Remaining);
        return this with { Offset = Offset + samples, Start = Start + ((samples / Channels) * MediaTicks.PerSecond / Rate) };
    }
}

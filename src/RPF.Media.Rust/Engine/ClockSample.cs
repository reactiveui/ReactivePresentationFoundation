// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Media.Rust.Audio;
using RPF.Media.Rust.FFmpeg;

namespace RPF.Media.Rust.Engine;

/// <summary>A detached snapshot of the playback clock that decoding can consult without touching the worker.</summary>
internal sealed class ClockSample
{
    /// <summary>The position when the clock is stopped, or null while it runs.</summary>
    private readonly long? _fixed;

    /// <summary>The position at the wall-clock anchor.</summary>
    private readonly long _anchorPosition;

    /// <summary>The wall-clock timestamp of the anchor.</summary>
    private readonly long _anchorTimestamp;

    /// <summary>The playback rate.</summary>
    private readonly double _rate;

    /// <summary>The audio ring and the position of its first sample, or null when the wall clock drives playback.</summary>
    private readonly (AudioRing Ring, long Anchor)? _audio;

    /// <summary>Initializes a new instance of the <see cref="ClockSample"/> class.</summary>
    /// <param name="fixedPosition">The stopped position, or null.</param>
    /// <param name="anchorPosition">The position at the anchor.</param>
    /// <param name="anchorTimestamp">The anchor's <see cref="System.Diagnostics.Stopwatch"/> timestamp.</param>
    /// <param name="rate">The playback rate.</param>
    /// <param name="audio">The audio clock source, or null.</param>
    internal ClockSample(long? fixedPosition, long anchorPosition, long anchorTimestamp, double rate, (AudioRing Ring, long Anchor)? audio)
    {
        _fixed = fixedPosition;
        _anchorPosition = anchorPosition;
        _anchorTimestamp = anchorTimestamp;
        _rate = rate;
        _audio = audio;
    }

    /// <summary>Gets the current playback position in ticks.</summary>
    /// <returns>The position.</returns>
    internal long Position()
    {
        if (_fixed is { } stopped)
        {
            return stopped;
        }

        if (_audio is { } audio)
        {
            var samples = Math.Max(audio.Ring.Consumed - audio.Ring.Latency, 0);
            return audio.Anchor + (samples * MediaTicks.PerSecond / audio.Ring.Rate);
        }

        return _anchorPosition + (long)(System.Diagnostics.Stopwatch.GetElapsedTime(_anchorTimestamp).TotalSeconds * MediaTicks.PerSecond * _rate);
    }
}

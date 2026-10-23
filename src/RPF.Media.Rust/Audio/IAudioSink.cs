// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio;

/// <summary>A blocking audio device that plays interleaved 32-bit float samples.</summary>
internal interface IAudioSink : IDisposable
{
    /// <summary>Gets the sample rate the device plays at.</summary>
    int Rate { get; }

    /// <summary>Gets the channel count the device plays.</summary>
    int Channels { get; }

    /// <summary>Gets the delay between handing samples over and hearing them, in seconds.</summary>
    double LatencySeconds { get; }

    /// <summary>Plays samples, blocking until the device has accepted them.</summary>
    /// <param name="interleaved">The interleaved samples.</param>
    void Write(ReadOnlySpan<float> interleaved);

    /// <summary>Discards audio the device has queued but not yet played.</summary>
    void Flush();
}

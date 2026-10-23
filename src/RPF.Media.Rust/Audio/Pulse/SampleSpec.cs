// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio.Pulse;

/// <summary>The sample format of a PulseAudio stream (pa_sample_spec).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct SampleSpec
{
    /// <summary>Gets or sets the sample format (PA_SAMPLE_FLOAT32LE is 5).</summary>
    internal int Format { get; set; }

    /// <summary>Gets or sets the sample rate.</summary>
    internal uint Rate { get; set; }

    /// <summary>Gets or sets the channel count.</summary>
    internal byte Channels { get; set; }
}

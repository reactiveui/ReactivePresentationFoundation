// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio.WinMm;

/// <summary>A waveform audio format (WAVEFORMATEX), which Windows packs on one-byte boundaries.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal record struct WaveFormat
{
    /// <summary>Gets or sets the format tag (WAVE_FORMAT_IEEE_FLOAT is 3).</summary>
    internal ushort FormatTag { get; set; }

    /// <summary>Gets or sets the channel count.</summary>
    internal ushort Channels { get; set; }

    /// <summary>Gets or sets the sample rate.</summary>
    internal uint SamplesPerSecond { get; set; }

    /// <summary>Gets or sets the average bytes per second.</summary>
    internal uint AverageBytesPerSecond { get; set; }

    /// <summary>Gets or sets the bytes per frame.</summary>
    internal ushort BlockAlign { get; set; }

    /// <summary>Gets or sets the bits per sample.</summary>
    internal ushort BitsPerSample { get; set; }

    /// <summary>Gets or sets the size of extra format bytes.</summary>
    internal ushort ExtraBytes { get; set; }
}

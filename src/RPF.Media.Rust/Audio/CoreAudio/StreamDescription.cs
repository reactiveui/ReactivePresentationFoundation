// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio.CoreAudio;

/// <summary>The format of an audio stream (AudioStreamBasicDescription).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct StreamDescription
{
    /// <summary>Gets or sets the sample rate.</summary>
    internal double SampleRate { get; set; }

    /// <summary>Gets or sets the format identifier (the four characters 'lpcm').</summary>
    internal uint FormatId { get; set; }

    /// <summary>Gets or sets the format flags.</summary>
    internal uint FormatFlags { get; set; }

    /// <summary>Gets or sets the bytes per packet.</summary>
    internal uint BytesPerPacket { get; set; }

    /// <summary>Gets or sets the frames per packet.</summary>
    internal uint FramesPerPacket { get; set; }

    /// <summary>Gets or sets the bytes per frame.</summary>
    internal uint BytesPerFrame { get; set; }

    /// <summary>Gets or sets the channels per frame.</summary>
    internal uint ChannelsPerFrame { get; set; }

    /// <summary>Gets or sets the bits per channel.</summary>
    internal uint BitsPerChannel { get; set; }

    /// <summary>Gets or sets the reserved field.</summary>
    internal uint Reserved { get; set; }
}

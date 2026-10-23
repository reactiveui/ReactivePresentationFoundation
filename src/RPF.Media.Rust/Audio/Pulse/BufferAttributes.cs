// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Audio.Pulse;

/// <summary>The buffering attributes of a PulseAudio stream (pa_buffer_attr); all-ones means server default.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct BufferAttributes
{
    /// <summary>Gets or sets the maximum buffer length in bytes.</summary>
    internal uint MaximumLength { get; set; }

    /// <summary>Gets or sets the target buffer length in bytes.</summary>
    internal uint TargetLength { get; set; }

    /// <summary>Gets or sets the bytes buffered before playback starts.</summary>
    internal uint PreBuffer { get; set; }

    /// <summary>Gets or sets the minimum request size in bytes.</summary>
    internal uint MinimumRequest { get; set; }

    /// <summary>Gets or sets the fragment size for recording.</summary>
    internal uint FragmentSize { get; set; }
}

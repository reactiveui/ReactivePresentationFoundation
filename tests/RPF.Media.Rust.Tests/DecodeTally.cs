// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media.Rust.FFmpeg;

namespace RPF.Media.Rust.Tests;

/// <summary>Counts what a decoder produced while it is read to the end.</summary>
internal sealed class DecodeTally
{
    /// <summary>The bytes of one RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The most items read before giving up.</summary>
    private const int ReadLimit = 5000;

    /// <summary>The presentation time of the last picture seen.</summary>
    private long _lastPts = -1;

    /// <summary>Gets the pictures seen.</summary>
    internal int Frames { get; private set; }

    /// <summary>Gets the audio frames seen, counted per channel.</summary>
    internal long AudioFrames { get; private set; }

    /// <summary>Gets a value indicating whether picture times only ever increased.</summary>
    internal bool Ordered { get; private set; } = true;

    /// <summary>Gets a value indicating whether a picture had non-black pixels in its first row.</summary>
    internal bool Painted { get; private set; }

    /// <summary>Gets a value indicating whether the end marker arrived.</summary>
    internal bool Ended { get; private set; }

    /// <summary>Reads a decoder until the end marker or the read limit.</summary>
    /// <param name="decoder">The decoder.</param>
    /// <returns>What was seen.</returns>
    internal static DecodeTally ReadToEnd(MediaDecoder decoder)
    {
        DecodeTally tally = new();
        for (var i = 0; i < ReadLimit && !tally.Ended; i++)
        {
            tally.Record(decoder.Next(static () => null));
        }

        return tally;
    }

    /// <summary>Counts one decoded item.</summary>
    /// <param name="item">The item.</param>
    internal void Record(DecodedItem item) => _ = item.Kind switch
    {
        DecodedKind.Video => RecordVideo(item.Video!),
        DecodedKind.Audio => RecordAudio(item.Audio!),
        DecodedKind.End => Ended = true,
        _ => false,
    };

    /// <summary>Counts a picture.</summary>
    /// <param name="video">The picture.</param>
    /// <returns>Always true.</returns>
    private bool RecordVideo(VideoPicture video)
    {
        Frames++;
        Ordered &= video.Pts > _lastPts;
        _lastPts = video.Pts;
        Painted |= video.Pixels.AsSpan(0, video.Width * BytesPerPixel).ContainsAnyExcept((byte)0);
        return true;
    }

    /// <summary>Counts audio samples.</summary>
    /// <param name="audio">The samples.</param>
    /// <returns>Always true.</returns>
    private bool RecordAudio(PcmChunk audio)
    {
        AudioFrames += audio.Remaining / audio.Channels;
        return true;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Media;

/// <summary>Natural immutable stream metadata published before the opened event.</summary>
/// <param name="Duration">Finite, unknown, or unbounded duration, independent of rate.</param>
/// <param name="VideoWidth">Display width after the negotiated rotation/aspect policy.</param>
/// <param name="VideoHeight">Display height after the negotiated rotation/aspect policy.</param>
/// <param name="HasAudio">Whether a usable audio stream was selected.</param>
/// <param name="HasVideo">Whether a usable video stream was selected.</param>
/// <param name="CanPause">Whether pausing is supported.</param>
/// <param name="CanSeek">Whether seeking is supported.</param>
public sealed record MediaMetadata(Duration Duration, int VideoWidth, int VideoHeight, bool HasAudio, bool HasVideo, bool CanPause, bool CanSeek)
{
    /// <summary>Gets metadata for a closed source.</summary>
    public static MediaMetadata Empty { get; } = new(Duration.Automatic, 0, 0, false, false, false, false);

    /// <summary>Validates metadata before public publication.</summary>
    public void Validate()
    {
        var validVideo = HasVideo ? VideoWidth > 0 && VideoHeight > 0 : VideoWidth == 0 && VideoHeight == 0;
        if ((HasAudio || HasVideo) && validVideo)
        {
            return;
        }

        throw new InvalidDataException("The provider returned inconsistent selected-stream metadata.");
    }
}

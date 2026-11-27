// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Numeric identities of the independently specified version-one native media protocol.</summary>
internal static class NativeProtocol
{
    /// <summary>The StateClosed native protocol identity.</summary>
    internal const uint StateClosed = 0;

    /// <summary>The StateOpening native protocol identity.</summary>
    internal const uint StateOpening = 1;

    /// <summary>The StateReady native protocol identity.</summary>
    internal const uint StateReady = 2;

    /// <summary>The StatePlaying native protocol identity.</summary>
    internal const uint StatePlaying = 3;

    /// <summary>The StatePaused native protocol identity.</summary>
    internal const uint StatePaused = 4;

    /// <summary>The StateStopped native protocol identity.</summary>
    internal const uint StateStopped = 5;

    /// <summary>The StateEnded native protocol identity.</summary>
    internal const uint StateEnded = 6;

    /// <summary>The StateFailed native protocol identity.</summary>
    internal const uint StateFailed = 7;

    /// <summary>The CommandPlay native protocol identity.</summary>
    internal const uint CommandPlay = 1;

    /// <summary>The CommandPause native protocol identity.</summary>
    internal const uint CommandPause = 2;

    /// <summary>The CommandStop native protocol identity.</summary>
    internal const uint CommandStop = 3;

    /// <summary>The CommandSeek native protocol identity.</summary>
    internal const uint CommandSeek = 4;

    /// <summary>The CommandRate native protocol identity.</summary>
    internal const uint CommandRate = 5;

    /// <summary>The CommandMix native protocol identity.</summary>
    internal const uint CommandMix = 6;

    /// <summary>The CommandScrub native protocol identity.</summary>
    internal const uint CommandScrub = 7;

    /// <summary>The EventOpened native protocol identity.</summary>
    internal const uint EventOpened = 1;

    /// <summary>The EventEnd native protocol identity.</summary>
    internal const uint EventEnd = 2;

    /// <summary>The EventError native protocol identity.</summary>
    internal const uint EventError = 3;

    /// <summary>The EventSeeked native protocol identity.</summary>
    internal const uint EventSeeked = 4;

    /// <summary>The EventClosed native protocol identity.</summary>
    internal const uint EventClosed = 5;

    /// <summary>The VideoFlag native protocol identity.</summary>
    internal const uint VideoFlag = 1;

    /// <summary>The AudioFlag native protocol identity.</summary>
    internal const uint AudioFlag = 2;

    /// <summary>The CanSeekFlag native protocol identity.</summary>
    internal const uint CanSeekFlag = 4;

    /// <summary>The CanPauseFlag native protocol identity.</summary>
    internal const uint CanPauseFlag = 8;

    /// <summary>The AudioDeviceFlag native protocol identity.</summary>
    internal const uint AudioDeviceFlag = 16;

    /// <summary>The EstimatedAudioClockFlag native protocol identity.</summary>
    internal const uint EstimatedAudioClockFlag = 32;

    /// <summary>Set while a network source waits for data and playback may stall.</summary>
    internal const uint BufferingFlag = 64;

    /// <summary>Set when the download progress field of the state packet holds a value.</summary>
    internal const uint DownloadKnownFlag = 128;

    /// <summary>The flags a network source owns inside the state packet.</summary>
    internal const uint NetworkFlagMask = BufferingFlag | DownloadKnownFlag;

    /// <summary>The largest value of the download progress field, which stands for a completed download.</summary>
    internal const uint DownloadComplete = 1_000_000;

    /// <summary>The StateFlagMask native protocol identity.</summary>
    internal const uint StateFlagMask = 255;

    /// <summary>The PixelRgba8888 native protocol identity.</summary>
    internal const uint PixelRgba8888 = 1;

    /// <summary>The SdrColorFlag native protocol identity.</summary>
    internal const uint SdrColorFlag = 1;

    /// <summary>The LatePreviewColorFlag native protocol identity.</summary>
    internal const uint LatePreviewColorFlag = 2;

    /// <summary>The ColorFlagMask native protocol identity.</summary>
    internal const uint ColorFlagMask = 3;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>The media timeline unit: 100-nanosecond ticks, the same unit as <see cref="TimeSpan"/>.</summary>
internal static class MediaTicks
{
    /// <summary>The ticks in one second.</summary>
    internal const long PerSecond = 10_000_000;

    /// <summary>The ticks in one FFmpeg microsecond timestamp unit (AV_TIME_BASE).</summary>
    internal const long PerMicrosecond = 10;

    /// <summary>The ticks in one tenth of a second.</summary>
    internal const long PerTenthSecond = PerSecond / 10;

    /// <summary>The ticks in one thirtieth of a second, the duration assumed for frames of unknown length.</summary>
    internal const long DefaultFrameDuration = PerSecond / 30;
}

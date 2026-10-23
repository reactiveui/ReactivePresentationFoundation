// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.FFmpeg;

/// <summary>What one decoding step produced.</summary>
internal sealed class DecodedItem
{
    /// <summary>Initializes a new instance of the <see cref="DecodedItem"/> class.</summary>
    /// <param name="kind">The kind of result.</param>
    private DecodedItem(DecodedKind kind) => Kind = kind;

    /// <summary>Gets the result that means more input is needed.</summary>
    internal static DecodedItem NeedInput { get; } = new(DecodedKind.NeedInput);

    /// <summary>Gets the result that means the stream ended.</summary>
    internal static DecodedItem End { get; } = new(DecodedKind.End);

    /// <summary>Gets the result that means work was cancelled.</summary>
    internal static DecodedItem Interrupted { get; } = new(DecodedKind.Interrupted);

    /// <summary>Gets the kind of result.</summary>
    internal DecodedKind Kind { get; }

    /// <summary>Gets the decoded picture for <see cref="DecodedKind.Video"/>.</summary>
    internal VideoPicture? Video { get; private init; }

    /// <summary>Gets the decoded samples for <see cref="DecodedKind.Audio"/>.</summary>
    internal PcmChunk? Audio { get; private init; }

    /// <summary>Gets the presentation time of a dropped frame.</summary>
    internal long DroppedPts { get; private init; }

    /// <summary>Gets the duration of a dropped frame.</summary>
    internal long DroppedDuration { get; private init; }

    /// <summary>Gets a value indicating whether the dropped frame replaced an earlier held one.</summary>
    internal bool Replaced { get; private init; }

    /// <summary>Wraps a decoded picture.</summary>
    /// <param name="picture">The picture.</param>
    /// <returns>The result.</returns>
    internal static DecodedItem FromVideo(VideoPicture picture) => new(DecodedKind.Video) { Video = picture };

    /// <summary>Wraps decoded samples.</summary>
    /// <param name="chunk">The samples.</param>
    /// <returns>The result.</returns>
    internal static DecodedItem FromAudio(PcmChunk chunk) => new(DecodedKind.Audio) { Audio = chunk };

    /// <summary>Describes a frame that arrived too late and was held or dropped.</summary>
    /// <param name="pts">The presentation time.</param>
    /// <param name="duration">The duration.</param>
    /// <param name="replaced">Whether it replaced an earlier held frame.</param>
    /// <returns>The result.</returns>
    internal static DecodedItem FromDropped(long pts, long duration, bool replaced) =>
        new(DecodedKind.DroppedVideo) { DroppedPts = pts, DroppedDuration = duration, Replaced = replaced };
}

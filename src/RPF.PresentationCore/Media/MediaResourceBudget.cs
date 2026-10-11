// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>A bounded independent-media provider configuration.</summary>
/// <param name="VideoBytes">Maximum retained converted video bytes, including outstanding leases.</param>
/// <param name="AudioBuffer">Maximum decoded audio horizon.</param>
/// <param name="ControlCapacity">Maximum queued nonreplaceable commands.</param>
/// <param name="EventCapacity">Maximum ordered lifecycle events; saturation must fail explicitly.</param>
public sealed record MediaResourceBudget(long VideoBytes, TimeSpan AudioBuffer, int ControlCapacity, int EventCapacity)
{
    /// <summary>The initial converted-video byte limit.</summary>
    private const long DefaultVideoBytes = 100_000_000;

    /// <summary>The initial decoded-audio horizon in milliseconds.</summary>
    private const int DefaultAudioMilliseconds = 250;

    /// <summary>The initial command capacity.</summary>
    private const int DefaultControlCapacity = 32;

    /// <summary>The initial ordered-event capacity.</summary>
    private const int DefaultEventCapacity = 64;

    /// <summary>Gets conservative initial limits, including three 4K RGBA frames.</summary>
    public static MediaResourceBudget Default { get; } = new(DefaultVideoBytes, TimeSpan.FromMilliseconds(DefaultAudioMilliseconds), DefaultControlCapacity, DefaultEventCapacity);

    /// <summary>Rejects impossible or unbounded configurations.</summary>
    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(VideoBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(AudioBuffer.Ticks);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ControlCapacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(EventCapacity);
    }
}

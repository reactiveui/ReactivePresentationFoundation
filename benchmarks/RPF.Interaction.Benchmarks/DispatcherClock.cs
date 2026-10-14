// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Interaction.Benchmarks;

/// <summary>Provides virtual monotonic time for real dispatcher and timer operations.</summary>
internal sealed class DispatcherClock : TimeProvider
{
    /// <summary>Stores elapsed virtual ticks.</summary>
    private long _ticks;

    /// <inheritdoc/>
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <inheritdoc/>
    public override long GetTimestamp() => _ticks;

    /// <summary>Advances monotonic time without waiting for real time.</summary>
    /// <param name="ticks">The elapsed TimeSpan ticks.</param>
    internal void Advance(long ticks) => _ticks += ticks;
}

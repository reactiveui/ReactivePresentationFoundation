// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>A clock whose time changes only when a test advances it, so fades are deterministic.</summary>
internal sealed class SplashScreenParityClock : TimeProvider
{
    /// <summary>The instant at which every clock starts.</summary>
    private static readonly DateTimeOffset Start = new(2026, 10, 30, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The current simulated instant.</summary>
    private DateTimeOffset _now = Start;

    /// <inheritdoc/>
    public override DateTimeOffset GetUtcNow() => _now;

    /// <summary>Moves the simulated time forward.</summary>
    /// <param name="duration">The amount of time to add.</param>
    internal void Advance(TimeSpan duration) => _now += duration;
}

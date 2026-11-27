// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Linux.Tests;

/// <summary>A clock that shows the time it was given until a test moves it on.</summary>
/// <param name="start">The time the clock starts at.</param>
internal sealed class FixedTimeProvider(DateTimeOffset start) : TimeProvider
{
    /// <summary>The time the clock shows.</summary>
    private DateTimeOffset _now = start;

    /// <inheritdoc/>
    public override DateTimeOffset GetUtcNow() => _now;

    /// <summary>Moves the clock on.</summary>
    /// <param name="span">How far to move it.</param>
    internal void Advance(TimeSpan span) => _now += span;
}

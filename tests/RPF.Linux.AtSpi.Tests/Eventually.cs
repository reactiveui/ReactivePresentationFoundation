// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Linux.AtSpi.Tests;

/// <summary>Waits for something another thread or process does, without sleeping blind.</summary>
internal static class Eventually
{
    /// <summary>How often the wait checks its condition, in milliseconds.</summary>
    private const int PollMilliseconds = 25;

    /// <summary>How long the wait gives up after, in seconds.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Waits until a condition holds, up to a deadline.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns>A task that finishes when the condition holds.</returns>
    internal static async Task HoldsAsync(Func<bool> condition)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(PollMilliseconds));
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        while (!condition())
        {
            _ = await timer.WaitForNextTickAsync(cancellation.Token);
        }
    }
}

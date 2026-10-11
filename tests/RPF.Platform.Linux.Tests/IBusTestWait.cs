// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace RPF.Platform.Linux.Tests;

/// <summary>Polls a condition for the IBus checks.</summary>
internal static class IBusTestWait
{
    /// <summary>The time between two looks at the condition, in milliseconds.</summary>
    private const int PollMilliseconds = 5;

    /// <summary>The bound of every wait, in seconds.</summary>
    private const int DeadlineSeconds = 10;

    /// <summary>Gets the bound of every wait.</summary>
    internal static TimeSpan Deadline { get; } = TimeSpan.FromSeconds(DeadlineSeconds);

    /// <summary>Waits until a condition holds or <see cref="Deadline"/> passed.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns>Whether the condition holds.</returns>
    internal static async Task<bool> UntilAsync(Func<bool> condition)
    {
        using PeriodicTimer timer = new(TimeSpan.FromMilliseconds(PollMilliseconds));
        var started = Stopwatch.GetTimestamp();
        while (!condition())
        {
            if (Stopwatch.GetElapsedTime(started) > Deadline)
            {
                return false;
            }

            _ = await timer.WaitForNextTickAsync();
        }

        return true;
    }
}

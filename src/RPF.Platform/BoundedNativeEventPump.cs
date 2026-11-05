// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Yields to the dispatcher even when native events keep arriving.</summary>
internal static class BoundedNativeEventPump
{
    /// <summary>Processes at most the specified number of available events.</summary>
    /// <param name="processOne">Processes one event and returns false when the queue is empty.</param>
    /// <param name="limit">The maximum number of events in this pass.</param>
    internal static void Drain(Func<bool> processOne, int limit)
    {
        for (var count = 0; count < limit; count++)
        {
            if (!processOne())
            {
                break;
            }
        }
    }
}

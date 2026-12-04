// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/EventMap.cs.

namespace RPF.Platform.Windows;

/// <summary>Counts the events that UI Automation clients asked for through <c>IRawElementProviderAdviseEvents</c>.</summary>
internal sealed class UiaAdvisedEvents
{
    /// <summary>Serializes the changes.</summary>
    private readonly Lock _gate = new();

    /// <summary>The number of clients that listen, by event identifier.</summary>
    private readonly Dictionary<int, int> _counts = [];

    /// <summary>Records that a client listens for an event.</summary>
    /// <param name="eventId">The event identifier.</param>
    internal void Add(int eventId)
    {
        lock (_gate)
        {
            _counts[eventId] = _counts.GetValueOrDefault(eventId) + 1;
        }
    }

    /// <summary>Records that a client stopped listening for an event.</summary>
    /// <param name="eventId">The event identifier.</param>
    internal void Remove(int eventId)
    {
        lock (_gate)
        {
            if (!_counts.TryGetValue(eventId, out var count))
            {
                return;
            }

            if (count <= 1)
            {
                _ = _counts.Remove(eventId);
                return;
            }

            _counts[eventId] = count - 1;
        }
    }

    /// <summary>Tells whether a client listens for an event.</summary>
    /// <param name="eventId">The event identifier.</param>
    /// <returns><see langword="true"/> when at least one client listens.</returns>
    internal bool IsAdvised(int eventId)
    {
        lock (_gate)
        {
            return _counts.ContainsKey(eventId);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Provides optional owner-thread popup adoption and engine closure state.</summary>
public interface IBrowserPopupBackend
{
    /// <summary>Gets or sets whether subsequent native new-window requests are accepted; the default is false.</summary>
    bool AllowNewWindows { get; set; }

    /// <summary>Gets whether engine-requested closure has been observed by Pump.</summary>
    bool IsClosed { get; }

    /// <summary>Gets the current closure state followed by owner-thread changes.</summary>
    IObservable<bool> ClosedStates { get; }

    /// <summary>Transfers an accepted child view without navigating or replacing its document.</summary>
    /// <param name="width">The physical viewport width accepted by the backend.</param>
    /// <param name="height">The physical viewport height accepted by the backend.</param>
    /// <param name="child">Receives the independently owned backend, which the caller must dispose on this thread.</param>
    /// <returns>True when a child is transferred; false when none is pending.</returns>
    bool TryTakePopup(int width, int height, [NotNullWhen(true)] out IBrowserBackend? child);
}

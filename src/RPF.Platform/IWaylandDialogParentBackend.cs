// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optionally exports a backend window to another Wayland connection.</summary>
internal interface IWaylandDialogParentBackend
{
    /// <summary>Starts exporting the identified top-level window.</summary>
    /// <param name="identity">The backend window identity.</param>
    /// <param name="handleReady">Receives the raw compositor handle.</param>
    /// <returns>The export lease, or null when unavailable.</returns>
    IDisposable? TryExportDialogParent(ulong identity, Action<string> handleReady);
}

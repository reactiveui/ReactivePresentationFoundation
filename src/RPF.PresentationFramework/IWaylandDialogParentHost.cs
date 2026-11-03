// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Optionally exports a Wayland window for parenting a native dialog.</summary>
/// <remarks>The returned lease must remain alive while the dialog uses the exported parent.</remarks>
public interface IWaylandDialogParentHost : IWindowHost
{
    /// <summary>Starts exporting the window without blocking for the compositor's response.</summary>
    /// <param name="handleReady">Receives the compositor's raw exported handle on the host thread.</param>
    /// <returns>A lease for the export, or null if the host cannot export its window.</returns>
    IDisposable? TryExportDialogParent(Action<string> handleReady);
}

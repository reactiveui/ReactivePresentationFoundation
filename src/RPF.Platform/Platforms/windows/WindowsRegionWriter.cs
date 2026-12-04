// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (_SetRoundingRegion, _ClearRoundingRegion).
namespace RPF.Platform.Windows;

/// <summary>Builds the region of a window from planned pieces and hands it to the window, freeing every region the window does not take.</summary>
/// <param name="api">The region calls.</param>
internal sealed class WindowsRegionWriter(IWindowsRegionApi api)
{
    /// <summary>Gets the writer that calls the system of this machine.</summary>
    internal static WindowsRegionWriter Shared { get; } = new(Win32RegionApi.Instance);

    /// <summary>Gives a window the union of the pieces as its region.</summary>
    /// <param name="window">The window.</param>
    /// <param name="pieces">The pieces; there must be at least one.</param>
    /// <param name="redraw">Whether the window is redrawn.</param>
    /// <returns>Whether the window has the region now.</returns>
    internal bool Apply(nint window, ReadOnlySpan<WindowRegionPiece> pieces, bool redraw)
    {
        if (pieces.IsEmpty)
        {
            return false;
        }

        var region = Create(pieces[0]);
        if (region == 0)
        {
            return false;
        }

        for (var index = 1; index < pieces.Length; index++)
        {
            if (!Add(region, pieces[index]))
            {
                api.DeleteRegion(region);
                return false;
            }
        }

        if (api.SetWindowRegion(window, region, redraw))
        {
            return true;
        }

        // The window did not take the region, so it is still ours to free.
        api.DeleteRegion(region);
        return false;
    }

    /// <summary>Removes the region of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="redraw">Whether the window is redrawn.</param>
    /// <returns>Whether the window has no region now.</returns>
    internal bool Clear(nint window, bool redraw) => api.SetWindowRegion(window, 0, redraw);

    /// <summary>Creates the region of one piece.</summary>
    /// <param name="piece">The piece.</param>
    /// <returns>The region, or zero on failure.</returns>
    private nint Create(WindowRegionPiece piece) => piece.Radius == 0 ? api.CreateRectRegion(piece) : api.CreateRoundRectRegion(piece);

    /// <summary>Adds the region of a piece to a region and frees the temporary region.</summary>
    /// <param name="region">The region that grows.</param>
    /// <param name="piece">The piece to add.</param>
    /// <returns>Whether the piece was added.</returns>
    private bool Add(nint region, WindowRegionPiece piece)
    {
        var part = Create(piece);
        if (part == 0)
        {
            return false;
        }

        var added = api.Union(region, part);
        api.DeleteRegion(part);
        return added;
    }
}

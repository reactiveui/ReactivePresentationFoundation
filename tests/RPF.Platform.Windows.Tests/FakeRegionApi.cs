// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Tests;

/// <summary>Region calls that hand out numbered regions, remember which are still alive and fail on request.</summary>
internal sealed class FakeRegionApi : IWindowsRegionApi
{
    /// <summary>The next region handle.</summary>
    private nint _next = 100;

    /// <summary>Gets the pieces the regions were made of, by region handle.</summary>
    internal Dictionary<nint, WindowRegionPiece> Pieces { get; } = [];

    /// <summary>Gets the regions that were created and not freed or given to a window.</summary>
    internal HashSet<nint> Alive { get; } = [];

    /// <summary>Gets the unions in the order they were made.</summary>
    internal List<(nint Destination, nint Other)> Unions { get; } = [];

    /// <summary>Gets the regions given to windows; zero is a removal.</summary>
    internal List<(nint Window, nint Region, bool Redraw)> Assigned { get; } = [];

    /// <summary>Gets or sets the number of region creations that succeed before they fail; negative never fails.</summary>
    internal int CreationsBeforeFailure { get; set; } = -1;

    /// <summary>Gets or sets a value indicating whether setting the region of a window fails.</summary>
    internal bool FailAssignment { get; set; }

    /// <inheritdoc />
    public nint CreateRectRegion(WindowRegionPiece piece) => Create(piece);

    /// <inheritdoc />
    public nint CreateRoundRectRegion(WindowRegionPiece piece) => CreateRectRegion(piece);

    /// <inheritdoc />
    public bool Union(nint destination, nint other)
    {
        Unions.Add((destination, other));
        return true;
    }

    /// <inheritdoc />
    public bool SetWindowRegion(nint window, nint region, bool redraw)
    {
        Assigned.Add((window, region, redraw));
        if (FailAssignment)
        {
            return false;
        }

        _ = Alive.Remove(region);
        return true;
    }

    /// <inheritdoc />
    public void DeleteRegion(nint region) => _ = Alive.Remove(region);

    /// <summary>Creates a region unless the failure budget is used up.</summary>
    /// <param name="piece">The piece.</param>
    /// <returns>The region handle, or zero.</returns>
    private nint Create(WindowRegionPiece piece)
    {
        if (CreationsBeforeFailure == 0)
        {
            return 0;
        }

        if (CreationsBeforeFailure > 0)
        {
            CreationsBeforeFailure--;
        }

        var region = _next++;
        Pieces[region] = piece;
        _ = Alive.Add(region);
        return region;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Stores one resize baseline and reuses it for all pointer movements.</summary>
internal sealed class GridResizeSession
{
    /// <summary>Stores definitions and original units for rollback.</summary>
    private readonly TrackSnapshot[] _tracks;

    /// <summary>Stores the first selected track.</summary>
    private readonly int _first;

    /// <summary>Stores the second selected track.</summary>
    private readonly int _second;

    /// <summary>Stores whether both selected tracks have star units.</summary>
    private readonly bool _split;

    /// <summary>Stores whether the first track receives an absolute size.</summary>
    private readonly bool _resizeFirst;

    /// <summary>Stores the cell occupied by the splitter.</summary>
    private readonly int _cell;

    /// <summary>Stores the splitter extent when it occupies a selected track.</summary>
    private readonly double _splitterExtent;

    /// <summary>Records whether this transaction has changed any definitions.</summary>
    private bool _applied;

    /// <summary>Stops in-progress writes before rollback invokes property observers.</summary>
    private bool _canceled;

    /// <summary>Initializes a new instance of the <see cref="GridResizeSession"/> class.</summary>
    /// <param name="grid">The owner.</param>
    /// <param name="columns">The axis.</param>
    /// <param name="tracks">The snapshots.</param>
    /// <param name="first">The first index.</param>
    /// <param name="second">The second index.</param>
    /// <param name="cell">The cell occupied by the splitter.</param>
    /// <param name="splitterExtent">The splitter extent.</param>
    private GridResizeSession(Grid grid, bool columns, TrackSnapshot[] tracks, int first, int second, int cell, double splitterExtent)
    {
        Grid = grid;
        Columns = columns;
        _tracks = tracks;
        _first = first;
        _second = second;
        _split = tracks[first].Length.IsStar && tracks[second].Length.IsStar;
        _resizeFirst = !tracks[first].Length.IsStar;
        _cell = cell;
        _splitterExtent = splitterExtent;
    }

    /// <summary>Gets the owning grid.</summary>
    internal Grid Grid { get; }

    /// <summary>Gets whether the transaction changes columns.</summary>
    internal bool Columns { get; }

    /// <summary>Gets whether definition membership still matches the baseline.</summary>
    internal bool IsValid => !_canceled && HasValidMembership();

    /// <summary>Captures definitions once after validating pair coordinates.</summary>
    /// <param name="grid">The owner.</param>
    /// <param name="columns">The axis.</param>
    /// <param name="first">The first index.</param>
    /// <param name="second">The second index.</param>
    /// <param name="cell">The cell occupied by the splitter.</param>
    /// <param name="splitterExtent">The splitter extent.</param>
    /// <returns>The transaction or null for an unavailable pair.</returns>
    internal static GridResizeSession? Create(Grid grid, bool columns, int first, int second, int cell, double splitterExtent)
    {
        var count = columns ? grid.ColumnDefinitions.Count : grid.RowDefinitions.Count;
        if (first < 0 || second >= count || first >= second)
        {
            return null;
        }

        var tracks = new TrackSnapshot[count];
        for (var index = 0; index < count; index++)
        {
            DefinitionBase track = columns ? grid.ColumnDefinitions[index] : grid.RowDefinitions[index];
            tracks[index] = new(track, track.Length, track.ActualSize);
        }

        return new(grid, columns, tracks, first, second, cell, splitterExtent);
    }

    /// <summary>Bounds movement using both tracks when they share flexible space.</summary>
    /// <param name="distance">The requested baseline-relative distance.</param>
    /// <returns>The bounded distance.</returns>
    internal double Clamp(double distance)
    {
        var first = _tracks[_first];
        var second = _tracks[_second];
        var firstMinimum = TrackMinimum(_first);
        var secondMinimum = TrackMinimum(_second);
        var firstMaximum = Math.Max(firstMinimum, first.Definition.Maximum);
        var secondMaximum = Math.Max(secondMinimum, second.Definition.Maximum);
        var minimum = _resizeFirst || _split ? firstMinimum - first.Size : second.Size - secondMaximum;
        var maximum = _resizeFirst || _split ? firstMaximum - first.Size : second.Size - secondMinimum;
        if (first.Length.IsStar || second.Length.IsStar)
        {
            minimum = Math.Max(minimum, Math.Max(firstMinimum - first.Size, second.Size - secondMaximum));
            maximum = Math.Min(maximum, Math.Min(firstMaximum - first.Size, second.Size - secondMinimum));
        }

        return minimum <= maximum ? Math.Clamp(distance, minimum, maximum) : 0;
    }

    /// <summary>Applies constrained lengths without allocating new snapshot collections.</summary>
    /// <param name="distance">The requested baseline-relative distance.</param>
    internal void Apply(double distance)
    {
        if (!IsValid)
        {
            return;
        }

        distance = Clamp(distance);
        if (distance == 0 && !_applied)
        {
            return;
        }

        _applied = true;
        if (_split)
        {
            ApplyStars(distance);
        }
        else
        {
            var track = _tracks[_resizeFirst ? _first : _second];
            Write(track.Definition, new(Math.Max(0, track.Size + (_resizeFirst ? distance : -distance))));
        }

        if (IsValid)
        {
            return;
        }

        Restore();
    }

    /// <summary>Restores only definitions written by this transaction.</summary>
    internal void Restore()
    {
        _canceled = true;
        if (!_applied)
        {
            return;
        }

        _applied = false;
        for (var index = 0; index < _tracks.Length; index++)
        {
            var track = _tracks[index];
            if (ReferenceEquals(track.Definition.Owner, Grid) && ((_split && track.Length.IsStar) || (!_split && index == (_resizeFirst ? _first : _second))))
            {
                Write(track.Definition, track.Length);
            }
        }
    }

    /// <summary>Writes a track length while retaining an existing binding.</summary>
    /// <param name="definition">The target definition.</param>
    /// <param name="length">The new length.</param>
    private void Write(DefinitionBase definition, GridLength length) => definition.SetCurrentValue(Columns ? ColumnDefinition.WidthProperty : RowDefinition.HeightProperty, length);

    /// <summary>Checks one pending write without rescanning the complete definition collection.</summary>
    /// <param name="index">The pending track index.</param>
    /// <returns>Whether its original definition still occupies that index.</returns>
    private bool TrackStillPresent(int index)
    {
        var count = Columns ? Grid.ColumnDefinitions.Count : Grid.RowDefinitions.Count;
        if (count != _tracks.Length)
        {
            return false;
        }

        DefinitionBase track = Columns ? Grid.ColumnDefinitions[index] : Grid.RowDefinitions[index];
        return ReferenceEquals(track, _tracks[index].Definition);
    }

    /// <summary>Checks all definition identities once around an application pass.</summary>
    /// <returns>Whether the complete original collection is still present.</returns>
    private bool HasValidMembership()
    {
        var count = Columns ? Grid.ColumnDefinitions.Count : Grid.RowDefinitions.Count;
        if (count != _tracks.Length)
        {
            return false;
        }

        for (var index = 0; index < count; index++)
        {
            DefinitionBase track = Columns ? Grid.ColumnDefinitions[index] : Grid.RowDefinitions[index];
            if (!ReferenceEquals(track, _tracks[index].Definition))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Includes the splitter extent in the minimum when it occupies the selected track.</summary>
    /// <param name="index">The selected track index.</param>
    /// <returns>The effective minimum extent.</returns>
    private double TrackMinimum(int index) => Math.Max(_tracks[index].Definition.Minimum, _cell == index ? _splitterExtent : 0);

    /// <summary>Preserves other star sizes while writing the selected pair.</summary>
    /// <param name="distance">The bounded movement.</param>
    private void ApplyStars(double distance)
    {
        for (var index = 0; index < _tracks.Length; index++)
        {
            if (_canceled || !TrackStillPresent(index))
            {
                return;
            }

            var track = _tracks[index];
            if (!track.Length.IsStar)
            {
                continue;
            }

            var change = 0D;
            if (index == _first)
            {
                change = distance;
            }
            else if (index == _second)
            {
                change = -distance;
            }

            Write(track.Definition, new(Math.Max(0, track.Size + change), GridUnitType.Star));
        }
    }

    /// <summary>Captures a track's original unit and arranged extent.</summary>
    /// <param name="Definition">The selected definition.</param>
    /// <param name="Length">The original unit.</param>
    /// <param name="Size">The original arranged extent.</param>
    private readonly record struct TrackSnapshot(DefinitionBase Definition, GridLength Length, double Size);
}

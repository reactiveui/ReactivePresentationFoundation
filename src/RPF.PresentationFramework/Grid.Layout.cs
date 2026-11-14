// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Measures and arranges defined grid tracks.</summary>
public partial class Grid
{
    /// <summary>Applies minimum precedence over maximum.</summary>
    /// <param name="track">The track.</param>
    /// <param name="value">The proposed length.</param>
    /// <returns>The constrained length.</returns>
    private static double Clamp(DefinitionBase track, double value) => Math.Max(track.Minimum, Math.Min(track.Maximum, value));

    /// <summary>Distributes remaining space proportionally with iterative constraints.</summary>
    /// <param name="tracks">The tracks.</param>
    /// <param name="available">The available extent.</param>
    private static void ResolveStars(DefinitionBase[] tracks, double available)
    {
        var remaining = available;
        var weight = 0D;
        var pending = new bool[tracks.Length];
        for (var index = 0; index < tracks.Length; index++)
        {
            var track = tracks[index];
            track.ActualSize = track.LayoutSize;
            if (track.LayoutLength.IsStar && double.IsFinite(available))
            {
                pending[index] = true;
                weight += track.LayoutLength.Value;
            }
            else
            {
                remaining -= track.LayoutSize;
            }
        }

        for (var pass = 0; pass <= tracks.Length; pass++)
        {
            if (!ResolveConstrainedStar(tracks, pending, ref remaining, ref weight))
            {
                break;
            }
        }
    }

    /// <summary>Copies definitions without iterator adapters.</summary>
    /// <typeparam name="T">The definition type.</typeparam>
    /// <param name="definitions">The owned definitions.</param>
    /// <returns>The track array.</returns>
    private static DefinitionBase[] CopyTracks<T>(Collection<T> definitions)
        where T : DefinitionBase
    {
        var tracks = new DefinitionBase[definitions.Count];
        for (var index = 0; index < tracks.Length; index++)
        {
            tracks[index] = definitions[index];
        }

        return tracks;
    }

    /// <summary>Resolves one constrained star and recomputes the free space.</summary>
    /// <param name="tracks">The tracks.</param>
    /// <param name="pending">The unresolved tracks.</param>
    /// <param name="remaining">The remaining space.</param>
    /// <param name="weight">The remaining weight.</param>
    /// <returns>Whether another distribution pass is required.</returns>
    private static bool ResolveConstrainedStar(DefinitionBase[] tracks, bool[] pending, ref double remaining, ref double weight)
    {
        for (var index = 0; index < tracks.Length; index++)
        {
            if (!pending[index])
            {
                continue;
            }

            var track = tracks[index];
            var proposed = weight > 0 ? Math.Max(0, remaining) * track.LayoutLength.Value / weight : 0;
            var size = Clamp(track, proposed);
            track.ActualSize = size;
            if (size < proposed || size > proposed)
            {
                pending[index] = false;
                remaining -= size;
                weight -= track.LayoutLength.Value;
                return true;
            }
        }

        return false;
    }

    /// <summary>Computes the available cell constraint.</summary>
    /// <param name="tracks">The tracks.</param>
    /// <param name="start">The first track.</param>
    /// <param name="count">The span.</param>
    /// <param name="fallback">The implicit track extent.</param>
    /// <param name="resolved">Whether proportional tracks are resolved.</param>
    /// <param name="finiteStars">Whether the cell spans proportional tracks on a finite axis.</param>
    /// <returns>The measurement constraint.</returns>
    private static double Constraint(DefinitionBase[] tracks, int start, int count, double fallback, bool resolved, bool finiteStars)
    {
        if (tracks.Length == 0)
        {
            return fallback;
        }

        for (var index = start; index < start + count; index++)
        {
            if (IsUnboundedTrack(tracks[index], fallback, resolved, finiteStars))
            {
                return double.PositiveInfinity;
            }
        }

        var result = 0D;
        for (var index = start; index < start + count; index++)
        {
            result += tracks[index].LayoutLength.IsStar ? tracks[index].ActualSize : tracks[index].LayoutSize;
        }

        return result;
    }

    /// <summary>Checks whether a track requires unrestricted content measurement.</summary>
    /// <param name="track">The track definition.</param>
    /// <param name="available">The axis allocation.</param>
    /// <param name="resolved">Whether proportional tracks are resolved.</param>
    /// <param name="finiteStars">Whether the cell spans proportional tracks on a finite axis.</param>
    /// <returns>Whether measurement is unrestricted.</returns>
    private static bool IsUnboundedTrack(DefinitionBase track, double available, bool resolved, bool finiteStars) =>
        (track.LayoutLength.IsAuto && !(resolved && finiteStars)) || (track.LayoutLength.IsStar && (!resolved || double.IsPositiveInfinity(available)));

    /// <summary>Distributes content desired length over nonfixed tracks.</summary>
    /// <param name="tracks">The tracks.</param>
    /// <param name="start">The first track.</param>
    /// <param name="count">The span.</param>
    /// <param name="desired">The desired extent.</param>
    /// <param name="starOnly">Whether only proportional tracks may grow.</param>
    private static void Grow(DefinitionBase[] tracks, int start, int count, double desired, bool starOnly)
    {
        var remaining = desired - Sum(tracks, start, count, false);
        for (var pass = 0; pass < count && remaining > 0; pass++)
        {
            var flexible = 0;
            for (var index = start; index < start + count; index++)
            {
                var track = tracks[index];
                if (CanGrow(track, starOnly) && track.LayoutSize < Math.Max(track.Minimum, track.Maximum))
                {
                    flexible++;
                }
            }

            if (flexible == 0)
            {
                break;
            }

            var share = remaining / flexible;
            for (var index = start; index < start + count; index++)
            {
                var track = tracks[index];
                if (!CanGrow(track, starOnly))
                {
                    continue;
                }

                // A shared track grows from the size of its group, and then needs the grown size itself.
                var current = track.LayoutSize;
                var size = Clamp(track, current + share);
                remaining -= size - current;
                track.MeasuredSize = Math.Max(track.MeasuredSize, size);
            }
        }
    }

    /// <summary>Checks whether a track participates in content growth.</summary>
    /// <param name="track">The track definition.</param>
    /// <param name="starOnly">Whether only proportional tracks may grow.</param>
    /// <returns>Whether the track may grow.</returns>
    private static bool CanGrow(DefinitionBase track, bool starOnly) => !track.LayoutLength.IsAbsolute && (!starOnly || track.LayoutLength.IsStar);

    /// <summary>Checks whether a cell spans a proportional track.</summary>
    /// <param name="tracks">The axis definitions.</param>
    /// <param name="start">The first track.</param>
    /// <param name="count">The track count.</param>
    /// <returns>Whether a proportional track occurs in the range.</returns>
    private static bool ContainsStar(DefinitionBase[] tracks, int start, int count)
    {
        for (var index = start; index < start + count; index++)
        {
            if (tracks[index].LayoutLength.IsStar)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Sums a track range.</summary>
    /// <param name="tracks">The tracks.</param>
    /// <param name="start">The first track.</param>
    /// <param name="count">The span.</param>
    /// <param name="actual">Whether to use arranged sizes.</param>
    /// <returns>The total extent.</returns>
    private static double Sum(DefinitionBase[] tracks, int start, int count, bool actual)
    {
        var result = 0D;
        for (var index = start; index < start + count; index++)
        {
            result += actual ? tracks[index].ActualSize : tracks[index].LayoutSize;
        }

        return result;
    }

    /// <summary>Gets the desired extent including an implicit track.</summary>
    /// <param name="tracks">The tracks.</param>
    /// <param name="children">The children.</param>
    /// <param name="horizontal">Whether to return width.</param>
    /// <returns>The desired extent.</returns>
    private static double Desired(DefinitionBase[] tracks, UIElementCollection children, bool horizontal)
    {
        if (tracks.Length != 0)
        {
            return Sum(tracks, 0, tracks.Length, false);
        }

        var result = 0D;
        foreach (UIElement child in children)
        {
            result = Math.Max(result, horizontal ? child.DesiredSize.Width : child.DesiredSize.Height);
        }

        return result;
    }

    /// <summary>Initializes fixed and minimum track lengths, and has shared tracks compare their sizes after the layout.</summary>
    /// <param name="tracks">The tracks.</param>
    private void Initialize(DefinitionBase[] tracks)
    {
        foreach (var track in tracks)
        {
            track.OnBeforeLayout(this);
            track.MeasuredSize = track.LayoutLength.IsAbsolute ? Clamp(track, track.LayoutLength.Value) : track.Minimum;
        }
    }

    /// <summary>Measures content before distributing star space.</summary>
    /// <param name="availableSize">The available extent.</param>
    /// <returns>The desired extent.</returns>
    private Size MeasureTracks(Size availableSize)
    {
        var rows = CopyTracks(RowDefinitions);
        var columns = CopyTracks(ColumnDefinitions);
        Initialize(rows);
        Initialize(columns);
        MeasureCells(rows, columns, availableSize, false);
        ResolveStars(rows, availableSize.Height);
        ResolveStars(columns, availableSize.Width);
        MeasureCells(rows, columns, availableSize, true);
        return new(Desired(columns, Children, true), Desired(rows, Children, false));
    }

    /// <summary>Measures each cell against its track constraints.</summary>
    /// <param name="rows">The row tracks.</param>
    /// <param name="columns">The column tracks.</param>
    /// <param name="available">The available extent.</param>
    /// <param name="resolved">Whether star lengths are resolved.</param>
    private void MeasureCells(DefinitionBase[] rows, DefinitionBase[] columns, Size available, bool resolved)
    {
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                var row = Math.Min(GetRow(child), Math.Max(0, rows.Length - 1));
                var column = Math.Min(GetColumn(child), Math.Max(0, columns.Length - 1));
                var rowSpan = Math.Min(GetRowSpan(child), rows.Length - row);
                var columnSpan = Math.Min(GetColumnSpan(child), columns.Length - column);
                var finiteColumnStars = double.IsFinite(available.Width) && ContainsStar(columns, column, columnSpan);
                var finiteRowStars = double.IsFinite(available.Height) && ContainsStar(rows, row, rowSpan);
                child.Measure(new(
                    Constraint(columns, column, columnSpan, available.Width, resolved, finiteColumnStars),
                    Constraint(rows, row, rowSpan, available.Height, resolved, finiteRowStars)));
                if (resolved || !finiteColumnStars)
                {
                    Grow(columns, column, columnSpan, child.DesiredSize.Width, finiteColumnStars);
                }

                if (resolved || !finiteRowStars)
                {
                    Grow(rows, row, rowSpan, child.DesiredSize.Height, finiteRowStars);
                }
            }
        }
        finally
        {
            enumerator.Dispose();
        }
    }

    /// <summary>Arranges children in their resolved cells.</summary>
    /// <param name="finalSize">The final extent.</param>
    private void ArrangeTracks(Size finalSize)
    {
        var rows = CopyTracks(RowDefinitions);
        var columns = CopyTracks(ColumnDefinitions);
        ResolveStars(columns, finalSize.Width);
        PublishTrackOffsets(columns);
        ResolveStars(rows, finalSize.Height);
        PublishTrackOffsets(rows);
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                var row = Math.Min(GetRow(child), Math.Max(0, rows.Length - 1));
                var column = Math.Min(GetColumn(child), Math.Max(0, columns.Length - 1));
                var rowSpan = Math.Min(GetRowSpan(child), rows.Length - row);
                var columnSpan = Math.Min(GetColumnSpan(child), columns.Length - column);
                var width = columns.Length == 0 ? finalSize.Width : Sum(columns, column, columnSpan, true);
                var height = rows.Length == 0 ? finalSize.Height : Sum(rows, row, rowSpan, true);
                child.Arrange(new(Sum(columns, 0, column, true), Sum(rows, 0, row, true), width, height));
            }
        }
        finally
        {
            enumerator.Dispose();
        }
    }

    /// <summary>Publishes final offsets before arranging any child in the resolved tracks.</summary>
    /// <param name="tracks">The captured track sequence.</param>
    private void PublishTrackOffsets(DefinitionBase[] tracks)
    {
        var offset = 0D;
        for (var index = 0; index < tracks.Length; index++)
        {
            offset += tracks[index].ActualSize;
            var next = tracks[(index + 1) % tracks.Length];
            if (ReferenceEquals(next.Owner, this))
            {
                next.FinalOffset = offset;
            }
        }
    }
}

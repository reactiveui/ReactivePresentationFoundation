// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Calculates finite popup rectangles within the available desktop area.</summary>
internal static class PopupPlacement
{
    /// <summary>The largest native transient dimension accepted by the portable host.</summary>
    internal const double MaximumDimension = 8192;

    /// <summary>The divisor used for centered placement.</summary>
    private const double CenterDivisor = 2;

    /// <summary>Bounds the desired dimensions, chooses an anchor and flips edge placement when necessary.</summary>
    /// <param name="mode">The supported placement mode.</param>
    /// <param name="target">The screen target rectangle.</param>
    /// <param name="desired">The measured popup dimensions.</param>
    /// <param name="area">The usable screen rectangle.</param>
    /// <param name="horizontal">The horizontal displacement.</param>
    /// <param name="vertical">The vertical displacement.</param>
    /// <returns>The bounded screen rectangle.</returns>
    internal static Rect Calculate(PlacementMode mode, Rect target, Size desired, Rect area, double horizontal, double vertical)
    {
        ValidateGeometry(target, desired, area, new(horizontal, vertical));
        var size = new Size(Math.Clamp(desired.Width, 1, area.Width), Math.Clamp(desired.Height, 1, area.Height));
        var point = GetAnchor(mode, target, size, area, new(horizontal, vertical));
        return new(
            Math.Clamp(point.X + horizontal, area.Left, area.Right - size.Width),
            Math.Clamp(point.Y + vertical, area.Top, area.Bottom - size.Height),
            size.Width,
            size.Height);
    }

    /// <summary>Calculates an owner-relative candidate and leaves desktop constraints to the compositor.</summary>
    /// <param name="mode">The supported placement mode.</param>
    /// <param name="target">The owner-relative target rectangle.</param>
    /// <param name="desired">The measured popup dimensions.</param>
    /// <param name="horizontal">The horizontal displacement.</param>
    /// <param name="vertical">The vertical displacement.</param>
    /// <returns>The unconstrained owner-relative rectangle.</returns>
    internal static Rect CalculateUnconstrained(PlacementMode mode, Rect target, Size desired, double horizontal, double vertical)
    {
        ValidateUnconstrainedGeometry(target, desired, new(horizontal, vertical));
        var size = new Size(Math.Clamp(desired.Width, 1, MaximumDimension), Math.Clamp(desired.Height, 1, MaximumDimension));
        Point point = mode switch
        {
            PlacementMode.Absolute or PlacementMode.AbsolutePoint or PlacementMode.Relative or PlacementMode.RelativePoint => new(target.Left, target.Top),
            PlacementMode.Bottom => new(target.Left, target.Bottom),
            PlacementMode.Top => new(target.Left, target.Top - size.Height),
            PlacementMode.Left => new(target.Left - size.Width, target.Top),
            PlacementMode.Right => new(target.Right, target.Top),
            PlacementMode.Center => new(target.Left + ((target.Width - size.Width) / CenterDivisor), target.Top + ((target.Height - size.Height) / CenterDivisor)),
            _ => throw new NotSupportedException("Mouse and custom placement require a pointer or custom placement provider."),
        };
        return new(point.X + horizontal, point.Y + vertical, size.Width, size.Height);
    }

    /// <summary>Selects the first valid custom owner-relative candidate for compositor constraint handling.</summary>
    /// <param name="target">The owner-relative target rectangle.</param>
    /// <param name="desired">The measured popup dimensions.</param>
    /// <param name="offset">The callback displacement.</param>
    /// <param name="callback">The custom placement provider.</param>
    /// <returns>The preferred owner-relative rectangle.</returns>
    internal static Rect CalculateCustomUnconstrained(Rect target, Size desired, Point offset, CustomPopupPlacementCallback callback)
    {
        var size = CalculateUnconstrained(PlacementMode.Absolute, target, desired, 0, 0).Size;
        var placements = callback(size, new(target.Width, target.Height), offset);
        if (placements is null || placements.Length == 0)
        {
            throw new InvalidOperationException("A custom placement callback must provide at least one candidate.");
        }

        foreach (var placement in placements)
        {
            var candidate = new Rect(target.X + placement.Point.X, target.Y + placement.Point.Y, size.Width, size.Height);
            if (!IsFinite(candidate) || !Enum.IsDefined(placement.PrimaryAxis))
            {
                throw new InvalidOperationException("Custom popup placement requires finite points and a valid primary axis.");
            }
        }

        var preferred = placements[0];
        return new(target.X + preferred.Point.X, target.Y + preferred.Point.Y, size.Width, size.Height);
    }

    /// <summary>Ranks custom candidates after permitted sliding and bounds the most visible candidate.</summary>
    /// <param name="target">The screen target rectangle.</param>
    /// <param name="desired">The measured popup dimensions.</param>
    /// <param name="area">The desktop work area.</param>
    /// <param name="offset">The displacements supplied to the callback.</param>
    /// <param name="callback">The custom placement provider.</param>
    /// <returns>The bounded preferred candidate.</returns>
    internal static Rect CalculateCustom(Rect target, Size desired, Rect area, Point offset, CustomPopupPlacementCallback callback)
    {
        var size = Calculate(PlacementMode.Absolute, target, desired, area, offset.X, offset.Y);
        var placements = callback(new(size.Width, size.Height), new(target.Width, target.Height), offset);
        if (placements is null || placements.Length == 0)
        {
            throw new InvalidOperationException("A custom placement callback must provide at least one candidate.");
        }

        var best = default(Rect);
        var bestArea = -1.0;
        foreach (var placement in placements)
        {
            var candidate = new Rect(target.X + placement.Point.X, target.Y + placement.Point.Y, size.Width, size.Height);
            if (!IsFinite(candidate) || !Enum.IsDefined(placement.PrimaryAxis))
            {
                throw new InvalidOperationException("Custom popup placement requires finite points and a valid primary axis.");
            }

            if (placement.PrimaryAxis == PopupPrimaryAxis.Horizontal)
            {
                candidate = candidate with { X = Math.Clamp(candidate.X, area.Left, area.Right - candidate.Width) };
            }
            else if (placement.PrimaryAxis == PopupPrimaryAxis.Vertical)
            {
                candidate = candidate with { Y = Math.Clamp(candidate.Y, area.Top, area.Bottom - candidate.Height) };
            }

            var visibleArea = Math.Max(0, Math.Min(candidate.Right, area.Right) - Math.Max(candidate.Left, area.Left))
                * Math.Max(0, Math.Min(candidate.Bottom, area.Bottom) - Math.Max(candidate.Top, area.Top));
            if (visibleArea > bestArea)
            {
                best = candidate;
                bestArea = visibleArea;
            }
        }

        return Calculate(PlacementMode.Absolute, best, new(best.Width, best.Height), area, 0, 0);
    }

    /// <summary>Checks geometry before measuring screen overlap.</summary>
    /// <param name="target">The target rectangle.</param>
    /// <param name="desired">The measured dimensions.</param>
    /// <param name="area">The usable screen area.</param>
    /// <param name="offset">The requested displacement.</param>
    private static void ValidateGeometry(Rect target, Size desired, Rect area, Point offset)
    {
        if (IsFinite(area) && area.Width >= 1 && area.Height >= 1 && IsFinite(target) && IsFiniteSize(desired)
            && double.IsFinite(offset.X) && double.IsFinite(offset.Y))
        {
            return;
        }

        throw new InvalidOperationException("Popup placement requires finite geometry and a nonempty work area.");
    }

    /// <summary>Checks geometry that will be constrained by a native compositor.</summary>
    /// <param name="target">The owner-relative target.</param>
    /// <param name="desired">The desired popup size.</param>
    /// <param name="offset">The requested displacement.</param>
    private static void ValidateUnconstrainedGeometry(Rect target, Size desired, Point offset)
    {
        if (IsFinite(target) && IsFiniteSize(desired) && desired.Width >= 0 && desired.Height >= 0
            && double.IsFinite(offset.X) && double.IsFinite(offset.Y))
        {
            return;
        }

        throw new InvalidOperationException("Popup placement requires finite owner-relative geometry.");
    }

    /// <summary>Checks measured dimensions before clamping them.</summary>
    /// <param name="size">The measured dimensions.</param>
    /// <returns>Whether both dimensions are finite.</returns>
    private static bool IsFiniteSize(Size size) => double.IsFinite(size.Width) && double.IsFinite(size.Height);

    /// <summary>Selects the screen anchor before displacement and final bounding.</summary>
    /// <param name="mode">The placement mode.</param>
    /// <param name="target">The screen target rectangle.</param>
    /// <param name="size">The bounded popup dimensions.</param>
    /// <param name="area">The usable screen area.</param>
    /// <param name="offset">The requested displacement.</param>
    /// <returns>The selected anchor.</returns>
    private static Point GetAnchor(PlacementMode mode, Rect target, Size size, Rect area, Point offset)
    {
        return mode switch
        {
            PlacementMode.Absolute or PlacementMode.AbsolutePoint or PlacementMode.Relative or PlacementMode.RelativePoint => new(target.Left, target.Top),
            PlacementMode.Bottom => new(target.Left, GetEdge(target.Top, target.Bottom, size.Height, area.Top, area.Bottom, offset.Y, true)),
            PlacementMode.Top => new(target.Left, GetEdge(target.Top, target.Bottom, size.Height, area.Top, area.Bottom, offset.Y, false)),
            PlacementMode.Left => new(GetEdge(target.Left, target.Right, size.Width, area.Left, area.Right, offset.X, false), target.Top),
            PlacementMode.Right => new(GetEdge(target.Left, target.Right, size.Width, area.Left, area.Right, offset.X, true), target.Top),
            PlacementMode.Center => new(target.Left + ((target.Width - size.Width) / CenterDivisor), target.Top + ((target.Height - size.Height) / CenterDivisor)),
            _ => throw new NotSupportedException("Mouse and custom placement require a pointer or custom placement provider."),
        };
    }

    /// <summary>Flips an edge anchor only when the alternative fully fits along that axis.</summary>
    /// <param name="start">The target's leading edge.</param>
    /// <param name="end">The target's trailing edge.</param>
    /// <param name="dimension">The popup dimension along the axis.</param>
    /// <param name="areaStart">The work area's leading edge.</param>
    /// <param name="areaEnd">The work area's trailing edge.</param>
    /// <param name="offset">The displacement along the axis.</param>
    /// <param name="after">Whether the preferred anchor follows the target.</param>
    /// <returns>The preferred or flipped edge anchor.</returns>
    private static double GetEdge(double start, double end, double dimension, double areaStart, double areaEnd, double offset, bool after)
    {
        if (after)
        {
            return end + offset + dimension > areaEnd && start - dimension + offset >= areaStart ? start - dimension : end;
        }

        return start - dimension + offset < areaStart && end + offset + dimension <= areaEnd ? end : start - dimension;
    }

    /// <summary>Checks all dimensions and edges before performing screen arithmetic.</summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <returns>Whether its dimensions and edges are finite.</returns>
    private static bool IsFinite(Rect rectangle) => double.IsFinite(rectangle.X) && double.IsFinite(rectangle.Y)
        && double.IsFinite(rectangle.Width) && double.IsFinite(rectangle.Height)
        && double.IsFinite(rectangle.Right) && double.IsFinite(rectangle.Bottom) && rectangle.Width >= 0 && rectangle.Height >= 0;
}

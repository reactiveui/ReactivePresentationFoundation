// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs.
namespace System.Windows.Controls.Primitives;

/// <content>The ordered combinations of points that each placement mode tries.</content>
internal static partial class PopupPlacement
{
    /// <summary>The number of combinations of the modes that drop to one side and flip once.</summary>
    private const int TwoCombinations = 2;

    /// <summary>The number of combinations of the modes that also try the other side.</summary>
    private const int FourCombinations = 4;

    /// <summary>The index of the second combination.</summary>
    private const int Second = 1;

    /// <summary>The index of the third combination.</summary>
    private const int Third = 2;

    /// <summary>The index of the fourth combination.</summary>
    private const int Fourth = 3;

    /// <summary>Gets the number of combinations of points a mode tries.</summary>
    /// <param name="placement">The placement mode.</param>
    /// <returns>The number of combinations.</returns>
    internal static int GetNumberOfCombinations(PlacementMode placement) => placement switch
    {
        PlacementMode.Bottom or PlacementMode.Top or PlacementMode.Mouse => TwoCombinations,
        PlacementMode.Right or PlacementMode.Left or PlacementMode.RelativePoint or PlacementMode.MousePoint or PlacementMode.AbsolutePoint => FourCombinations,
        PlacementMode.Custom => 0,
        _ => 1,
    };

    /// <summary>Tells whether the target of a mode is given in screen coordinates rather than relative to the placement target.</summary>
    /// <param name="placement">The placement mode.</param>
    /// <returns>Whether the placement rectangle is in screen coordinates.</returns>
    internal static bool IsAbsolute(PlacementMode placement) =>
        placement is PlacementMode.MousePoint or PlacementMode.Mouse or PlacementMode.AbsolutePoint or PlacementMode.Absolute;

    /// <summary>Gets the axis a popup placed by a mode is nudged along, across which its size is limited to the room beside the target.</summary>
    /// <param name="placement">The placement mode.</param>
    /// <returns>The axis; none for the modes that cover the target or sit at a point.</returns>
    internal static PopupPrimaryAxis GetPrimaryAxis(PlacementMode placement) => placement switch
    {
        PlacementMode.Right or PlacementMode.Left => PopupPrimaryAxis.Vertical,
        PlacementMode.Bottom or PlacementMode.Top or PlacementMode.RelativePoint or PlacementMode.AbsolutePoint => PopupPrimaryAxis.Horizontal,
        _ => PopupPrimaryAxis.None,
    };

    /// <summary>Gets the ith combination of points a mode tries.</summary>
    /// <param name="placement">The placement mode.</param>
    /// <param name="index">The index of the combination.</param>
    /// <param name="dropFromRight">Whether menus drop right aligned (<see cref="SystemParameters.MenuDropAlignment"/>).</param>
    /// <param name="dropOpposite">Whether an ancestor popup already had to drop the other way, which sends left and right placements on.</param>
    /// <returns>The point of the target and the point of the child that are lined up.</returns>
    internal static PopupPointCombination GetPointCombination(PlacementMode placement, int index, bool dropFromRight, bool dropOpposite)
    {
        return placement switch
        {
            PlacementMode.Bottom or PlacementMode.Mouse => GetBelow(index, dropFromRight),
            PlacementMode.Top => GetAbove(index, dropFromRight),
            PlacementMode.Right or PlacementMode.Left => GetBeside(index, (dropFromRight || dropOpposite) == (placement == PlacementMode.Right)),
            PlacementMode.Relative or PlacementMode.RelativePoint or PlacementMode.MousePoint or PlacementMode.AbsolutePoint => GetAtPoint(index, dropFromRight),
            PlacementMode.Center => new(PopupInterestPoint.Center, PopupInterestPoint.Center),
            _ => new(PopupInterestPoint.TopLeft, PopupInterestPoint.TopLeft),
        };
    }

    /// <summary>Gets a combination of the modes that drop below the target.</summary>
    /// <param name="index">The index of the combination.</param>
    /// <param name="dropFromRight">Whether the popup aligns on the right edge of the target.</param>
    /// <returns>The combination.</returns>
    private static PopupPointCombination GetBelow(int index, bool dropFromRight)
    {
        if (index == 0)
        {
            return dropFromRight
                ? new(PopupInterestPoint.BottomRight, PopupInterestPoint.TopRight)
                : new(PopupInterestPoint.BottomLeft, PopupInterestPoint.TopLeft);
        }

        return dropFromRight
            ? new(PopupInterestPoint.TopRight, PopupInterestPoint.BottomRight)
            : new(PopupInterestPoint.TopLeft, PopupInterestPoint.BottomLeft);
    }

    /// <summary>Gets a combination of the mode that goes above the target.</summary>
    /// <param name="index">The index of the combination.</param>
    /// <param name="dropFromRight">Whether the popup aligns on the right edge of the target.</param>
    /// <returns>The combination.</returns>
    private static PopupPointCombination GetAbove(int index, bool dropFromRight)
    {
        if (index == 0)
        {
            return dropFromRight
                ? new(PopupInterestPoint.TopRight, PopupInterestPoint.BottomRight)
                : new(PopupInterestPoint.TopLeft, PopupInterestPoint.BottomLeft);
        }

        return dropFromRight
            ? new(PopupInterestPoint.BottomRight, PopupInterestPoint.TopRight)
            : new(PopupInterestPoint.BottomLeft, PopupInterestPoint.TopLeft);
    }

    /// <summary>Gets a combination of the modes that go beside the target.</summary>
    /// <param name="index">The index of the combination.</param>
    /// <param name="startsOnLeft">Whether the popup first goes on the left of the target.</param>
    /// <returns>The combination.</returns>
    private static PopupPointCombination GetBeside(int index, bool startsOnLeft)
    {
        var (first, second, third, fourth) = startsOnLeft
            ? (new PopupPointCombination(PopupInterestPoint.TopLeft, PopupInterestPoint.TopRight), new PopupPointCombination(PopupInterestPoint.BottomLeft, PopupInterestPoint.BottomRight),
                new PopupPointCombination(PopupInterestPoint.TopRight, PopupInterestPoint.TopLeft), new PopupPointCombination(PopupInterestPoint.BottomRight, PopupInterestPoint.BottomLeft))
            : (new PopupPointCombination(PopupInterestPoint.TopRight, PopupInterestPoint.TopLeft), new PopupPointCombination(PopupInterestPoint.BottomRight, PopupInterestPoint.BottomLeft),
                new PopupPointCombination(PopupInterestPoint.TopLeft, PopupInterestPoint.TopRight), new PopupPointCombination(PopupInterestPoint.BottomLeft, PopupInterestPoint.BottomRight));
        return index switch
        {
            0 => first,
            Second => second,
            Third => third,
            _ => fourth,
        };
    }

    /// <summary>Gets a combination of the modes that put a corner of the popup at a point.</summary>
    /// <param name="index">The index of the combination.</param>
    /// <param name="dropFromRight">Whether the popup first hangs left of the point.</param>
    /// <returns>The combination.</returns>
    private static PopupPointCombination GetAtPoint(int index, bool dropFromRight)
    {
        var child = index switch
        {
            0 => dropFromRight ? PopupInterestPoint.TopRight : PopupInterestPoint.TopLeft,
            Second => dropFromRight ? PopupInterestPoint.TopLeft : PopupInterestPoint.TopRight,
            Third => dropFromRight ? PopupInterestPoint.BottomRight : PopupInterestPoint.BottomLeft,
            Fourth => dropFromRight ? PopupInterestPoint.BottomLeft : PopupInterestPoint.BottomRight,
            _ => PopupInterestPoint.TopRight,
        };
        return new(PopupInterestPoint.TopLeft, child);
    }
}

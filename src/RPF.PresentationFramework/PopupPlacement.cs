// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>
/// Places a popup the way WPF does: it tries the ordered point combinations of the placement mode, keeps the first one that shows the
/// whole popup on the screen (or the one that shows most of it), and nudges the result onto the screen.
/// </summary>
internal static partial class PopupPlacement
{
    /// <summary>The largest native transient dimension accepted by the portable host.</summary>
    internal const double MaximumDimension = 8192;

    /// <summary>The error that is tolerated in the comparisons of lengths.</summary>
    internal const double Tolerance = 1.0e-2;

    /// <summary>The index of the first combination that puts a popup on the other side of its target.</summary>
    private const int FirstOppositeCombination = 2;

    /// <summary>The message of a custom placement that is not finite or names no axis.</summary>
    private const string InvalidCustomMessage = "Custom popup placement requires finite points and a valid primary axis.";

    /// <summary>Finds where the popup goes.</summary>
    /// <param name="request">The geometry of the target, of the child and of the screen.</param>
    /// <returns>The position of the top left corner of the popup and the side the popup animates from.</returns>
    internal static PopupPlacementResult Place(in PopupPlacementRequest request)
    {
        var best = Search(request);
        if (request.Screen is not { } screen)
        {
            return new(new(best.Translation.X, best.Translation.Y), best.AnimateFromRight, best.AnimateFromBottom, request.DropOpposite);
        }

        // When going left or right, the edge of the screen forces the next popup in the other direction too.
        var dropOpposite = request.DropOpposite;
        if (best.Index >= FirstOppositeCombination && request.Mode is PlacementMode.Right or PlacementMode.Left)
        {
            dropOpposite = !dropOpposite;
        }

        var nudged = Nudge(request, best.Translation, screen);
        return new(new(nudged.X, nudged.Y), best.AnimateFromRight, best.AnimateFromBottom, dropOpposite);
    }

    /// <summary>Checks that the candidates of a custom placement callback can be used.</summary>
    /// <param name="placements">The candidates.</param>
    /// <exception cref="InvalidOperationException">A candidate is not finite or names an unknown primary axis.</exception>
    internal static void ValidateCustom(CustomPopupPlacement[]? placements)
    {
        if (placements is null)
        {
            return;
        }

        for (var index = 0; index < placements.Length; index++)
        {
            var placement = placements[index];
            if (!double.IsFinite(placement.Point.X) || !double.IsFinite(placement.Point.Y) || !Enum.IsDefined(placement.PrimaryAxis))
            {
                throw new InvalidOperationException(InvalidCustomMessage);
            }
        }
    }

    /// <summary>Ranks the candidate positions and returns the best one.</summary>
    /// <param name="request">The geometry.</param>
    /// <returns>The best candidate; when there is none, the previous position.</returns>
    private static PopupPlacementCandidate Search(in PopupPlacementRequest request)
    {
        var best = new PopupPlacementCandidate(-1, new(request.Previous.X, request.Previous.Y), -1, false, false);
        var positions = GetPositionCount(request);
        var childBounds = request.Child.GetBounds();
        var childArea = childBounds.Width * childBounds.Height;
        for (var index = 0; index < positions; index++)
        {
            var candidate = GetCandidate(request, index);
            if (request.Screen is not { } screen)
            {
                // The compositor constrains the surface, so the first candidate is the preferred one.
                return candidate;
            }

            var score = GetVisibleArea(Rect.Offset(childBounds, candidate.Translation), screen);
            if (score - best.Score <= Tolerance)
            {
                continue;
            }

            best = candidate with { Score = score };

            // A popup that is completely on the screen ends the search.
            if (Math.Abs(score - childArea) < Tolerance)
            {
                break;
            }
        }

        return best;
    }

    /// <summary>Gets the number of positions to try.</summary>
    /// <param name="request">The geometry.</param>
    /// <returns>The number of combinations of the mode, or the number of custom candidates.</returns>
    private static int GetPositionCount(in PopupPlacementRequest request) =>
        request.Mode == PlacementMode.Custom ? request.Custom?.Length ?? 0 : GetNumberOfCombinations(request.Mode);

    /// <summary>Gets the position of the popup for one candidate.</summary>
    /// <param name="request">The geometry.</param>
    /// <param name="index">The index of the candidate.</param>
    /// <returns>The candidate.</returns>
    private static PopupPlacementCandidate GetCandidate(in PopupPlacementRequest request, int index)
    {
        if (request.Mode == PlacementMode.Custom)
        {
            // The callback works relative to the top left corner of the target.
            var custom = request.Custom![index];
            return new(index, (Vector)request.Target.TopLeft + (Vector)custom.Point, 0, false, false);
        }

        var combination = GetPointCombination(request.Mode, index, request.DropFromRight, request.DropOpposite);
        var translation = request.Target.Get(combination.Target) - request.Child.Get(combination.Child);
        var fromRight = combination.Child is PopupInterestPoint.TopRight or PopupInterestPoint.BottomRight;
        var fromBottom = combination.Child is PopupInterestPoint.BottomLeft or PopupInterestPoint.BottomRight;
        return new(index, translation, 0, fromRight, fromBottom);
    }

    /// <summary>Measures how much of a popup is on the screen.</summary>
    /// <param name="bounds">The bounds of the popup.</param>
    /// <param name="screen">The bounds of the screen.</param>
    /// <returns>The area of the part of the popup that is on the screen.</returns>
    private static double GetVisibleArea(Rect bounds, Rect screen)
    {
        var intersection = Rect.Intersect(screen, bounds);
        return intersection.IsEmpty ? 0 : intersection.Width * intersection.Height;
    }

    /// <summary>Moves a popup that does not fit onto the screen, along the axes of the target that line up with the axes of the screen.</summary>
    /// <param name="request">The geometry.</param>
    /// <param name="translation">The position of the best candidate.</param>
    /// <param name="screen">The bounds of the screen.</param>
    /// <returns>The position after nudging.</returns>
    private static Vector Nudge(in PopupPlacementRequest request, Vector translation, Rect screen)
    {
        var childBounds = new Rect(request.ChildSize);
        childBounds.Offset(translation);
        var intersection = Rect.Intersect(screen, childBounds);
        if (Math.Abs(intersection.Width - childBounds.Width) <= Tolerance && Math.Abs(intersection.Height - childBounds.Height) <= Tolerance)
        {
            return translation;
        }

        var horizontalAxis = Normalize(request.Target.TopRight - request.Target.TopLeft);
        var verticalAxis = Normalize(request.Target.TopLeft - request.Target.BottomLeft);
        var x = translation.X;
        var y = translation.Y;
        var opaque = !request.IsTransparent;
        if (IsAligned(opaque, horizontalAxis.Y))
        {
            x = NudgeX(x, childBounds, screen);
        }
        else if (Math.Abs(horizontalAxis.X) < Tolerance)
        {
            y = NudgeY(y, childBounds, screen);
        }

        if (IsAligned(opaque, verticalAxis.X))
        {
            y = NudgeY(y, childBounds, screen);
        }
        else if (Math.Abs(verticalAxis.Y) < Tolerance)
        {
            x = NudgeX(x, childBounds, screen);
        }

        return new(x, y);
    }

    /// <summary>Tells whether an edge of the target runs along an axis of the screen, so that the popup can slide along it.</summary>
    /// <param name="opaque">Whether the popup is drawn in an opaque window, which is nudged on every axis.</param>
    /// <param name="crossComponent">The component of the edge direction across the axis.</param>
    /// <returns>Whether the popup is nudged along the axis.</returns>
    private static bool IsAligned(bool opaque, double crossComponent) => opaque || double.IsNaN(crossComponent) || Math.Abs(crossComponent) < Tolerance;

    /// <summary>Moves the left edge of a popup into the screen.</summary>
    /// <param name="current">The horizontal position.</param>
    /// <param name="childBounds">The bounds of the popup at its position.</param>
    /// <param name="screen">The bounds of the screen.</param>
    /// <returns>The horizontal position that keeps the popup in the screen, or the current one when it already is.</returns>
    private static double NudgeX(double current, Rect childBounds, Rect screen)
    {
        if (childBounds.Right > screen.Right)
        {
            return screen.Right - childBounds.Width;
        }

        return childBounds.Left < screen.Left ? screen.Left : current;
    }

    /// <summary>Moves the top edge of a popup into the screen.</summary>
    /// <param name="current">The vertical position.</param>
    /// <param name="childBounds">The bounds of the popup at its position.</param>
    /// <param name="screen">The bounds of the screen.</param>
    /// <returns>The vertical position that keeps the popup in the screen, or the current one when it already is.</returns>
    private static double NudgeY(double current, Rect childBounds, Rect screen)
    {
        if (childBounds.Bottom > screen.Bottom)
        {
            return screen.Bottom - childBounds.Height;
        }

        return childBounds.Top < screen.Top ? screen.Top : current;
    }

    /// <summary>Scales a vector to length one; a vector of length zero gives NaN components, as in WPF.</summary>
    /// <param name="vector">The vector.</param>
    /// <returns>The unit vector.</returns>
    private static Vector Normalize(Vector vector)
    {
        var length = vector.Length;
        return length == 0 ? new(double.NaN, double.NaN) : vector / length;
    }
}

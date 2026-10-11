// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs.
using System.Windows.Media;
using RPF.Presentation;

namespace System.Windows.Controls.Primitives;

/// <content>The screen a popup is placed on: its bounds, the largest size the popup may take there, and the transform of the target that the content inherits.</content>
public partial class Popup
{
    /// <summary>The share of the area of the screen that a popup may fill.</summary>
    private const double RestrictPercentage = 0.75;

    /// <summary>The matrix that the root of the surface applies to the content, which is the identity unless the popup sits under a transform.</summary>
    private Matrix _rootMatrix = Matrix.Identity;

    /// <summary>
    /// Limits the size the surface may take: to the size of the screen, to three quarters of its area, and, across the axis the popup is nudged along,
    /// to the room beside the placement target, so that the popup does not cover its target.
    /// </summary>
    /// <param name="desiredSize">The size the content asks for, in the space of the content.</param>
    /// <returns>The size the content may take; the desired size when the popup is not open or its host places surfaces itself.</returns>
    internal Size RestrictSize(Size desiredSize)
    {
        if (!TryGetRootLimits(out var screen, out var limit))
        {
            return desiredSize;
        }

        // The limits are in the space of the surface; the content may be scaled or turned inside it.
        var surface = TransformSize(desiredSize, _rootMatrix);
        var width = Math.Min(Math.Min(surface.Width, screen.Width), limit.Width);
        var maxHeight = RestrictPercentage * screen.Width * screen.Height / width;
        var height = Math.Min(Math.Min(Math.Min(surface.Height, screen.Height), maxHeight), limit.Height);
        return new(ScaleDimension(desiredSize.Width, width, surface.Width), ScaleDimension(desiredSize.Height, height, surface.Height));
    }

    /// <summary>Gets the size of the bounding box of a rectangle at the origin after a transform.</summary>
    /// <param name="size">The size of the rectangle.</param>
    /// <param name="matrix">The transform.</param>
    /// <returns>The size of the bounding box.</returns>
    private static Size TransformSize(Size size, Matrix matrix)
    {
        if (matrix.IsIdentity)
        {
            return size;
        }

        var bounds = Rect.Transform(new(size), matrix);
        return new(bounds.Width, bounds.Height);
    }

    /// <summary>Takes a dimension of the content from the same dimension of the surface, when the surface restricts it.</summary>
    /// <param name="content">The dimension of the content.</param>
    /// <param name="restricted">The restricted dimension of the surface.</param>
    /// <param name="surface">The dimension of the surface before the restriction.</param>
    /// <returns>The restricted dimension of the content.</returns>
    private static double ScaleDimension(double content, double restricted, double surface) => restricted >= surface || surface <= 0 ? content : content * restricted / surface;

    /// <summary>Finds the topmost visual above a visual.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The root of the tree of the visual.</returns>
    private static Visual GetTopVisual(Visual visual)
    {
        var top = visual;
        while (top.ParentVisual is { } parent)
        {
            top = parent;
        }

        return top;
    }

    /// <summary>Gets the matrix a transform has, when it is a matrix transform.</summary>
    /// <param name="transform">The transform.</param>
    /// <returns>The matrix; the identity for another transform.</returns>
    private static Matrix GetMatrix(GeneralTransform transform) => transform is Transform { } plain ? plain.Value : Matrix.Identity;

    /// <summary>Tells whether the popup is nudged along the axes of the target as the edges of the screen run.</summary>
    /// <param name="unit">The direction of the edge of the target.</param>
    /// <param name="cross">The component of the direction that must vanish for the edge to line up with the screen.</param>
    /// <param name="transparent">Whether the popup is drawn in a transparent window.</param>
    /// <returns>Whether the edge lines up with an axis of the screen, or the popup is opaque and is limited whatever the direction.</returns>
    private static bool LimitsAcross(Vector unit, double cross, bool transparent) => !transparent || double.IsNaN(unit.X) || Math.Abs(cross) < PopupPlacement.Tolerance;

    /// <summary>Finds the room around the target, in the dimension a popup placed by the mode may not exceed.</summary>
    /// <param name="mode">The placement mode.</param>
    /// <param name="target">The points of the placement rectangle in screen coordinates.</param>
    /// <param name="screen">The bounds of the screen.</param>
    /// <returns>The largest size the popup may take; unlimited in the dimension the popup may cover the target in.</returns>
    private Size GetPopupLimit(PlacementMode mode, in PopupInterestPoints target, Rect screen)
    {
        var targetBounds = target.GetBounds();
        var transparent = AllowsTransparency;
        var limit = new Size(double.PositiveInfinity, double.PositiveInfinity);
        switch (PopupPlacement.GetPrimaryAxis(mode))
        {
            case PopupPrimaryAxis.Horizontal:
                {
                    // Limit vertically: the vector points from the top of the target to its bottom.
                    var vertical = target.BottomLeft - target.TopLeft;
                    var length = vertical.Length;
                    Vector unit = length == 0 ? new(double.NaN, double.NaN) : vertical / length;
                    if (LimitsAcross(unit, unit.X, transparent))
                    {
                        limit.Height = Math.Max(0.0, Math.Max(screen.Bottom - targetBounds.Bottom, targetBounds.Top - screen.Top));
                    }
                    else if (Math.Abs(unit.Y) < PopupPlacement.Tolerance)
                    {
                        limit.Width = Math.Max(0.0, Math.Max(screen.Right - targetBounds.Right, targetBounds.Left - screen.Left));
                    }

                    break;
                }

            case PopupPrimaryAxis.Vertical:
                {
                    // Limit horizontally: the vector points from the left of the target to its right.
                    var horizontal = target.TopRight - target.TopLeft;
                    var length = horizontal.Length;
                    Vector unit = length == 0 ? new(double.NaN, double.NaN) : horizontal / length;
                    if (LimitsAcross(unit, unit.Y, transparent))
                    {
                        limit.Width = Math.Max(0.0, Math.Max(screen.Right - targetBounds.Right, targetBounds.Left - screen.Left));
                    }
                    else if (Math.Abs(unit.X) < PopupPlacement.Tolerance)
                    {
                        limit.Height = Math.Max(0.0, Math.Max(screen.Bottom - targetBounds.Bottom, targetBounds.Top - screen.Top));
                    }

                    break;
                }

            default:
                break;
        }

        return limit;
    }

    /// <summary>Gets the owner of the open popup when its host can say where the screen is.</summary>
    /// <param name="host">The host of the owner.</param>
    /// <returns>Whether the popup is open, has a shown owner and the host places surfaces in screen coordinates.</returns>
    private bool TryGetScreenHost(out IPopupWindowHost host)
    {
        host = null!;
        if (_window is null)
        {
            return false;
        }

        PlacementTarget?.VerifyAccess();
        var owner = FindWindow(PlacementTarget ?? this) ?? Application.CurrentOrNull?.MainWindow;
        if (owner is not { IsVisible: true, NativeHost: IPopupWindowHost found } || found.CoordinateSpace == PopupCoordinateSpace.OwnerClient)
        {
            return false;
        }

        host = found;
        return true;
    }

    /// <summary>Finds the screen of the popup and the largest size the popup may take on it.</summary>
    /// <param name="screen">The bounds of the screen.</param>
    /// <param name="limit">The largest size the surface may take.</param>
    /// <returns>Whether the limits are known.</returns>
    private bool TryGetRootLimits(out Rect screen, out Size limit)
    {
        screen = default;
        limit = default;
        if (!TryGetScreenHost(out var host))
        {
            return false;
        }

        var mode = PlacementInternal;
        var target = GetTargetInterestPoints(mode, GetPlacementReference(), host);
        screen = GetScreenBounds(host, target);
        if (!IsUsableWorkArea(screen))
        {
            return false;
        }

        limit = GetPopupLimit(mode, target, screen);
        return true;
    }

    /// <summary>
    /// Finds the bounds of the screen a popup stays on: the work area of the monitor of the target for menus and tool tips that open in it, so they stay off the
    /// task bar, and the whole monitor for other popups, as WPF does. A host that does not know its monitors has only its work area.
    /// </summary>
    /// <param name="host">The host of the owner.</param>
    /// <param name="target">The points of the placement rectangle in screen coordinates.</param>
    /// <returns>The bounds.</returns>
    private Rect GetScreenBounds(IPopupWindowHost host, in PopupInterestPoints target)
    {
        if (!host.TryGetMonitor(target.GetBounds(), out var monitor, out var workArea))
        {
            return host.WorkArea;
        }

        var keepsOffTaskBar = Child is MenuBase or Controls.ToolTip || TemplatedParent is MenuItem;
        return keepsOffTaskBar && workArea.Contains(target.TopLeft) ? workArea : monitor;
    }

    /// <summary>
    /// Finds the transform the popup sits under, as the root of its surface applies it to the content, so the content shows as large and as turned as the popup
    /// would inside its parent. A popup in an opaque window keeps only the scale, because the window stays aligned with the screen.
    /// </summary>
    /// <returns>The matrix.</returns>
    private Matrix ComputeRootMatrix()
    {
        // The layout and render transforms of the collapsed popup itself do not reach the transforms of its visual, so they are taken here.
        var matrix = LayoutTransform.Value * (RenderTransform?.Value ?? Matrix.Identity);
        var parent = ParentVisual;
        if (parent is not null)
        {
            matrix *= GetMatrix(parent.TransformToAncestor(GetTopVisual(parent)));
        }

        if (!AllowsTransparency)
        {
            // The sides of a unit square show how much the transform scales.
            var unitX = matrix.Transform(new Vector(1.0, 0.0));
            var unitY = matrix.Transform(new Vector(0.0, 1.0));
            if (!(unitX.Length > 0) || !(unitY.Length > 0))
            {
                return Matrix.Identity;
            }

            matrix = Matrix.Identity;
            matrix.Scale(unitX.Length, unitY.Length);
            return matrix;
        }

        // The surface has its own mirror, so the one of an ancestor that flows right to left is taken back.
        if (parent is not null && (FlowDirection)parent.GetValue(FlowDirectionProperty)! == FlowDirection.RightToLeft)
        {
            matrix.Scale(-1.0, 1.0);
        }

        return matrix;
    }

    /// <summary>Gives the root of the surface the transform the popup sits under.</summary>
    private void UpdateRootTransform()
    {
        if (_popupRoot is not { } root)
        {
            return;
        }

        var matrix = ComputeRootMatrix();
        if (matrix == _rootMatrix)
        {
            return;
        }

        _rootMatrix = matrix;
        root.LayoutTransform = matrix.IsIdentity ? Transform.Identity : new MatrixTransform(matrix);
    }
}

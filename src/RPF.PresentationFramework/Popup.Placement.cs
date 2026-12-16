// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs.
using System.Windows.Media;

namespace System.Windows.Controls.Primitives;

/// <content>Finds where the surface of the popup goes: the points of the target and of the child, and the search over their combinations.</content>
public partial class Popup
{
    /// <summary>The message of a work area that has no usable extent.</summary>
    private const string EmptyWorkAreaMessage = "Popup placement requires finite geometry and a nonempty work area.";

    /// <summary>Stores whether this popup, rather than the popup it opens from, has had to drop the other way, and which way.</summary>
    private bool? _dropOpposite;

    /// <summary>Stores whether the popup hangs on the right of the point of its target it was lined up with.</summary>
    private bool _animateFromRight;

    /// <summary>Stores whether the popup hangs below the point of its target it was lined up with.</summary>
    private bool _animateFromBottom;

    /// <summary>Stores the rectangle of the pointer that mouse placement uses until the surface closes.</summary>
    private Rect? _mouseRectangle;

    /// <summary>Stores the position the surface had, which stays when a custom placement offers no candidate.</summary>
    private Point _lastPosition;

    /// <summary>Stores the size the child asked for when the surface was last placed.</summary>
    private Size _placedWantedSize;

    /// <summary>Stores whether the surface is being placed, so the layout it causes does not place it again.</summary>
    private bool _placing;

    /// <summary>
    /// Gets or sets whether left and right placements drop the other way than they usually do. This happens when a popup hit the edge of
    /// the screen and had to flip, and the popups that open from it have to continue in that direction.
    /// </summary>
    internal bool DropOpposite
    {
        get
        {
            for (var popup = this; popup is not null; popup = GetParentPopup(popup))
            {
                if (popup._dropOpposite is { } value)
                {
                    return value;
                }
            }

            return false;
        }

        set => _dropOpposite = value;
    }

    /// <summary>Places an open surface again, for example after its target moved or the content of the child changed its size.</summary>
    internal void Reposition()
    {
        if (IsOpen && _window is not null)
        {
            PositionSurface();
        }
    }

    /// <summary>Finds the popup whose surface holds a popup.</summary>
    /// <param name="popup">The popup.</param>
    /// <returns>The popup that shows the window the popup is in, or null when that window is no surface of a popup.</returns>
    private static Popup? GetParentPopup(Popup popup) => FindWindow(popup)?.Parent as Popup;

    /// <summary>Rounds a position to whole device pixels of the owner, as WPF rounds the position of the window.</summary>
    /// <param name="owner">The window the popup is placed in.</param>
    /// <param name="position">The position in the coordinates of the host.</param>
    /// <returns>The rounded position.</returns>
    private static Point RoundToPixels(Window owner, Point position)
    {
        var dpi = VisualTreeHelper.GetDpi(owner);
        var scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1;
        var scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1;
        return new(Math.Round(position.X * scaleX, MidpointRounding.AwayFromZero) / scaleX, Math.Round(position.Y * scaleY, MidpointRounding.AwayFromZero) / scaleY);
    }

    /// <summary>Finds the rectangle of the cursor image below and to the right of its hot spot, with a margin of one unit above and below.</summary>
    /// <param name="pointer">The position of the pointer.</param>
    /// <param name="geometry">The owner's desktop geometry, which knows the size of the cursor.</param>
    /// <returns>The rectangle.</returns>
    private static Rect GetCursorRectangle(Point pointer, RPF.Presentation.IPopupWindowHost geometry)
    {
        var size = new Size(DefaultCursorSize, DefaultCursorSize);
        var hotSpot = default(Point);
        if (geometry.TryGetCursorSize(out var found, out var foundHotSpot))
        {
            size = found;
            hotSpot = foundHotSpot;
        }

        return new(pointer.X, pointer.Y - CursorMargin, Math.Max(0, size.Width - hotSpot.X), Math.Max(0, size.Height - hotSpot.Y + CursorMargin + CursorMargin));
    }

    /// <summary>Moves the points of a child by the render transform of the child, which moves its corners inside the surface.</summary>
    /// <param name="points">The points of the child.</param>
    /// <param name="child">The child.</param>
    /// <param name="local">The size of the child before the root transform of the surface, which stands for its render size before its first arrange.</param>
    /// <returns>The moved points.</returns>
    private static PopupInterestPoints ApplyRenderTransform(in PopupInterestPoints points, UIElement child, Size local)
    {
        var render = GetRenderMatrix(child, child.RenderSize is { Width: > 0, Height: > 0 } rendered ? rendered : local);
        return render.IsIdentity ? points : points.Map(new MatrixTransform(render), default);
    }

    /// <summary>Moves the points of a child by the root transform of the surface, which scales or turns everything inside it; the surface takes the bounding box of the result.</summary>
    /// <param name="points">The points of the child.</param>
    /// <param name="local">The size of the child before the transform.</param>
    /// <param name="matrix">The transform of the root of the surface.</param>
    /// <returns>The moved points.</returns>
    private static PopupInterestPoints ApplyRootMatrix(in PopupInterestPoints points, Size local, Matrix matrix)
    {
        var bounds = Rect.Transform(new(local), matrix);
        matrix.Translate(-bounds.X, -bounds.Y);
        return points.Map(new MatrixTransform(matrix), default);
    }

    /// <summary>Gets the matrix a render transform applies around its origin.</summary>
    /// <param name="element">The element with the render transform.</param>
    /// <param name="size">The size of the element.</param>
    /// <returns>The matrix; the identity when there is no render transform.</returns>
    private static Matrix GetRenderMatrix(UIElement element, Size size)
    {
        if (element.RenderTransform is not { } transform || transform.Value.IsIdentity)
        {
            return Matrix.Identity;
        }

        var origin = element.RenderTransformOrigin;
        var matrix = Matrix.Identity;
        matrix.Translate(-origin.X * size.Width, -origin.Y * size.Height);
        matrix *= transform.Value;
        matrix.Translate(origin.X * size.Width, origin.Y * size.Height);
        return matrix;
    }

    /// <summary>Tells whether the popup is placed relative to a target of its own tree.</summary>
    /// <param name="mode">The placement mode.</param>
    /// <param name="reference">The placement target or the element the popup sits in.</param>
    /// <returns>Whether the placement rectangle is relative to the reference.</returns>
    private static bool IsRelativeToReference(PlacementMode mode, UIElement? reference) => reference is not null && !PopupPlacement.IsAbsolute(mode);

    /// <summary>Tells whether a work area is finite and at least one unit wide and high.</summary>
    /// <param name="area">The work area.</param>
    /// <returns>Whether popups can be placed in it.</returns>
    private static bool IsUsableWorkArea(Rect area) =>
        double.IsFinite(area.X) && double.IsFinite(area.Y) && double.IsFinite(area.Width) && double.IsFinite(area.Height) && area.Width >= 1 && area.Height >= 1;

    /// <summary>Maps points of the target to the coordinates of the host, through the transforms between the target and its window.</summary>
    /// <param name="points">The points in the space of the target.</param>
    /// <param name="reference">The target.</param>
    /// <param name="origin">The position of the client area of the owner.</param>
    /// <returns>The points in the coordinates of the host.</returns>
    private static PopupInterestPoints MapToScreen(in PopupInterestPoints points, UIElement reference, Point origin)
    {
        var (x, y) = origin;
        if (FindWindow(reference) is { } window)
        {
            return points.Map(reference.TransformToAncestor(window), new(x, y));
        }

        // A target that is in no window is placed by the layout offsets of its visuals, relative to the client area of the owner.
        for (Visual? current = reference; current is not null; current = current.ParentVisual)
        {
            x += current.Bounds.X;
            y += current.Bounds.Y;
        }

        return points.Map(Transform.Identity, new(x, y));
    }

    /// <summary>Asks the host where the system reports the pointer.</summary>
    /// <param name="geometry">The owner's desktop geometry.</param>
    /// <returns>The position, or null when the host does not report it.</returns>
    private static Point? ReadSystemPointer(RPF.Presentation.IPopupWindowHost geometry) => geometry.TryGetPointerPosition(out var position) ? position : null;

    /// <summary>Gets the element the popup is placed relative to: its placement target, else the element it sits in.</summary>
    /// <returns>The reference element, or null when the placement rectangle is in screen coordinates.</returns>
    private UIElement? GetPlacementReference()
    {
        if (PlacementTarget is { } target)
        {
            return target;
        }

        for (var visual = ParentVisual; visual is not null; visual = visual.ParentVisual)
        {
            if (visual is UIElement element)
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Forgets what a former presentation of the surface decided: the flip of left and right placements and the mouse position.</summary>
    private void ResetPlacementState()
    {
        _dropOpposite = null;
        _mouseRectangle = null;
        _lastPosition = default;
        _placedWantedSize = default;
    }

    /// <summary>Measures the child against the largest size the surface may take and remembers what the child asked for.</summary>
    /// <param name="limit">The largest size of the surface.</param>
    /// <returns>The size the root asks for.</returns>
    private Size MeasureAgainst(Size limit)
    {
        if (_popupRoot is not { } root)
        {
            return default;
        }

        root.Limit = limit;
        MeasureChild(limit);
        _placedWantedSize = root.WantedSize;
        return MeasuredSize;
    }

    /// <summary>
    /// Finds the screen and the target, and measures the child against the screen. The first measure applies the template of the child, whose triggers can change
    /// the placement of the popup, so the screen and the target are found again until they stay as they are.
    /// </summary>
    /// <param name="geometry">The owner's desktop geometry.</param>
    /// <param name="constrained">Whether the host places surfaces in screen coordinates, so that the screen limits the size.</param>
    /// <returns>The placement mode, the points of the target, the screen and the size of the surface.</returns>
    private PopupSurfaceFit FitToScreen(RPF.Presentation.IPopupWindowHost geometry, bool constrained)
    {
        PopupSurfaceFit fit = default;
        for (var pass = 0; pass < MeasurePassLimit; pass++)
        {
            var mode = PlacementInternal;
            var reference = GetPlacementReference();
            var target = GetTargetInterestPoints(mode, reference, geometry);
            var area = constrained ? GetScreenBounds(geometry, target) : default;
            if (constrained && !IsUsableWorkArea(area))
            {
                throw new InvalidOperationException(EmptyWorkAreaMessage);
            }

            var limit = constrained ? area.Size : new Size(PopupPlacement.MaximumDimension, PopupPlacement.MaximumDimension);
            UpdateRootTransform();
            var desired = MeasureAgainst(limit);
            var size = new Size(Math.Clamp(desired.Width, 1, limit.Width), Math.Clamp(desired.Height, 1, limit.Height));
            fit = new(mode, reference, target, area, size);
            if (mode == PlacementInternal && target == GetTargetInterestPoints(mode, reference, geometry))
            {
                break;
            }
        }

        return fit;
    }

    /// <summary>Measures the child and finds the rectangle of the surface in the coordinates of the host.</summary>
    /// <param name="owner">The window the popup is placed in.</param>
    /// <returns>False when the popup was closed while it was placed, by its custom placement callback; true otherwise.</returns>
    private bool CalculateBounds(Window owner)
    {
        var geometry = (RPF.Presentation.IPopupWindowHost)owner.NativeHost!;
        var constrained = geometry.CoordinateSpace != RPF.Presentation.PopupCoordinateSpace.OwnerClient;
        var (mode, reference, target, area, size) = FitToScreen(geometry, constrained);
        var options = GetPlacementOptions();
        var custom = mode == PlacementMode.Custom ? GetCustomPlacements(size, target.GetBounds().Size) : null;
        if (_window is null)
        {
            // The callback closed the popup.
            return false;
        }

        var request = new PopupPlacementRequest(mode, target, GetChildInterestPoints(mode, reference, size), size, constrained ? area : null, options, custom, _lastPosition);
        var result = PopupPlacement.Place(request);
        var position = RoundToPixels(owner, result.Position);
        _lastPosition = position;
        _animateFromRight = result.AnimateFromRight;
        _animateFromBottom = result.AnimateFromBottom;
        if (result.DropOpposite != DropOpposite)
        {
            DropOpposite = result.DropOpposite;
        }

        PresentationBounds = new(position.X, position.Y, size.Width, size.Height);
        return true;
    }

    /// <summary>Reads the settings that change how the popup is placed.</summary>
    /// <returns>The options.</returns>
    private PopupPlacementOptions GetPlacementOptions()
    {
        var options = PopupPlacementOptions.None;
        if (AllowsTransparency)
        {
            options |= PopupPlacementOptions.Transparent;
        }

        if (SystemParameters.MenuDropAlignment)
        {
            options |= PopupPlacementOptions.DropFromRight;
        }

        return DropOpposite ? options | PopupPlacementOptions.DropOpposite : options;
    }

    /// <summary>Asks the callback of a custom placement for its candidates.</summary>
    /// <param name="popupSize">The size of the popup.</param>
    /// <param name="targetSize">The size of the placement target.</param>
    /// <returns>The candidates, or null when there is no callback.</returns>
    private CustomPopupPlacement[]? GetCustomPlacements(Size popupSize, Size targetSize)
    {
        if (CustomPopupPlacementCallback is not { } callback)
        {
            return null;
        }

        var placements = callback(popupSize, targetSize, new(HorizontalOffset, VerticalOffset));
        PopupPlacement.ValidateCustom(placements);
        return placements;
    }

    /// <summary>Finds the points of the placement rectangle in the coordinates of the host.</summary>
    /// <param name="mode">The placement mode.</param>
    /// <param name="reference">The placement target or the element the popup sits in.</param>
    /// <param name="geometry">The owner's desktop geometry.</param>
    /// <returns>The points, offset by the horizontal and vertical offsets of the popup.</returns>
    private PopupInterestPoints GetTargetInterestPoints(PlacementMode mode, UIElement? reference, RPF.Presentation.IPopupWindowHost geometry)
    {
        var offset = new Vector(HorizontalOffset, VerticalOffset);
        var rectangle = PlacementRectangle;
        if (!IsRelativeToReference(mode, reference))
        {
            // The rectangle is already in the coordinates of the host. The pointer rectangle stays the same until the surface closes.
            if (mode is PlacementMode.Mouse or PlacementMode.MousePoint)
            {
                rectangle = GetMouseRectangle(mode, geometry);
            }
            else if (rectangle.IsEmpty)
            {
                rectangle = default;
            }

            rectangle.Offset(offset);
            return PopupInterestPoints.FromRect(rectangle);
        }

        // With no rectangle, the bounds of the target stand for it; for relative placement its top left corner.
        if (rectangle.IsEmpty)
        {
            rectangle = mode is PlacementMode.Relative or PlacementMode.RelativePoint ? default : new(0, 0, reference!.RenderSize.Width, reference.RenderSize.Height);
        }

        rectangle.Offset(offset);
        return MapToScreen(PopupInterestPoints.FromRect(rectangle), reference!, geometry.ClientOrigin);
    }

    /// <summary>Gets the rectangle of the pointer, taking the position of the pointer when the surface is first placed.</summary>
    /// <param name="mode">Mouse or mouse point placement.</param>
    /// <param name="geometry">The owner's desktop geometry, which knows the size of the cursor.</param>
    /// <returns>The rectangle that stands for the pointer.</returns>
    private Rect GetMouseRectangle(PlacementMode mode, RPF.Presentation.IPopupWindowHost geometry)
    {
        if (_mouseRectangle is { } known)
        {
            return known;
        }

        var pointer = ReadSystemPointer(geometry) ?? RPF.Presentation.PopupPresentationRuntime.GetPointer()
            ?? throw new NotSupportedException("Mouse placement requires a pointer coordinate reported by the presentation host.");
        var rectangle = mode == PlacementMode.Mouse ? GetCursorRectangle(pointer, geometry) : new(pointer.X, pointer.Y, 0, 0);
        _mouseRectangle = rectangle;
        return rectangle;
    }

    /// <summary>Finds the points of the child in the space of the surface.</summary>
    /// <param name="mode">The placement mode.</param>
    /// <param name="reference">The placement target or the element the popup sits in.</param>
    /// <param name="size">The size of the surface.</param>
    /// <returns>The points of the child.</returns>
    private PopupInterestPoints GetChildInterestPoints(PlacementMode mode, UIElement? reference, Size size)
    {
        var rooted = !_rootMatrix.IsIdentity && _popupRoot is not null;
        var local = rooted ? _popupRoot!.WantedSize : size;
        var points = PopupInterestPoints.FromRect(new(local));
        if (Child is not { } child)
        {
            return points;
        }

        // A child that flows the other way than the root of the surface is mirrored in it.
        if (child is FrameworkElement element && FrameworkElement.ShouldApplyMirrorTransform(element))
        {
            points = points.SwapSides();
        }

        points = ApplyRenderTransform(points, child, local);

        // When the flow direction differs between the child and the target, the child is treated as if it were flipped.
        if (IsRelativeToReference(mode, reference) && (FlowDirection)reference!.GetValue(FlowDirectionProperty)! != (FlowDirection)child.GetValue(FlowDirectionProperty)!)
        {
            points = points.SwapSides();
        }

        return rooted ? ApplyRootMatrix(points, local, _rootMatrix) : points;
    }

    /// <summary>Tells whether the window the popup is placed in is shown.</summary>
    /// <returns>True when there is a shown window.</returns>
    private bool HasShownOwner() => (FindWindow(PlacementTarget ?? this) ?? Application.CurrentOrNull?.MainWindow) is { IsVisible: true };

    /// <summary>Places the surface again when the size the child asks for changed since it was placed.</summary>
    /// <param name="sender">The root of the surface.</param>
    /// <param name="args">The layout event.</param>
    private void HandleRootLayoutUpdated(object? sender, EventArgs args)
    {
        // The root measures the child against the largest size of the surface whatever its window offers, so the size the child asks
        // for is read here without a measure: a measure in this handler would make the layout it reports run again.
        if (_placing || _window is null || _popupRoot is not { } root || Child is null || root.Limit == default || root.WantedSize == _placedWantedSize)
        {
            return;
        }

        // The target can leave its window before the popup is told; there is nothing to place the surface against then.
        if (!HasShownOwner())
        {
            return;
        }

        _placing = true;
        try
        {
            PositionSurface();
        }
        finally
        {
            _placing = false;
        }
    }
}

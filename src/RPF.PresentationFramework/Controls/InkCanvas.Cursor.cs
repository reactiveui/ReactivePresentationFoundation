// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/InkCanvas.cs.
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>The cursors of the <see cref="InkCanvas"/>, which show the pen, the eraser or the selection handle that is in use.</summary>
public partial class InkCanvas
{
    /// <summary>The cursor that shows the tip of the pen, until the tip or the canvas changes.</summary>
    private Cursor? _penCursor;

    /// <summary>The drawing attributes that the pen cursor was made for.</summary>
    private DrawingAttributes? _penCursorAttributes;

    /// <summary>The cursor that shows the point eraser, until the shape or the canvas changes.</summary>
    private Cursor? _pointEraserCursor;

    /// <summary>The description of the eraser that the point eraser cursor was made for, which is the type, the extent and the rotation.</summary>
    private (Type Type, double Width, double Height, double Rotation) _pointEraserCursorShape;

    /// <summary>The transform of the canvas that the cursors were made for.</summary>
    private Matrix _cursorTransform;

    /// <summary>The scale of the display that the cursors were made for.</summary>
    private DpiScale _cursorDpi;

    /// <summary>The flow direction that the cursors were made for.</summary>
    private FlowDirection _cursorFlowDirection;

    /// <summary>
    /// Makes the cursors again when a transform of the canvas or its flow direction changes, as WPF does, including a change inside a transform that is kept, which the
    /// transform reports as a change of the property that holds it. A transform that is animated changes on every frame, so it is left to the check of the transform that the
    /// cursor query makes, which keeps the cursor from being made a thousand times.
    /// </summary>
    /// <param name="e">The data of the change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!e.IsValueChange && !IsChangeInsideFreezable(e))
        {
            return;
        }

        if (e.Property == RenderTransformProperty || e.Property == LayoutTransformProperty)
        {
            if (!TransformHasAnimatedProperties(e.NewValue as Transform))
            {
                InvalidateCursors();
            }
        }
        else if (e.Property == FlowDirectionProperty)
        {
            InvalidateCursors();
        }
    }

    /// <summary>Determines whether a property change reports a change inside the freezable that the property holds, which is the same instance as before.</summary>
    /// <param name="e">The data of the change.</param>
    /// <returns><see langword="true"/> when the value was not replaced but changed inside.</returns>
    private static bool IsChangeInsideFreezable(DependencyPropertyChangedEventArgs e) => e.NewValue is Freezable && ReferenceEquals(e.OldValue, e.NewValue);

    /// <summary>Determines whether a transform, or a transform in a group, has an animated property.</summary>
    /// <param name="transform">The transform, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when something is animated.</returns>
    private static bool TransformHasAnimatedProperties(Transform? transform)
    {
        if (transform is null)
        {
            return false;
        }

        if (transform.HasAnimatedProperties)
        {
            return true;
        }

        if (transform is not TransformGroup group)
        {
            return false;
        }

        for (var index = 0; index < group.Children.Count; index++)
        {
            if (TransformHasAnimatedProperties(group.Children[index]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Supplies the cursor of the active editing mode unless <see cref="UseCustomCursor"/> is set; a handled query is only answered when the cursor is forced.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="e">The event data.</param>
    private static void OnQueryCursorClassHandler(object sender, QueryCursorEventArgs e)
    {
        var canvas = (InkCanvas)sender;
        if (canvas.UseCustomCursor || (e.Handled && !canvas.ForceCursor))
        {
            return;
        }

        var cursor = canvas.GetActiveBehaviorCursor(e);
        if (cursor is null)
        {
            return;
        }

        e.Cursor = cursor;
        e.Handled = true;
    }

    /// <summary>Gets the cursor of the active editing mode.</summary>
    /// <param name="e">The cursor query.</param>
    /// <returns>The cursor, or <see langword="null"/> when the system supplies it.</returns>
    private Cursor? GetActiveBehaviorCursor(QueryCursorEventArgs e)
    {
        var mode = ActiveEditingMode;
        if (mode == InkCanvasEditingMode.None)
        {
            return Cursors.Arrow;
        }

        if (IsInkMode(mode))
        {
            return _session is { Kind: InkCanvasPointerKind.Ink } ? Cursors.None : GetPenCursor();
        }

        return mode == InkCanvasEditingMode.Select ? GetSelectionCursor(e) : GetEraserCursor(mode);
    }

    /// <summary>Gets the cursor that shows the tip of the pen.</summary>
    /// <returns>The cursor.</returns>
    private Cursor GetPenCursor()
    {
        var transform = GetCursorTransform();
        var dpi = GetDpi();
        if (_penCursor is null || _penCursorAttributes != DefaultDrawingAttributes || CursorContextChanged(transform, dpi))
        {
            RememberCursorContext(transform, dpi);
            _penCursorAttributes = DefaultDrawingAttributes.Clone();
            _penCursor = InkCanvasPenCursors.GetPenCursor(_penCursorAttributes, transform, false, FlowDirection == FlowDirection.RightToLeft, dpi);
        }

        return _penCursor;
    }

    /// <summary>Gets the cursor of the erase modes.</summary>
    /// <param name="mode">The erase mode.</param>
    /// <returns>The cursor.</returns>
    private Cursor GetEraserCursor(InkCanvasEditingMode mode)
    {
        if (mode != InkCanvasEditingMode.EraseByPoint)
        {
            return InkCanvasPenCursors.GetStrokeEraserCursor();
        }

        var transform = GetCursorTransform();
        var dpi = GetDpi();
        var shape = (_eraserShape.GetType(), _eraserShape.Width, _eraserShape.Height, _eraserShape.Rotation);
        if (_pointEraserCursor is null || _pointEraserCursorShape != shape || CursorContextChanged(transform, dpi))
        {
            RememberCursorContext(transform, dpi);
            _pointEraserCursorShape = shape;
            _pointEraserCursor = InkCanvasPenCursors.GetPointEraserCursor(_eraserShape, transform, dpi);
        }

        return _pointEraserCursor;
    }

    /// <summary>Gets the cursor of the select mode: the cross while a lasso is drawn, the handle that is dragged, or the handle under the pointer.</summary>
    /// <param name="e">The cursor query, which tells where the mouse is.</param>
    /// <returns>The cursor, or <see langword="null"/> when the pointer is not over the selection.</returns>
    private Cursor? GetSelectionCursor(QueryCursorEventArgs e)
    {
        var rightToLeft = FlowDirection == FlowDirection.RightToLeft;
        if (_session is { } session)
        {
            return session.Kind switch
            {
                InkCanvasPointerKind.Move => InkCanvasPenCursors.GetSelectionCursor(InkCanvasSelectionHitResult.Selection, rightToLeft),
                InkCanvasPointerKind.Resize => InkCanvasPenCursors.GetSelectionCursor(session.Handle, rightToLeft),
                _ => Cursors.Cross,
            };
        }

        var hit = HitTestSelection(e.GetPosition(this));
        return hit == InkCanvasSelectionHitResult.None ? null : InkCanvasPenCursors.GetSelectionCursor(hit, rightToLeft);
    }

    /// <summary>Gets the transform that scales the cursors as it scales the ink, which is the layout transform followed by the render transform without an offset.</summary>
    /// <returns>The transform, or the identity when it cannot be inverted.</returns>
    private Matrix GetCursorTransform()
    {
        var transform = LayoutTransform.Value;
        transform.Append(RenderTransform.Value);
        if (!transform.HasInverse)
        {
            return Matrix.Identity;
        }

        transform.OffsetX = 0;
        transform.OffsetY = 0;
        return transform;
    }

    /// <summary>Determines whether the canvas changed in a way that changes the size or the shape of the cursors.</summary>
    /// <param name="transform">The transform of the canvas.</param>
    /// <param name="dpi">The scale of the display.</param>
    /// <returns><see langword="true"/> when the cursors have to be made again.</returns>
    private bool CursorContextChanged(Matrix transform, DpiScale dpi) =>
        !transform.Equals(_cursorTransform) || !dpi.Equals(_cursorDpi) || FlowDirection != _cursorFlowDirection;

    /// <summary>Drops the cursors that were made and asks for the cursor to be queried again.</summary>
    private void InvalidateCursors()
    {
        _penCursor = null;
        _pointEraserCursor = null;
        UpdateCursor();
    }

    /// <summary>Remembers the state of the canvas that the cursors are made for.</summary>
    /// <param name="transform">The transform of the canvas.</param>
    /// <param name="dpi">The scale of the display.</param>
    private void RememberCursorContext(Matrix transform, DpiScale dpi)
    {
        _cursorTransform = transform;
        _cursorDpi = dpi;
        _cursorFlowDirection = FlowDirection;
        _penCursor = null;
        _pointEraserCursor = null;
    }
}

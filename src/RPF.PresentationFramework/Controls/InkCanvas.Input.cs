// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Ink;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Stylus, touch and mouse input handling of the <see cref="InkCanvas"/>.</summary>
public partial class InkCanvas
{
    /// <summary>The percentage of a stroke or element that must be inside the lasso to be selected.</summary>
    private const int LassoPercentage = 80;

    /// <summary>The factor that converts a ratio to a percentage.</summary>
    private const int PercentScale = 100;

    /// <summary>The number of points a lasso needs to enclose an area.</summary>
    private const int MinimumLassoPoints = 3;

    /// <summary>Gets a value indicating whether a stylus or the mouse is editing the canvas, which is the case from the first point of an interaction until it ends.</summary>
    internal bool UserIsEditing => _session is not null;

    /// <summary>Adds a collected stroke, or raises the gesture event when the stroke is a gesture.</summary>
    /// <param name="stroke">The collected stroke.</param>
    internal void RaiseGestureOrStrokeCollected(Stroke stroke)
    {
        var addStroke = true;
        try
        {
            var mode = ActiveEditingMode;
            if (mode is InkCanvasEditingMode.GestureOnly or InkCanvasEditingMode.InkAndGesture && IsGestureRecognizerAvailable && TryRaiseGesture(stroke))
            {
                addStroke = false;
                return;
            }

            addStroke = false;
            if (mode is InkCanvasEditingMode.Ink or InkCanvasEditingMode.InkAndGesture)
            {
                Strokes.Add(stroke);
                OnStrokeCollected(new(stroke));
            }
        }
        finally
        {
            if (addStroke)
            {
                Strokes.Add(stroke);
            }
        }
    }

    /// <summary>Abandons the current interaction.</summary>
    internal void CancelSession()
    {
        if (_session is null)
        {
            return;
        }

        _session = null;
        RefreshOverlay();
    }

    /// <summary>Applies the editing mode of the coordinator as the active editing mode and raises the change event when it differs.</summary>
    internal void RaiseActiveEditingModeChanged()
    {
        var mode = _editingCoordinator.ActiveEditingMode;
        if (mode == ActiveEditingMode)
        {
            return;
        }

        SetValue(ActiveEditingModePropertyKey, mode);
    }

    /// <summary>Asks for the cursor to be queried again when the mouse is over the canvas.</summary>
    internal void UpdateCursor()
    {
        if (!IsMouseOver)
        {
            return;
        }

        Mouse.UpdateCursor();
    }

    /// <summary>Feeds points of the stylus or the mouse to the interaction of the active editing mode, which starts with the first points.</summary>
    /// <param name="stylusPoints">The points relative to the canvas.</param>
    /// <param name="fromStylus">Whether the points come from a stylus; otherwise they come from the mouse.</param>
    internal void AddStylusPoints(StylusPointCollection stylusPoints, bool fromStylus)
    {
        if (stylusPoints.Count == 0)
        {
            return;
        }

        var first = 0;
        if (_session is null)
        {
            if (!BeginSession(stylusPoints[0], stylusPoints.Description, fromStylus))
            {
                return;
            }

            first = 1;
            if (_session!.Kind == InkCanvasPointerKind.Ink)
            {
                ResetDynamicRendererIfFlagged(stylusPoints);
            }
        }

        for (var index = first; index < stylusPoints.Count; index++)
        {
            ContinueSession(stylusPoints[index]);
        }

        RefreshOverlay();
    }

    /// <summary>Ends the interaction and applies it, or discards it.</summary>
    /// <param name="commit">Whether to apply what was collected.</param>
    internal void CommitSession(bool commit)
    {
        var session = _session;
        if (session is null)
        {
            return;
        }

        _session = null;
        if (commit)
        {
            FinishSession(session);
            return;
        }

        RefreshOverlay();
    }

    /// <summary>Hands the press of a stylus or the mouse to the editing coordinator.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="e">The event data.</param>
    private static void OnDeviceDown(object sender, StylusDownEventArgs e) => ((InkCanvas)sender)._editingCoordinator.OnDeviceDown(e);

    /// <summary>Hands the press of a stylus or the mouse to the editing coordinator.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="e">The event data.</param>
    private static void OnDeviceDown(object sender, MouseButtonEventArgs e) => ((InkCanvas)sender)._editingCoordinator.OnDeviceDown(e);

    /// <summary>Hands the release of a stylus or the mouse to the editing coordinator.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="e">The event data.</param>
    private static void OnDeviceUp(object sender, StylusEventArgs e) => ((InkCanvas)sender)._editingCoordinator.OnDeviceUp(e);

    /// <summary>Hands the release of a stylus or the mouse to the editing coordinator.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="e">The event data.</param>
    private static void OnDeviceUp(object sender, MouseButtonEventArgs e) => ((InkCanvas)sender)._editingCoordinator.OnDeviceUp(e);

    /// <summary>Gets the bounding rectangle of points.</summary>
    /// <param name="points">The points.</param>
    /// <returns>The bounds, or <see cref="Rect.Empty"/> when there are no points.</returns>
    private static Rect GetBounds(List<Point> points)
    {
        var bounds = Rect.Empty;
        foreach (var point in points)
        {
            bounds.Union(point);
        }

        return bounds;
    }

    /// <summary>Determines whether most of an element lies within a rectangle.</summary>
    /// <param name="element">The element bounds.</param>
    /// <param name="region">The region.</param>
    /// <returns><see langword="true"/> when the overlap reaches the lasso percentage.</returns>
    private static bool IsMostlyWithin(Rect element, Rect region)
    {
        var overlap = Rect.Intersect(element, region);
        if (overlap.IsEmpty || element.Width * element.Height <= 0)
        {
            return false;
        }

        return overlap.Width * overlap.Height * PercentScale >= element.Width * element.Height * LassoPercentage;
    }

    /// <summary>Gets the bounds previewed by the current interaction.</summary>
    /// <returns>The preview bounds, or <see cref="Rect.Empty"/>.</returns>
    private Rect GetPreviewBounds()
    {
        var session = _session;
        return session?.Kind switch
        {
            InkCanvasPointerKind.Move => InkCanvasSelectionGeometry.Move(session.OriginalBounds, session.Current - session.Start),
            InkCanvasPointerKind.Resize => InkCanvasSelectionGeometry.Resize(session.OriginalBounds, session.Handle, session.Current),
            InkCanvasPointerKind.Lasso => GetBounds(session.Points),
            _ => Rect.Empty,
        };
    }

    /// <summary>Gets the stroke previewed while collecting; the ink of a stylus is previewed by the dynamic renderer instead.</summary>
    /// <returns>The stroke, or <see langword="null"/>.</returns>
    private Stroke? GetPreviewStroke() => _session is { Kind: InkCanvasPointerKind.Ink, FromStylus: false, StylusPoints: { } points }
        ? new Stroke(points.Clone(), DefaultDrawingAttributes)
        : null;

    /// <summary>Starts an interaction.</summary>
    /// <param name="first">The first point of the interaction.</param>
    /// <param name="description">The description of the points.</param>
    /// <param name="fromStylus">Whether the point comes from a stylus; otherwise it comes from the mouse.</param>
    /// <returns><see langword="true"/> when the mode handles pointer input.</returns>
    private bool BeginSession(StylusPoint first, StylusPointDescription description, bool fromStylus)
    {
        var point = new Point(first.X, first.Y);
        _session = ActiveEditingMode switch
        {
            InkCanvasEditingMode.Ink or InkCanvasEditingMode.GestureOnly or InkCanvasEditingMode.InkAndGesture =>
                new InkCanvasPointerSession(InkCanvasPointerKind.Ink, point) { FromStylus = fromStylus, StylusPoints = new(description) { first } },
            InkCanvasEditingMode.EraseByPoint or InkCanvasEditingMode.EraseByStroke =>
                new InkCanvasPointerSession(InkCanvasPointerKind.Erase, point) { FromStylus = fromStylus },
            InkCanvasEditingMode.Select => CreateSelectSession(point),
            _ => null,
        };

        if (_session is null)
        {
            return false;
        }

        if (_session.Kind == InkCanvasPointerKind.Erase)
        {
            EraseAlong([point]);
        }

        RefreshOverlay();
        return true;
    }

    /// <summary>Creates the interaction for a press in the select mode.</summary>
    /// <param name="point">The pointer position.</param>
    /// <returns>A move, resize or lasso interaction.</returns>
    private InkCanvasPointerSession CreateSelectSession(Point point)
    {
        var bounds = GetSelectionBounds();
        var hit = InkCanvasSelectionGeometry.HitTest(bounds, point);
        if (hit == InkCanvasSelectionHitResult.Selection && MoveEnabled)
        {
            return new(InkCanvasPointerKind.Move, point) { OriginalBounds = bounds };
        }

        return hit is not (InkCanvasSelectionHitResult.None or InkCanvasSelectionHitResult.Selection) && ResizeEnabled
            ? new(InkCanvasPointerKind.Resize, point) { OriginalBounds = bounds, Handle = hit }
            : new(InkCanvasPointerKind.Lasso, point);
    }

    /// <summary>Records a pointer position for the current interaction.</summary>
    /// <param name="stylusPoint">The pointer position with its pressure.</param>
    private void ContinueSession(StylusPoint stylusPoint)
    {
        var session = _session;
        if (session is null)
        {
            return;
        }

        var point = new Point(stylusPoint.X, stylusPoint.Y);
        if (session.Kind == InkCanvasPointerKind.Erase)
        {
            var previous = session.Current;
            session.Points.Clear();
            session.Points.Add(point);
            EraseAlong([previous, point]);
        }
        else
        {
            session.Points.Add(point);
            session.StylusPoints?.Add(stylusPoint);
        }
    }

    /// <summary>Applies a completed interaction.</summary>
    /// <param name="session">The interaction.</param>
    private void FinishSession(InkCanvasPointerSession session)
    {
        if (session.Kind == InkCanvasPointerKind.Ink)
        {
            RaiseGestureOrStrokeCollected(new(session.StylusPoints ?? new StylusPointCollection(session.Points), DefaultDrawingAttributes.Clone()));
        }
        else if (session.Kind == InkCanvasPointerKind.Lasso)
        {
            SelectWithinLasso(session.Points);
        }
        else if (session.Kind == InkCanvasPointerKind.Move)
        {
            MoveSelection(session.Current - session.Start);
        }
        else if (session.Kind == InkCanvasPointerKind.Resize)
        {
            ResizeSelection(InkCanvasSelectionGeometry.Resize(session.OriginalBounds, session.Handle, session.Current));
        }

        RefreshOverlay();
    }

    /// <summary>Selects the strokes and elements enclosed by a lasso.</summary>
    /// <param name="lasso">The lasso points.</param>
    private void SelectWithinLasso(List<Point> lasso)
    {
        var strokes = lasso.Count >= MinimumLassoPoints ? Strokes.HitTest(lasso, LassoPercentage) : [];
        List<UIElement> elements = [];
        var lassoBounds = GetBounds(lasso);
        if (lasso.Count >= MinimumLassoPoints)
        {
            foreach (UIElement element in _innerCanvas.InternalChildren)
            {
                if (IsMostlyWithin(InkCanvasSelectionGeometry.GetElementBounds(element), lassoBounds))
                {
                    elements.Add(element);
                }
            }
        }

        ChangeSelection(strokes, elements);
    }

    /// <summary>Erases the strokes touched by the eraser along a path, and raises the erasing and erased events for each stroke.</summary>
    /// <param name="path">The eraser path.</param>
    private void EraseAlong(List<Point> path)
    {
        foreach (var stroke in Strokes.HitTest(path, EraserShape))
        {
            var args = new InkCanvasStrokeErasingEventArgs(stroke);
            OnStrokeErasing(args);
            if (args.Cancel)
            {
                continue;
            }

            if (Strokes.Contains(stroke))
            {
                EraseStroke(stroke, path);
            }

            OnStrokeErased(new(StrokeErasedEvent, this));
        }
    }

    /// <summary>Removes a stroke, or the parts of it that the eraser passed over.</summary>
    /// <param name="stroke">The stroke that was hit.</param>
    /// <param name="path">The eraser path.</param>
    private void EraseStroke(Stroke stroke, List<Point> path)
    {
        var remaining = ActiveEditingMode == InkCanvasEditingMode.EraseByStroke ? new StrokeCollection() : stroke.GetEraseResult(path, EraserShape);
        if (remaining.Count > 0)
        {
            Strokes.Replace(stroke, remaining);
            return;
        }

        _ = Strokes.Remove(stroke);
    }

    /// <summary>Raises the gesture event for a stroke when it is recognized as a gesture.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <returns><see langword="true"/> when the stroke was consumed as a gesture.</returns>
    private bool TryRaiseGesture(Stroke stroke)
    {
        StrokeCollection strokes = [stroke];
        var results = (_gestureRecognizer ??= new GestureRecognizer()).Recognize(strokes);
        if (results.Count == 0)
        {
            return false;
        }

        var args = new InkCanvasGestureEventArgs(strokes, results) { Cancel = results[0].ApplicationGesture == ApplicationGesture.NoGesture };
        OnGesture(args);
        return !args.Cancel;
    }
}

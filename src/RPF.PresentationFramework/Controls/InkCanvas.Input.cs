// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Ink;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Mouse input handling of the <see cref="InkCanvas"/>.</summary>
public partial class InkCanvas
{
    /// <summary>The percentage of a stroke or element that must be inside the lasso to be selected.</summary>
    private const int LassoPercentage = 80;

    /// <summary>The factor that converts a ratio to a percentage.</summary>
    private const int PercentScale = 100;

    /// <summary>The number of points a lasso needs to enclose an area.</summary>
    private const int MinimumLassoPoints = 3;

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

    /// <summary>Starts an interaction depending on the active editing mode.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (e.Handled || _session is not null || !BeginSession(e.GetPosition(this)))
        {
            return;
        }

        _ = CaptureMouse();
        e.Handled = true;
    }

    /// <summary>Continues the interaction.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_session is null)
        {
            return;
        }

        ContinueSession(e.GetPosition(this));
        e.Handled = true;
    }

    /// <summary>Completes the interaction.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (_session is null)
        {
            return;
        }

        ContinueSession(e.GetPosition(this));
        var session = _session;
        _session = null;
        FinishSession(session);
        ReleaseMouseCapture();
        e.Handled = true;
    }

    /// <summary>Abandons the interaction when the mouse capture is lost.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        CancelSession();
    }

    /// <summary>Supplies a cursor for the drawing modes unless <see cref="UseCustomCursor"/> is set; a handled query is only answered when the cursor is forced.</summary>
    /// <param name="sender">The canvas.</param>
    /// <param name="e">The event data.</param>
    private static void OnQueryCursorClassHandler(object sender, QueryCursorEventArgs e)
    {
        var canvas = (InkCanvas)sender;
        if (canvas.UseCustomCursor || (e.Handled && !canvas.ForceCursor))
        {
            return;
        }

        var cursor = canvas.ActiveEditingMode switch
        {
            InkCanvasEditingMode.Ink or InkCanvasEditingMode.GestureOnly or InkCanvasEditingMode.InkAndGesture => Cursors.Pen,
            InkCanvasEditingMode.EraseByPoint or InkCanvasEditingMode.EraseByStroke => Cursors.Cross,
            _ => null,
        };

        if (cursor is null)
        {
            return;
        }

        e.Cursor = cursor;
        e.Handled = true;
    }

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

    /// <summary>Gets the stroke previewed while collecting.</summary>
    /// <returns>The stroke, or <see langword="null"/>.</returns>
    private Stroke? GetPreviewStroke() => _session is { Kind: InkCanvasPointerKind.Ink } session
        ? new Stroke(new StylusPointCollection(session.Points), DefaultDrawingAttributes)
        : null;

    /// <summary>Starts an interaction.</summary>
    /// <param name="point">The pointer position.</param>
    /// <returns><see langword="true"/> when the mode handles pointer input.</returns>
    private bool BeginSession(Point point)
    {
        _session = ActiveEditingMode switch
        {
            InkCanvasEditingMode.Ink or InkCanvasEditingMode.GestureOnly or InkCanvasEditingMode.InkAndGesture =>
                new InkCanvasPointerSession(InkCanvasPointerKind.Ink, point),
            InkCanvasEditingMode.EraseByPoint or InkCanvasEditingMode.EraseByStroke =>
                new InkCanvasPointerSession(InkCanvasPointerKind.Erase, point),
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
    /// <param name="point">The pointer position.</param>
    private void ContinueSession(Point point)
    {
        var session = _session;
        if (session is null)
        {
            return;
        }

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
        }

        RefreshOverlay();
    }

    /// <summary>Applies a completed interaction.</summary>
    /// <param name="session">The interaction.</param>
    private void FinishSession(InkCanvasPointerSession session)
    {
        if (session.Kind == InkCanvasPointerKind.Ink)
        {
            RaiseGestureOrStrokeCollected(new(new StylusPointCollection(session.Points), DefaultDrawingAttributes.Clone()));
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

    /// <summary>Erases the strokes touched by the eraser along a path.</summary>
    /// <param name="path">The eraser path.</param>
    private void EraseAlong(List<Point> path)
    {
        var erased = false;
        foreach (var stroke in Strokes.HitTest(path, EraserShape))
        {
            var args = new InkCanvasStrokeErasingEventArgs(stroke);
            OnStrokeErasing(args);
            if (args.Cancel)
            {
                continue;
            }

            erased = true;
            if (ActiveEditingMode == InkCanvasEditingMode.EraseByStroke)
            {
                _ = Strokes.Remove(stroke);
            }
            else
            {
                Strokes.Replace(stroke, stroke.GetEraseResult(path, EraserShape));
            }
        }

        if (!erased)
        {
            return;
        }

        OnStrokeErased(new(StrokeErasedEvent, this));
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

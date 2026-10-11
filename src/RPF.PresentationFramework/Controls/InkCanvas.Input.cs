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
    /// <summary>The percentage of a stroke that must be inside the lasso to be selected.</summary>
    private const int LassoPercentage = 80;

    /// <summary>The distance in device independent units within which a tap selects a stroke.</summary>
    private const double TapSelectTolerance = 5;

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

    /// <summary>
    /// Applies a change of the active editing mode to the interaction that is going on, as WPF does in the middle of a stroke. Ink goes on as ink when the new mode
    /// collects ink as well; otherwise it is discarded, and an eraser or a lasso that follows starts with the next point. An eraser keeps what it erased. A lasso is
    /// discarded. The points of ink or of an eraser that became a selection are the first points of the lasso. A moved or resized selection is applied.
    /// </summary>
    /// <param name="newMode">The new active editing mode.</param>
    internal void SwitchSessionTo(InkCanvasEditingMode newMode)
    {
        var session = _session;
        if (session is null)
        {
            return;
        }

        if (session.Kind == InkCanvasPointerKind.Ink && IsInkMode(newMode))
        {
            return;
        }

        if (session.Kind is InkCanvasPointerKind.Move or InkCanvasPointerKind.Resize)
        {
            CommitSession(true);
            return;
        }

        var carried = newMode == InkCanvasEditingMode.Select && session.Kind is InkCanvasPointerKind.Ink or InkCanvasPointerKind.Erase ? session.StylusPoints : null;
        var fromStylus = session.FromStylus;
        CommitSession(false);
        if (carried is not { Count: > 0 })
        {
            return;
        }

        BeginLassoSession(carried, fromStylus);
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
        var beginning = false;
        if (_session is null)
        {
            if (!BeginSession(stylusPoints[0], stylusPoints.Description, fromStylus))
            {
                return;
            }

            first = 1;
            beginning = true;
            if (_session!.Kind == InkCanvasPointerKind.Ink)
            {
                ResetDynamicRendererIfFlagged(stylusPoints);
            }
        }

        for (var index = first; index < stylusPoints.Count; index++)
        {
            ContinueSession(stylusPoints[index]);
        }

        if (_session is { Kind: InkCanvasPointerKind.Lasso } lassoSession)
        {
            AdvanceLasso(lassoSession, beginning);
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

        EndErasing(session);
        _session = null;
        if (commit)
        {
            FinishSession(session);
            return;
        }

        EndLasso(session, false);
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

    /// <summary>Adds points to the lasso and lets the hit tester select the strokes the lasso encloses now.</summary>
    /// <param name="session">The lasso interaction.</param>
    /// <param name="points">The points to add.</param>
    private static void AddLassoDots(InkCanvasPointerSession session, List<Point> points)
    {
        var dots = session.Lasso!.AddPoints(points);
        if (dots.Length == 0)
        {
            return;
        }

        session.LassoTester!.AddPoints(dots);
    }

    /// <summary>Gets the bounds previewed by the current interaction.</summary>
    /// <returns>The preview bounds, or <see cref="Rect.Empty"/>.</returns>
    private Rect GetPreviewBounds()
    {
        var session = _session;
        return session?.Kind switch
        {
            InkCanvasPointerKind.Move => InkCanvasSelectionGeometry.Move(session.OriginalBounds, session.Current - session.Start),
            InkCanvasPointerKind.Resize => InkCanvasSelectionGeometry.Resize(session.OriginalBounds, session.Handle, session.Current - session.Start),
            _ => Rect.Empty,
        };
    }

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
                new InkCanvasPointerSession(InkCanvasPointerKind.Ink, point)
                {
                    FromStylus = fromStylus,
                    StylusPoints = new(description) { first },
                    StrokeAttributes = DefaultDrawingAttributes.Clone(),
                },
            InkCanvasEditingMode.EraseByPoint or InkCanvasEditingMode.EraseByStroke =>
                new InkCanvasPointerSession(InkCanvasPointerKind.Erase, point) { FromStylus = fromStylus, StylusPoints = new(description) { first } },
            InkCanvasEditingMode.Select => CreateSelectSession(point),
            _ => null,
        };

        if (_session is null)
        {
            return false;
        }

        if (_session.Kind == InkCanvasPointerKind.Erase)
        {
            StartErasing(_session, point);
        }

        RefreshOverlay();
        return true;
    }

    /// <summary>Starts a lasso with points that were collected before the editing mode became the select mode.</summary>
    /// <param name="points">The points that were collected.</param>
    /// <param name="fromStylus">Whether the points come from a stylus; otherwise they come from the mouse.</param>
    private void BeginLassoSession(StylusPointCollection points, bool fromStylus)
    {
        var lasso = new InkCanvasPointerSession(InkCanvasPointerKind.Lasso, new(points[0].X, points[0].Y)) { FromStylus = fromStylus };
        for (var index = 1; index < points.Count; index++)
        {
            lasso.Points.Add(new(points[index].X, points[index].Y));
        }

        _session = lasso;
        AdvanceLasso(lasso, true);
        RefreshOverlay();
    }

    /// <summary>Creates the interaction for a press in the select mode.</summary>
    /// <param name="point">The pointer position.</param>
    /// <returns>A move, resize or lasso interaction.</returns>
    private InkCanvasPointerSession CreateSelectSession(Point point)
    {
        var bounds = GetSelectionBounds();
        var hit = HitTestSelection(point);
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
            session.Points.Clear();
            session.Points.Add(point);
            session.StylusPoints?.Add(stylusPoint);
            session.Eraser?.AddPoint(point);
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
            RaiseGestureOrStrokeCollected(new(session.StylusPoints ?? new StylusPointCollection(session.Points), session.StrokeAttributes ?? DefaultDrawingAttributes.Clone()));
        }
        else if (session.Kind == InkCanvasPointerKind.Lasso)
        {
            EndLasso(session, true);
        }
        else if (session.Kind == InkCanvasPointerKind.Move)
        {
            MoveSelection(session.Current - session.Start);
        }
        else if (session.Kind == InkCanvasPointerKind.Resize)
        {
            ResizeSelection(InkCanvasSelectionGeometry.Resize(session.OriginalBounds, session.Handle, session.Current - session.Start));
        }

        RefreshOverlay();
    }

    /// <summary>Takes the points that the lasso did not see yet into the lasso, which starts once the pointer is more than the dot distance away from where it went down.</summary>
    /// <param name="session">The lasso interaction.</param>
    /// <param name="beginning">Whether the points are the first points of the interaction, in which case the start is a point of the lasso.</param>
    private void AdvanceLasso(InkCanvasPointerSession session, bool beginning)
    {
        List<Point> points = [];
        var started = session.Lasso is not null;
        for (var index = session.LassoProcessed; index < session.Points.Count; index++)
        {
            var point = session.Points[index];
            if (started)
            {
                points.Add(point);
            }
            else if (beginning && index == 0)
            {
                points.Add(point);
            }
            else if (!session.LassoDisabled && (point - session.Start).LengthSquared > InkCanvasLassoHelper.MinDistanceSquared)
            {
                points.Add(point);
                started = true;
            }
        }

        var wasStarted = session.Lasso is not null;
        session.LassoProcessed = session.Points.Count;
        if (wasStarted)
        {
            AddLassoDots(session, points);
        }
        else if (started)
        {
            StartLasso(session, points);
        }
    }

    /// <summary>Starts the lasso: clears the selection, which the application can refuse, and begins to select the strokes the lasso encloses.</summary>
    /// <param name="session">The lasso interaction.</param>
    /// <param name="points">The points of the lasso so far.</param>
    private void StartLasso(InkCanvasPointerSession session, List<Point> points)
    {
        if (!ClearSelectionRaiseSelectionChanging() || ActiveEditingMode != InkCanvasEditingMode.Select)
        {
            session.LassoDisabled = true;
            return;
        }

        session.LassoTester = Strokes.GetIncrementalLassoHitTester(LassoPercentage);
        session.LassoTester.SelectionChanged += OnLassoSelectionChanged;
        session.Lasso = new();
        _dynamicallySelectedStrokes = [];
        AddLassoDots(session, points);
    }

    /// <summary>Marks the strokes that the lasso encloses, and unmarks those that it no longer encloses, as selected while the lasso is drawn.</summary>
    /// <param name="sender">The hit tester.</param>
    /// <param name="e">The strokes that were added to or removed from the selection of the lasso.</param>
    private void OnLassoSelectionChanged(object sender, LassoSelectionChangedEventArgs e)
    {
        if (_dynamicallySelectedStrokes is not { } selected)
        {
            return;
        }

        foreach (var stroke in e.SelectedStrokes)
        {
            selected.Add(stroke);
            stroke.IsSelected = true;
        }

        foreach (var stroke in e.DeselectedStrokes)
        {
            _ = selected.Remove(stroke);
            stroke.IsSelected = false;
        }
    }

    /// <summary>Ends a lasso interaction: selects what the lasso enclosed, or what was tapped when the pointer did not move far enough to start a lasso.</summary>
    /// <param name="session">The lasso interaction.</param>
    /// <param name="commit">Whether to select; otherwise the marks of the strokes are taken back.</param>
    private void EndLasso(InkCanvasPointerSession session, bool commit)
    {
        StrokeCollection strokes = [];
        List<UIElement> elements = [];
        if (session.Lasso is { } lasso)
        {
            strokes = _dynamicallySelectedStrokes ?? [];
            _dynamicallySelectedStrokes = null;
            elements = InkCanvasLassoElementHitTester.HitTestForElements(_innerCanvas, lasso);
            session.LassoTester!.SelectionChanged -= OnLassoSelectionChanged;
            session.LassoTester.EndHitTesting();
            session.LassoTester = null;
            session.Lasso = null;
        }
        else if (commit)
        {
            TapSelectObject(session.Start, strokes, elements);
        }

        if (commit)
        {
            ChangeSelection(strokes, elements);
        }

        foreach (var stroke in strokes)
        {
            stroke.IsSelected = _selectedStrokes.Contains(stroke);
        }
    }

    /// <summary>Finds the stroke or the element under a tap: the topmost stroke within the tap tolerance, otherwise the child that is hit.</summary>
    /// <param name="point">The point that was tapped.</param>
    /// <param name="strokes">Receives the tapped stroke.</param>
    /// <param name="elements">Receives the tapped element when no stroke was tapped.</param>
    private void TapSelectObject(Point point, StrokeCollection strokes, List<UIElement> elements)
    {
        var hit = Strokes.HitTest(point, TapSelectTolerance);
        if (hit.Count > 0)
        {
            strokes.Add(hit[^1]);
            return;
        }

        if (_innerCanvas.HitTestOnElements(point) is not { } element)
        {
            return;
        }

        elements.Add(element);
    }

    /// <summary>Starts the incremental hit test of an eraser, which reports the strokes that each new segment of its path passes over.</summary>
    /// <param name="session">The erasing interaction.</param>
    /// <param name="point">The first point of the eraser.</param>
    private void StartErasing(InkCanvasPointerSession session, Point point)
    {
        var tester = Strokes.GetIncrementalStrokeHitTester(EraserShape);
        tester.StrokeHit += OnEraserStrokeHit;
        session.Eraser = tester;
        tester.AddPoint(point);
    }

    /// <summary>Ends the incremental hit test of the eraser of an interaction.</summary>
    /// <param name="session">The interaction.</param>
    private void EndErasing(InkCanvasPointerSession? session)
    {
        if (session?.Eraser is not { } tester)
        {
            return;
        }

        tester.StrokeHit -= OnEraserStrokeHit;
        tester.EndHitTesting();
        session.Eraser = null;
    }

    /// <summary>Erases a stroke that the eraser passed over, or the part of it that the eraser passed over, and raises the erasing and erased events.</summary>
    /// <param name="sender">The incremental hit tester.</param>
    /// <param name="e">The stroke that was hit.</param>
    private void OnEraserStrokeHit(object sender, StrokeHitEventArgs e)
    {
        var args = new InkCanvasStrokeErasingEventArgs(e.HitStroke);
        OnStrokeErasing(args);
        if (args.Cancel)
        {
            return;
        }

        if (Strokes.Contains(e.HitStroke))
        {
            var remaining = ActiveEditingMode == InkCanvasEditingMode.EraseByPoint ? e.GetPointEraseResults() : [];
            if (remaining.Count > 0)
            {
                Strokes.Replace(e.HitStroke, remaining);
            }
            else
            {
                _ = Strokes.Remove(e.HitStroke);
            }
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

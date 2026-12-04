// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/IncrementalHitTester.cs.
using System.Collections.Generic;
using MS.Internal.Ink;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Selects the strokes that a lasso covers, as its vertices are added.</summary>
public class IncrementalLassoHitTester : IncrementalHitTester
{
    /// <summary>The divisor that turns a percentage into a fraction.</summary>
    private const double PercentDivisor = 100.0;

    /// <summary>Stores the lasso that the points are added to.</summary>
    private readonly SingleLoopLasso _lasso = new();

    /// <summary>Stores the percentage of a stroke that must be inside the lasso.</summary>
    private readonly int _percentIntersect;

    /// <summary>Stores the subscribers to the selection changed event.</summary>
    private LassoSelectionChangedEventHandler _selectionChanged;

    /// <summary>Initializes a new instance of the <see cref="IncrementalLassoHitTester"/> class.</summary>
    /// <param name="strokes">The strokes to test.</param>
    /// <param name="percentageWithinLasso">The percentage of a stroke that must be inside the lasso.</param>
    internal IncrementalLassoHitTester(StrokeCollection strokes, int percentageWithinLasso)
        : base(strokes)
    {
        _percentIntersect = percentageWithinLasso;
    }

    /// <summary>Occurs when the strokes that the lasso selects change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the LassoSelectionChangedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the LassoSelectionChangedEventHandler delegate identity.")]
    public event LassoSelectionChangedEventHandler SelectionChanged
    {
        add => _selectionChanged += value;
        remove => _selectionChanged -= value;
    }

    /// <summary>Adds vertices to the lasso and reports the strokes whose selection changed.</summary>
    /// <param name="points">The vertices to add.</param>
    protected override void AddPointsCore(IEnumerable<Point> points)
    {
        var lastPointIndex = _lasso.PointCount != 0 ? _lasso.PointCount - 1 : 0;
        _lasso.AddPoints(points);
        if (!HasSelectionChange(lastPointIndex))
        {
            return;
        }

        StrokeCollection strokesHit = null;
        StrokeCollection strokesUnhit = null;
        var lassoUpdate = BuildLassoUpdate(lastPointIndex);
        var strokeInfos = StrokeInfos;
        for (var s = 0; s < strokeInfos.Count; s++)
        {
            UpdateStroke(strokeInfos[s], lassoUpdate, ref strokesHit, ref strokesUnhit);
        }

        _lasso.IsIncrementalLassoDirty = false;
        if (strokesHit is not null || strokesUnhit is not null)
        {
            OnSelectionChanged(new(strokesHit, strokesUnhit));
        }
    }

    /// <summary>Raises the selection changed event.</summary>
    /// <param name="eventArgs">The event data.</param>
    protected void OnSelectionChanged(LassoSelectionChangedEventArgs eventArgs) => _selectionChanged?.Invoke(this, eventArgs);

    /// <summary>Records a stroke whose selection changed in the collection of selected or deselected strokes.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="isHit">Whether the stroke became selected, which is false when it became deselected.</param>
    /// <param name="strokesHit">Receives the strokes that became selected.</param>
    /// <param name="strokesUnhit">Receives the strokes that became deselected.</param>
    private static void AddToSelectionChange(Stroke stroke, bool isHit, ref StrokeCollection strokesHit, ref StrokeCollection strokesUnhit)
    {
        if (isHit)
        {
            strokesHit ??= [];
            strokesHit.Add(stroke);
            return;
        }

        strokesUnhit ??= [];
        strokesUnhit.Add(stroke);
    }

    /// <summary>Determines whether the points that were added can change what the lasso selects, and someone listens.</summary>
    /// <param name="lastPointIndex">The index of the last point of the lasso before the points were added.</param>
    /// <returns>Whether the selection has to be updated.</returns>
    private bool HasSelectionChange(int lastPointIndex)
    {
        // Points can be filtered out, so the lasso may not have grown. Then only a modification of the lasso matters.
        var unchanged = _lasso.IsEmpty || (lastPointIndex == _lasso.PointCount - 1 && !_lasso.IsIncrementalLassoDirty);
        return !unchanged && _selectionChanged is not null;
    }

    /// <summary>Builds the lasso of the points that were added, which is empty when the lasso was modified and has to be tested as a whole.</summary>
    /// <param name="lastPointIndex">The index of the last point of the lasso before the points were added.</param>
    /// <returns>The lasso of the added points, closed with the first point of the lasso.</returns>
    private Lasso BuildLassoUpdate(int lastPointIndex)
    {
        Lasso lassoUpdate = new();
        if (_lasso.IsIncrementalLassoDirty)
        {
            return lassoUpdate;
        }

        if (lastPointIndex > 0)
        {
            lassoUpdate.AddPoint(_lasso[0]);
        }

        for (; lastPointIndex < _lasso.PointCount; lastPointIndex++)
        {
            lassoUpdate.AddPoint(_lasso[lastPointIndex]);
        }

        return lassoUpdate;
    }

    /// <summary>Updates what the lasso hits of one stroke, and records the stroke if it crossed the percentage in either direction.</summary>
    /// <param name="strokeInfo">The stroke to update.</param>
    /// <param name="lassoUpdate">The part of the lasso that was added.</param>
    /// <param name="strokesHit">Receives the strokes that became selected.</param>
    /// <param name="strokesUnhit">Receives the strokes that became deselected.</param>
    private void UpdateStroke(StrokeInfo strokeInfo, Lasso lassoUpdate, ref StrokeCollection strokesHit, ref StrokeCollection strokesUnhit)
    {
        // A stroke that is new, changed, or tested against a modified lasso is tested against the whole lasso. Any other
        // stroke only needs the points inside the increment, which is small, tested against the whole lasso.
        var isWholeLasso = strokeInfo.IsDirty || _lasso.IsIncrementalLassoDirty;
        if (isWholeLasso)
        {
            strokeInfo.IsDirty = false;
        }

        var hitWeightChange = GetHitWeightChange(strokeInfo, isWholeLasso ? _lasso : lassoUpdate, isWholeLasso);
        if (DoubleUtil.IsExactlyEqual(hitWeightChange, 0) && !isWholeLasso)
        {
            return;
        }

        strokeInfo.HitWeight = isWholeLasso ? hitWeightChange : strokeInfo.HitWeight + hitWeightChange;
        var isHit = DoubleUtil.GreaterThanOrClose(strokeInfo.HitWeight, (strokeInfo.TotalWeight * _percentIntersect / PercentDivisor) - Stroke.PercentageTolerance);
        if (strokeInfo.IsHit == isHit)
        {
            return;
        }

        strokeInfo.IsHit = isHit;
        AddToSelectionChange(strokeInfo.Stroke, isHit, ref strokesHit, ref strokesUnhit);
    }

    /// <summary>Gets how much the weight of a stroke inside the lasso changed, by testing the points of the stroke against a lasso.</summary>
    /// <param name="strokeInfo">The stroke.</param>
    /// <param name="lasso">The lasso to test against, which is the whole lasso or the part that was added.</param>
    /// <param name="isWholeLasso">Whether the lasso is the whole lasso, so that every point inside it counts as hit.</param>
    /// <returns>The sum of the weights of the points that became hit, minus the weights of the points that were hit before and are not any more.</returns>
    private double GetHitWeightChange(StrokeInfo strokeInfo, Lasso lasso, bool isWholeLasso)
    {
        double hitWeightChange = 0;
        if (!lasso.Bounds.IntersectsWith(strokeInfo.StrokeBounds))
        {
            return hitWeightChange;
        }

        var stylusPoints = strokeInfo.StylusPoints;
        for (var i = 0; i < stylusPoints.Count; i++)
        {
            var point = new Point(stylusPoints[i].X, stylusPoints[i].Y);
            if (!lasso.Contains(point))
            {
                continue;
            }

            var weight = strokeInfo.GetPointWeight(i);
            if (isWholeLasso || _lasso.Contains(point))
            {
                hitWeightChange += weight;
            }
            else
            {
                hitWeightChange -= weight;
            }
        }

        return hitWeightChange;
    }
}

#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/IncrementalHitTester.cs.
using System.Collections.Generic;
using MS.Internal.Ink;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Reports each stroke that an eraser passes over, as the segments of the eraser's path are added. Only the segments added since the previous call are tested.</summary>
public class IncrementalStrokeHitTester : IncrementalHitTester
{
    /// <summary>Stores the path of the eraser.</summary>
    private readonly ErasingStroke _erasingStroke;

    /// <summary>Stores the subscribers to the stroke hit event.</summary>
    private StrokeHitEventHandler _strokeHit;

    /// <summary>Initializes a new instance of the <see cref="IncrementalStrokeHitTester"/> class.</summary>
    /// <param name="strokes">The strokes to test.</param>
    /// <param name="eraserShape">The shape of the eraser.</param>
    internal IncrementalStrokeHitTester(StrokeCollection strokes, StylusShape eraserShape)
        : base(strokes)
    {
        _erasingStroke = new(eraserShape);
    }

    /// <summary>Occurs when a segment of the path of the eraser passes over a stroke.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the StrokeHitEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the StrokeHitEventHandler delegate identity.")]
    public event StrokeHitEventHandler StrokeHit
    {
        add => _strokeHit += value;
        remove => _strokeHit -= value;
    }

    /// <summary>Adds points to the eraser's path and reports each stroke that the path now passes over.</summary>
    /// <param name="points">The points to add.</param>
    protected override void AddPointsCore(IEnumerable<Point> points)
    {
        _erasingStroke.MoveTo(points);
        var erasingBounds = _erasingStroke.Bounds;
        if (erasingBounds.IsEmpty || _strokeHit is null)
        {
            return;
        }

        // The handlers are expected to change the strokes, which would invalidate the loop, so the events are raised afterwards.
        List<StrokeHitEventArgs> hits = null;
        List<StrokeIntersection> eraseAt = [];
        var strokeInfos = StrokeInfos;
        for (var x = 0; x < strokeInfos.Count; x++)
        {
            var strokeInfo = strokeInfos[x];
            if (!erasingBounds.IntersectsWith(strokeInfo.StrokeBounds)
                || !_erasingStroke.EraseTest(StrokeNodeIterator.GetIterator(strokeInfo.Stroke, strokeInfo.Stroke.DrawingAttributes), eraseAt))
            {
                continue;
            }

            hits ??= [];
            hits.Add(new(strokeInfo.Stroke, eraseAt.ToArray()));
            eraseAt.Clear();
        }

        if (hits is null)
        {
            return;
        }

        for (var x = 0; x < hits.Count; x++)
        {
            OnStrokeHit(hits[x]);
        }
    }

    /// <summary>Raises the stroke hit event.</summary>
    /// <param name="eventArgs">The event data.</param>
    protected void OnStrokeHit(StrokeHitEventArgs eventArgs) => _strokeHit?.Invoke(this, eventArgs);
}

#nullable restore annotations

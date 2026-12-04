// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/IncrementalHitTester.cs.
using System.Collections.Generic;
using System.Windows.Input;
using MS.Internal.Ink;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Tests strokes against points that arrive one batch at a time, until the testing ends.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF exposes an abstract incremental hit test base whose contract is supplied by the framework.")]
public abstract class IncrementalHitTester
{
    /// <summary>The message of the exception for an empty set of points.</summary>
    private const string EmptyArrayMessage = "Empty arrays are not a valid argument value.";

    /// <summary>The message of the exception for points that are added after the testing ended.</summary>
    private const string EndHitTestingCalledMessage = "The hit test has ended, so no more points can be added.";

    /// <summary>Stores the strokes that are tested, or null once the testing ended.</summary>
    private StrokeCollection _strokes;

    /// <summary>Stores what is cached of each stroke, in the order of the strokes.</summary>
    private List<StrokeInfo> _strokeInfos;

    /// <summary>Stores whether points can still be added.</summary>
    private bool _isValid = true;

    /// <summary>Initializes a new instance of the <see cref="IncrementalHitTester"/> class.</summary>
    /// <param name="strokes">The strokes to test.</param>
    internal IncrementalHitTester(StrokeCollection strokes)
    {
        _strokeInfos = [with(capacity: strokes.Count)];
        for (var i = 0; i < strokes.Count; i++)
        {
            _strokeInfos.Add(new(strokes[i]));
        }

        _strokes = strokes;
        _strokes.StrokesChangedInternal += OnStrokesChanged;
    }

    /// <summary>Gets whether points can still be added, which is false once testing has ended.</summary>
    public bool IsValid => _isValid;

    /// <summary>Gets what is cached of each stroke, in the order of the strokes.</summary>
    internal List<StrokeInfo> StrokeInfos => _strokeInfos;

    /// <summary>Adds a point to the hit test.</summary>
    /// <param name="point">The point to add.</param>
    public void AddPoint(Point point) => AddPoints([point]);

    /// <summary>Adds points to the hit test.</summary>
    /// <param name="points">The points to add, which must not be null or empty.</param>
    public void AddPoints(IEnumerable<Point> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (IEnumerablePointHelper.GetCount(points) == 0)
        {
            throw new ArgumentException(EmptyArrayMessage, nameof(points));
        }

        if (!_isValid)
        {
            throw new InvalidOperationException(EndHitTestingCalledMessage);
        }

        AddPointsCore(points);
    }

    /// <summary>Adds the points of stylus points to the hit test.</summary>
    /// <param name="stylusPoints">The stylus points to add, which must not be null or empty.</param>
    public void AddPoints(StylusPointCollection stylusPoints)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);
        if (stylusPoints.Count == 0)
        {
            throw new ArgumentException(EmptyArrayMessage, nameof(stylusPoints));
        }

        if (!_isValid)
        {
            throw new InvalidOperationException(EndHitTestingCalledMessage);
        }

        var points = new Point[stylusPoints.Count];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new(stylusPoints[i].X, stylusPoints[i].Y);
        }

        AddPointsCore(points);
    }

    /// <summary>Ends the hit test, after which no more points can be added.</summary>
    public void EndHitTesting()
    {
        if (_strokes is not null)
        {
            _strokes.StrokesChangedInternal -= OnStrokesChanged;
            _strokes = null;
            for (var i = 0; i < _strokeInfos.Count; i++)
            {
                _strokeInfos[i].Detach();
            }

            _strokeInfos = null;
        }

        _isValid = false;
    }

    /// <summary>Adds points to the hit test, which the derived type handles.</summary>
    /// <param name="points">The points to add.</param>
    protected abstract void AddPointsCore(IEnumerable<Point> points);

    /// <summary>Keeps the cache in step with the strokes, in the order of the collection.</summary>
    /// <param name="sender">The stroke collection.</param>
    /// <param name="args">The event data.</param>
    private void OnStrokesChanged(object sender, StrokeCollectionChangedEventArgs args)
    {
        var added = args.Added;
        if (added.Count > 0)
        {
            var firstIndex = _strokes.IndexOf(added[0]);
            for (var i = 0; i < added.Count; i++)
            {
                _strokeInfos.Insert(firstIndex, new(added[i]));
                firstIndex++;
            }
        }

        RemoveStrokeInfos(args.Removed);
        if (!IsCacheInStep())
        {
            RebuildStrokeInfoCache();
        }
    }

    /// <summary>Removes the cache entries of strokes that left the collection, which can be in any order in the cache.</summary>
    /// <param name="removed">The strokes that were removed.</param>
    private void RemoveStrokeInfos(StrokeCollection removed)
    {
        for (var r = 0; r < removed.Count; r++)
        {
            var stroke = removed[r];
            for (var i = 0; i < _strokeInfos.Count; i++)
            {
                if (_strokeInfos[i].Stroke == stroke)
                {
                    _strokeInfos[i].Detach();
                    _strokeInfos.RemoveAt(i);
                    break;
                }
            }
        }
    }

    /// <summary>Determines whether the cache holds an entry for every stroke, in the order of the collection.</summary>
    /// <returns>Whether the cache is in step with the strokes.</returns>
    private bool IsCacheInStep()
    {
        if (_strokes.Count != _strokeInfos.Count)
        {
            return false;
        }

        for (var i = 0; i < _strokeInfos.Count; i++)
        {
            if (_strokeInfos[i].Stroke != _strokes[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Rebuilds the cache from the strokes, keeping what is cached of the strokes that were already known.</summary>
    private void RebuildStrokeInfoCache()
    {
        var newStrokeInfos = new List<StrokeInfo>(_strokes.Count);
        for (var s = 0; s < _strokes.Count; s++)
        {
            var stroke = _strokes[s];
            var found = false;
            for (var x = 0; x < _strokeInfos.Count; x++)
            {
                var strokeInfo = _strokeInfos[x];
                if (strokeInfo is not null && stroke == strokeInfo.Stroke)
                {
                    newStrokeInfos.Add(strokeInfo);
                    _strokeInfos[x] = null;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                newStrokeInfos.Add(new(stroke));
            }
        }

        for (var x = 0; x < _strokeInfos.Count; x++)
        {
            _strokeInfos[x]?.Detach();
        }

        _strokeInfos = newStrokeInfos;
    }
}

#nullable restore annotations

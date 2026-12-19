// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 stream geometry contexts.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Provides a lightweight geometry that can be built using a streaming context.</summary>
[System.ComponentModel.TypeConverter(typeof(GeometryConverter))]
public sealed class StreamGeometry : Geometry
{
    /// <summary>Identifies the FillRule dependency property.</summary>
    public static readonly DependencyProperty FillRuleProperty = DependencyProperty.Register(
        nameof(FillRule),
        typeof(FillRule),
        typeof(StreamGeometry),
        new(FillRule.EvenOdd, OnFillRuleChanged),
        static value => value is FillRule.EvenOdd or FillRule.Nonzero);

    /// <summary>Shares immutable empty command data between newly created streams.</summary>
    private static readonly PathGeometry EmptyPath = CreateEmptyPath();

    /// <summary>Stores the immutable committed figures.</summary>
    private PathGeometry _path = EmptyPath;

    /// <summary>Builds the figures of a stream created by <see cref="CreateDeferred"/> when they are first read, or null once they were built.</summary>
    private Func<object, PathGeometry> _deferredBuild;

    /// <summary>The state passed to <see cref="_deferredBuild"/>, kept with the stream.</summary>
    private object _deferredState;

    /// <summary>Notifies retained render resources when committed command data changes.</summary>
    internal event EventHandler ContentChanged;

    /// <summary>Gets or sets the fill rule used to determine the interior of this geometry.</summary>
    public FillRule FillRule
    {
        get
        {
            ReadPreamble();
            return (FillRule)GetValue(FillRuleProperty)!;
        }

        set
        {
            WritePreamble();
            SetValue(FillRuleProperty, value);
        }
    }

    /// <inheritdoc/>
    public override Rect Bounds
    {
        get
        {
            ReadPreamble();
            var pathMatrix = Content.Transform?.Value ?? Matrix.Identity;
            var streamMatrix = Transform?.Value ?? Matrix.Identity;
            return PathGeometryBounds.Calculate(Content.Figures, pathMatrix * streamMatrix);
        }
    }

    /// <summary>Gets a value indicating whether the figures of a stream created by <see cref="CreateDeferred"/> are still to be built.</summary>
    internal bool IsDeferred => Volatile.Read(ref _deferredBuild) is not null;

    /// <summary>Gets the committed figures, building the deferred figures first.</summary>
    private PathGeometry Content => Volatile.Read(ref _deferredBuild) is null ? _path : BuildDeferredContent();

    /// <summary>Clears the geometry's figures.</summary>
    public void Clear()
    {
        WritePreamble();
        _path = CreateSnapshot(EmptyPath, FillRule);
        _deferredBuild = null;
        ContentChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc/>
    public override bool IsEmpty()
    {
        ReadPreamble();
        return Content.IsEmpty();
    }

    /// <inheritdoc/>
    public override bool MayHaveCurves()
    {
        ReadPreamble();
        return Content.MayHaveCurves();
    }

    /// <summary>Opens a context for writing figures to this geometry.</summary>
    /// <returns>A context that writes to this geometry.</returns>
    public StreamGeometryContext Open()
    {
        WritePreamble();
        return new StreamGeometryContextImpl(this, FillRule);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new StreamGeometry Clone() => (StreamGeometry)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new StreamGeometry CloneCurrentValue() => (StreamGeometry)base.CloneCurrentValue();

    /// <summary>Creates a stream from parsed path data without flattening its curves.</summary>
    /// <param name="path">The parsed path data.</param>
    /// <returns>The stream geometry.</returns>
    internal static StreamGeometry FromPath(PathGeometry path)
    {
        var stream = new StreamGeometry { FillRule = path.FillRule };
        stream._path = CreateSnapshot(path, path.FillRule);
        return stream;
    }

    /// <summary>Creates a frozen stream whose figures are built when they are first read.</summary>
    /// <param name="build">Builds the figures from the state; it must not depend on anything but the state, and may run more than once when
    /// threads read the figures at the same time.</param>
    /// <param name="state">The state passed to <paramref name="build"/>.</param>
    /// <param name="fillRule">The fill rule of the stream.</param>
    /// <returns>The frozen stream.</returns>
    /// <remarks>
    /// A drawing that keeps the outlines of a glyph run records such a stream, so that the outlines are built only for a consumer that reads
    /// them (bounds, hit testing, geometry operations or a writer of outlines), not for every recording.
    /// </remarks>
    internal static StreamGeometry CreateDeferred(Func<object, PathGeometry> build, object state, FillRule fillRule)
    {
        // The figures are given the fill rule when they are built, so setting it does not snapshot the empty figures.
        var stream = new StreamGeometry { _deferredState = state, _deferredBuild = build };
        if (fillRule != FillRule.EvenOdd)
        {
            stream.FillRule = fillRule;
        }

        stream.Freeze();
        return stream;
    }

    /// <summary>Gets the retained path used by geometry algorithms.</summary>
    /// <returns>The retained path.</returns>
    internal PathGeometry GetPathGeometry()
    {
        ReadPreamble();
        return Content;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new StreamGeometry();

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1181", Justification = "WPF declares OnChanged on StreamGeometry; retain its protected API placement.")]
    protected override void OnChanged() => base.OnChanged();

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The parameter name matches the WPF reference API.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The parameter name matches the WPF reference API.")]
    protected override void CloneCore(Freezable source)
    {
        base.CloneCore(source);
        CopyContent((StreamGeometry)source);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The parameter name matches the WPF reference API.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The parameter name matches the WPF reference API.")]
    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);
        CopyContent((StreamGeometry)source);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The parameter name matches the WPF reference API.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The parameter name matches the WPF reference API.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        CopyContent((StreamGeometry)source);
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The parameter name matches the WPF reference API.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The parameter name matches the WPF reference API.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        CopyContent((StreamGeometry)source);
    }

#nullable enable annotations

    /// <summary>Updates the retained path when its fill rule changes.</summary>
    /// <param name="dependencyObject">The owning geometry.</param>
    /// <param name="args">The property change.</param>
    private static void OnFillRuleChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
        var geometry = (StreamGeometry)dependencyObject;
        if (geometry.IsDeferred)
        {
            return;
        }

        geometry._path = CreateSnapshot(geometry.Content, (FillRule)args.NewValue!);
    }

    /// <summary>Creates shared empty command data with no writer ownership.</summary>
    /// <returns>The frozen empty path.</returns>
    private static PathGeometry CreateEmptyPath()
    {
        PathGeometry path = new();
        path.Freeze();
        return path;
    }

    /// <summary>Adopts completed command data or shares an existing immutable snapshot.</summary>
    /// <param name="path">The command data to retain.</param>
    /// <param name="fillRule">The effective fill rule of the stream.</param>
    /// <returns>The immutable path snapshot.</returns>
    private static PathGeometry CreateSnapshot(PathGeometry path, FillRule fillRule)
    {
        if (path.IsFrozen && path.FillRule == fillRule)
        {
            return path;
        }

        var snapshot = path.IsFrozen ? path.CloneCurrentValue() : path;
        snapshot.FillRule = fillRule;
        snapshot.Freeze();
        return snapshot;
    }

    /// <summary>Builds the deferred figures and keeps them as the committed figures.</summary>
    /// <returns>The committed figures.</returns>
    private PathGeometry BuildDeferredContent()
    {
        if (Volatile.Read(ref _deferredBuild) is not { } build)
        {
            return _path;
        }

        var path = build(_deferredState);
        if (!path.IsFrozen || path.FillRule != FillRule)
        {
            path = CreateSnapshot(path, FillRule);
        }

        // The figures are published before the builder is dropped, so a reader that sees no builder sees the figures.
        _path = path;
        Volatile.Write(ref _deferredBuild, null);
        return path;
    }

    /// <summary>Copies the figures of a source into this copy of it; the figures of a deferred source are left to be built by the copy.</summary>
    /// <param name="source">The source.</param>
    /// <remarks>A copy is made inside a graph operation, where the figures cannot be built, so a deferred source is not built here.</remarks>
    private void CopyContent(StreamGeometry source)
    {
        if (Volatile.Read(ref source._deferredBuild) is { } build)
        {
            _deferredState = source._deferredState;
            Volatile.Write(ref _deferredBuild, build);
            return;
        }

        _path = CreateSnapshot(source._path, FillRule);
    }

    /// <summary>Commits a completed streaming context.</summary>
    /// <param name="path">The written path.</param>
    private void Complete(PathGeometry path)
    {
        _path = CreateSnapshot(path, FillRule);
        _deferredBuild = null;
        ContentChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Builds and commits a stream geometry on its owning thread.</summary>
    /// <param name="owner">The receiving geometry.</param>
    /// <param name="fillRule">The initial fill rule.</param>
    private sealed class StreamGeometryContextImpl(StreamGeometry owner, FillRule fillRule) : StreamGeometryContext
    {
        /// <summary>Number of points in a complete cubic curve.</summary>
        private const int CubicPointCount = 3;

        /// <summary>Number of points in a complete quadratic curve.</summary>
        private const int QuadraticPointCount = 2;

        /// <summary>The concrete WPF context name exposed by disposal exceptions.</summary>
        private const string DisposedContextName = "System.Windows.Media.ByteStreamGeometryContext";

        /// <summary>The message used when a command has no current figure.</summary>
        private const string MissingFigureMessage = "BeginFigure must be called before this API.";

        /// <summary>Stores the path being written.</summary>
        private readonly PathGeometry _path = new() { FillRule = fillRule };

        /// <summary>Stores points until a command boundary materializes their segment.</summary>
        private readonly List<Point> _pendingPoints = [];

        /// <summary>Stores the pending point sequence kind.</summary>
        private PointKind _pendingKind;

        /// <summary>Stores whether the pending sequence is stroked.</summary>
        private bool _pendingIsStroked;

        /// <summary>Stores whether the pending sequence uses smooth joins.</summary>
        private bool _pendingIsSmoothJoin;

        /// <summary>Stores the current figure until it is complete.</summary>
        private PathFigure? _figure;

        /// <summary>Indicates that the writer has committed its path.</summary>
        private bool _completed;

        /// <summary>Identifies the kind of pending point sequence.</summary>
        private enum PointKind
        {
            /// <summary>No pending points.</summary>
            None,

            /// <summary>A sequence of line endpoints.</summary>
            Line,

            /// <summary>A sequence of cubic controls and endpoints.</summary>
            Cubic,

            /// <summary>A sequence of quadratic controls and endpoints.</summary>
            Quadratic,
        }

        /// <inheritdoc/>
        public override void BeginFigure(Point startPoint, bool isFilled, bool isClosed)
        {
            EnsureOpen();
            FinishFigure();
            _figure = new(startPoint, [], isClosed) { IsFilled = isFilled };
        }

        /// <inheritdoc/>
        public override void LineTo(Point point, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            PreparePoints(PointKind.Line, isStroked, isSmoothJoin);
            _pendingPoints.Add(point);
        }

        /// <inheritdoc/>
        public override void BezierTo(Point point1, Point point2, Point point3, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            PreparePoints(PointKind.Cubic, isStroked, isSmoothJoin);
            _pendingPoints.Add(point1);
            _pendingPoints.Add(point2);
            _pendingPoints.Add(point3);
        }

        /// <inheritdoc/>
        public override void QuadraticBezierTo(Point point1, Point point2, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            PreparePoints(PointKind.Quadratic, isStroked, isSmoothJoin);
            _pendingPoints.Add(point1);
            _pendingPoints.Add(point2);
        }

        /// <inheritdoc/>
        public override void PolyLineTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            AppendPoints(points, PointKind.Line, 1, isStroked, isSmoothJoin);
        }

        /// <inheritdoc/>
        public override void PolyBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            AppendPoints(points, PointKind.Cubic, CubicPointCount, isStroked, isSmoothJoin);
        }

        /// <inheritdoc/>
        public override void PolyQuadraticBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            AppendPoints(points, PointKind.Quadratic, QuadraticPointCount, isStroked, isSmoothJoin);
        }

        /// <inheritdoc/>
        public override void ArcTo(Point point, Size size, double rotationAngle, bool isLargeArc, SweepDirection sweepDirection, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            FinishSegment();
            var direction = sweepDirection == SweepDirection.Clockwise ? SweepDirection.Clockwise : SweepDirection.Counterclockwise;
            Add(new ArcSegment(point, size, rotationAngle, isLargeArc, direction, isStroked) { IsSmoothJoin = isSmoothJoin });
        }

        /// <inheritdoc/>
        public override void Close()
        {
            EnsureOpen();
            ((IDisposable)this).Dispose();
        }

        /// <inheritdoc/>
        internal override void DisposeCore()
        {
            if (_completed)
            {
                return;
            }

            FinishFigure();
            _completed = true;
            owner.Complete(_path);
        }

        /// <summary>Adds a segment to the current figure.</summary>
        /// <param name="segment">The segment to append.</param>
        private void Add(PathSegment segment)
        {
            EnsureOpen();
            if (_figure is null)
            {
                throw new InvalidOperationException(MissingFigureMessage);
            }

            _figure.Segments.Add(segment);
        }

        /// <summary>Appends only complete point groups from a poly command.</summary>
        /// <param name="points">The supplied points.</param>
        /// <param name="kind">The sequence kind.</param>
        /// <param name="groupSize">The number of points per command.</param>
        /// <param name="isStroked">Whether the sequence is stroked.</param>
        /// <param name="isSmoothJoin">Whether joins are smooth.</param>
        private void AppendPoints(IList<Point> points, PointKind kind, int groupSize, bool isStroked, bool isSmoothJoin)
        {
            if (_figure is null)
            {
                throw new InvalidOperationException(MissingFigureMessage);
            }

            if (points is null)
            {
                return;
            }

            var count = points.Count - (points.Count % groupSize);
            if (count == 0)
            {
                return;
            }

            PreparePoints(kind, isStroked, isSmoothJoin);
            for (var index = 0; index < count; index++)
            {
                _pendingPoints.Add(points[index]);
            }
        }

        /// <summary>Begins a new batch when its kind or flags change.</summary>
        /// <param name="kind">The sequence kind.</param>
        /// <param name="isStroked">Whether the sequence is stroked.</param>
        /// <param name="isSmoothJoin">Whether joins are smooth.</param>
        private void PreparePoints(PointKind kind, bool isStroked, bool isSmoothJoin)
        {
            if (_figure is null)
            {
                throw new InvalidOperationException(MissingFigureMessage);
            }

            if (_pendingKind == kind && _pendingIsStroked == isStroked && _pendingIsSmoothJoin == isSmoothJoin)
            {
                return;
            }

            FinishSegment();
            _pendingKind = kind;
            _pendingIsStroked = isStroked;
            _pendingIsSmoothJoin = isSmoothJoin;
        }

        /// <summary>Materializes the pending point sequence as one scalar or poly segment.</summary>
        private void FinishSegment()
        {
            if (_pendingPoints.Count == 0)
            {
                return;
            }

            PathSegment segment = _pendingKind switch
            {
                PointKind.Line when _pendingPoints.Count == 1 => new LineSegment(_pendingPoints[0], _pendingIsStroked),
                PointKind.Line => new PolyLineSegment(_pendingPoints, _pendingIsStroked),
                PointKind.Cubic when _pendingPoints.Count == CubicPointCount => new BezierSegment(_pendingPoints[0], _pendingPoints[1], _pendingPoints[2], _pendingIsStroked),
                PointKind.Cubic => new PolyBezierSegment(_pendingPoints, _pendingIsStroked),
                PointKind.Quadratic when _pendingPoints.Count == QuadraticPointCount => new QuadraticBezierSegment(_pendingPoints[0], _pendingPoints[1], _pendingIsStroked),
                PointKind.Quadratic => new PolyQuadraticBezierSegment(_pendingPoints, _pendingIsStroked),
                _ => throw new InvalidOperationException("The pending point sequence has no segment kind."),
            };
            segment.IsSmoothJoin = _pendingIsSmoothJoin;
            Add(segment);
            _pendingPoints.Clear();
            _pendingKind = PointKind.None;
        }

        /// <summary>Retains the current figure in the written path.</summary>
        private void FinishFigure()
        {
            FinishSegment();
            if (_figure is null)
            {
                return;
            }

            _path.Figures.Add(_figure);
            _figure = null;
        }

        /// <summary>Verifies thread ownership and that the context is writable.</summary>
        private void EnsureOpen()
        {
            VerifyAccess();
            if (!_completed)
            {
                return;
            }

            throw new ObjectDisposedException(DisposedContextName);
        }
    }
}

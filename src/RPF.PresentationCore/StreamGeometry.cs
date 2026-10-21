// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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

    /// <summary>Stores the streamed figures.</summary>
    private PathGeometry _path = new();

    /// <summary>Tracks whether a writer currently owns this geometry.</summary>
    private bool _contextOpen;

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
            EnsureContextClosed();
            SetValue(FillRuleProperty, value);
        }
    }

    /// <inheritdoc/>
    public override Rect Bounds
    {
        get
        {
            ReadPreamble();
            return base.Bounds;
        }
    }

    /// <summary>Clears the geometry's figures.</summary>
    public void Clear()
    {
        WritePreamble();
        EnsureContextClosed();
        _path = new PathGeometry { FillRule = FillRule };
        WritePostscript();
    }

    /// <inheritdoc/>
    public override bool IsEmpty()
    {
        ReadPreamble();
        return _path.IsEmpty();
    }

    /// <inheritdoc/>
    public override bool MayHaveCurves()
    {
        ReadPreamble();
        return _path.MayHaveCurves();
    }

    /// <summary>Opens a context for writing figures to this geometry.</summary>
    /// <returns>A context that writes to this geometry.</returns>
    public StreamGeometryContext Open()
    {
        WritePreamble();
        if (_contextOpen)
        {
            throw new InvalidOperationException("A stream geometry context is already open.");
        }

        _contextOpen = true;
        var builder = new StreamGeometryContextImpl(this, _path.FillRule);
        _path = builder.Path;
        return builder;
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
        stream._path = path;
        return stream;
    }

    /// <summary>Gets the retained path used by geometry algorithms.</summary>
    /// <returns>The retained path.</returns>
    internal PathGeometry GetPathGeometry()
    {
        ReadPreamble();
        return _path;
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking) => !_contextOpen && base.FreezeCore(isChecking) && Freeze(_path, isChecking);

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
        _path = ((StreamGeometry)source)._path.Clone();
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The parameter name matches the WPF reference API.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The parameter name matches the WPF reference API.")]
    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);
        _path = ((StreamGeometry)source)._path.CloneCurrentValue();
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The parameter name matches the WPF reference API.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The parameter name matches the WPF reference API.")]
    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);
        _path = (PathGeometry)((StreamGeometry)source)._path.GetAsFrozen();
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The parameter name matches the WPF reference API.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The parameter name matches the WPF reference API.")]
    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);
        _path = (PathGeometry)((StreamGeometry)source)._path.GetCurrentValueAsFrozen();
    }

    /// <summary>Updates the retained path when its fill rule changes.</summary>
    /// <param name="dependencyObject">The owning geometry.</param>
    /// <param name="args">The property change.</param>
    private static void OnFillRuleChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
        var geometry = (StreamGeometry)dependencyObject;
        geometry._path.FillRule = (FillRule)args.NewValue!;
    }

    /// <summary>Commits a completed streaming context.</summary>
    /// <param name="path">The written path.</param>
    private void Complete(PathGeometry path)
    {
        WritePreamble();
        _path = path;
        _contextOpen = false;
        WritePostscript();
    }

    /// <summary>Rejects edits while a streaming context is open.</summary>
    private void EnsureContextClosed()
    {
        if (!_contextOpen)
        {
            return;
        }

        throw new InvalidOperationException("The stream geometry cannot be changed while its context is open.");
    }

    /// <summary>Builds and commits a stream geometry on its owning thread.</summary>
    /// <param name="owner">The receiving geometry.</param>
    /// <param name="fillRule">The initial fill rule.</param>
    private sealed class StreamGeometryContextImpl(StreamGeometry owner, FillRule fillRule) : StreamGeometryContext
    {
        /// <summary>Stores the path being written.</summary>
        private readonly PathGeometry _path = new() { FillRule = fillRule };

        /// <summary>Stores the current figure until it is complete.</summary>
        private PathFigure? _figure;

        /// <summary>Indicates that the writer has committed its path.</summary>
        private bool _completed;

        /// <summary>Gets the path being written.</summary>
        internal PathGeometry Path => _path;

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
            Add(new LineSegment(point, isStroked) { IsSmoothJoin = isSmoothJoin });
        }

        /// <inheritdoc/>
        public override void BezierTo(Point point1, Point point2, Point point3, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            Add(new BezierSegment(point1, point2, point3, isStroked) { IsSmoothJoin = isSmoothJoin });
        }

        /// <inheritdoc/>
        public override void QuadraticBezierTo(Point point1, Point point2, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            Add(new QuadraticBezierSegment(point1, point2, isStroked) { IsSmoothJoin = isSmoothJoin });
        }

        /// <inheritdoc/>
        public override void PolyLineTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            Add(new PolyLineSegment(points, isStroked) { IsSmoothJoin = isSmoothJoin });
        }

        /// <inheritdoc/>
        public override void PolyBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            Add(new PolyBezierSegment(points, isStroked) { IsSmoothJoin = isSmoothJoin });
        }

        /// <inheritdoc/>
        public override void PolyQuadraticBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            Add(new PolyQuadraticBezierSegment(points, isStroked) { IsSmoothJoin = isSmoothJoin });
        }

        /// <inheritdoc/>
        public override void ArcTo(Point point, Size size, double rotationAngle, bool isLargeArc, SweepDirection sweepDirection, bool isStroked, bool isSmoothJoin)
        {
            EnsureOpen();
            Add(new ArcSegment(point, size, rotationAngle, isLargeArc, sweepDirection, isStroked) { IsSmoothJoin = isSmoothJoin });
        }

        /// <inheritdoc/>
        public override void Close()
        {
            VerifyAccess();
            if (_completed)
            {
                return;
            }

            FinishFigure();
            owner.Complete(_path);
            _completed = true;
        }

        /// <summary>Adds a segment to the current figure.</summary>
        /// <param name="segment">The segment to append.</param>
        private void Add(PathSegment segment)
        {
            EnsureOpen();
            if (_figure is null)
            {
                throw new InvalidOperationException("BeginFigure must be called before adding path segments.");
            }

            _figure.Segments.Add(segment);
        }

        /// <summary>Retains the current figure in the written path.</summary>
        private void FinishFigure()
        {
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
            ObjectDisposedException.ThrowIf(_completed, this);
        }
    }
}

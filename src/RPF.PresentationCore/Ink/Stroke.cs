// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Represents a single stroke of ink: the stylus points it passes through and the attributes it is drawn with.</summary>
public partial class Stroke : INotifyPropertyChanged
{
    /// <summary>The percentage that covers the whole of a stroke.</summary>
    private const int FullPercentage = 100;

    /// <summary>The divisor that turns a diameter into a radius.</summary>
    private const double HalfDivisor = 2;

    /// <summary>Stores the custom property data of the stroke.</summary>
    private ExtendedPropertyCollection _properties = new();

    /// <summary>Stores the drawing attributes of the stroke.</summary>
    private DrawingAttributes _drawingAttributes;

    /// <summary>Stores the stylus points of the stroke.</summary>
    private StylusPointCollection _stylusPoints;

    /// <summary>Stores the subscribers to the drawing attributes changed event.</summary>
    private PropertyDataChangedEventHandler _drawingAttributesChanged;

    /// <summary>Stores the subscribers to the drawing attributes replaced event.</summary>
    private DrawingAttributesReplacedEventHandler _drawingAttributesReplaced;

    /// <summary>Stores the subscribers to the invalidated event.</summary>
    private EventHandler _invalidated;

    /// <summary>Stores the subscribers to the property data changed event.</summary>
    private PropertyDataChangedEventHandler _propertyDataChanged;

    /// <summary>Stores the subscribers to the stylus points changed event.</summary>
    private EventHandler _stylusPointsChanged;

    /// <summary>Stores the subscribers to the stylus points replaced event.</summary>
    private StylusPointsReplacedEventHandler _stylusPointsReplaced;

    /// <summary>Stores the subscribers to the property changed event.</summary>
    private PropertyChangedEventHandler _propertyChanged;

    /// <summary>Initializes a new instance of the <see cref="Stroke"/> class with default drawing attributes.</summary>
    /// <param name="stylusPoints">The stylus points of the stroke, which must not be empty.</param>
    public Stroke(StylusPointCollection stylusPoints)
        : this(stylusPoints, new DrawingAttributes())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Stroke"/> class.</summary>
    /// <param name="stylusPoints">The stylus points of the stroke, which must not be empty.</param>
    /// <param name="drawingAttributes">The drawing attributes of the stroke.</param>
    public Stroke(StylusPointCollection stylusPoints, DrawingAttributes drawingAttributes)
    {
        _stylusPoints = StrokeAlgorithms.RequireStylusPoints(stylusPoints);
        _stylusPoints.Changed += OnStylusPointsCollectionChanged;
        ArgumentNullException.ThrowIfNull(drawingAttributes);
        _drawingAttributes = drawingAttributes;
        _drawingAttributes.AttributeChanged += OnDrawingAttributesAttributeChanged;
    }

    /// <summary>Initializes a new instance of the <see cref="Stroke"/> class that holds extended properties that were read from a stream.</summary>
    /// <param name="stylusPoints">The stylus points of the stroke, which must not be empty.</param>
    /// <param name="drawingAttributes">The drawing attributes of the stroke.</param>
    /// <param name="extendedProperties">The custom property data of the stroke, or null when it has none.</param>
    internal Stroke(StylusPointCollection stylusPoints, DrawingAttributes drawingAttributes, ExtendedPropertyCollection extendedProperties)
        : this(stylusPoints, drawingAttributes)
    {
        _properties = extendedProperties ?? _properties;
    }

    /// <summary>Occurs when the drawing attributes of the stroke change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the PropertyDataChangedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the PropertyDataChangedEventHandler delegate identity.")]
    public event PropertyDataChangedEventHandler DrawingAttributesChanged
    {
        add => _drawingAttributesChanged += value;
        remove => _drawingAttributesChanged -= value;
    }

    /// <summary>Occurs when the drawing attributes of the stroke are replaced.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the DrawingAttributesReplacedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the DrawingAttributesReplacedEventHandler delegate identity.")]
    public event DrawingAttributesReplacedEventHandler DrawingAttributesReplaced
    {
        add => _drawingAttributesReplaced += value;
        remove => _drawingAttributesReplaced -= value;
    }

    /// <summary>Occurs when the stroke changes in a way that its drawing or hit testing depends on.</summary>
    public event EventHandler Invalidated
    {
        add => _invalidated += value;
        remove => _invalidated -= value;
    }

    /// <summary>Occurs when custom property data of the stroke is added, replaced, or removed.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the PropertyDataChangedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the PropertyDataChangedEventHandler delegate identity.")]
    public event PropertyDataChangedEventHandler PropertyDataChanged
    {
        add => _propertyDataChanged += value;
        remove => _propertyDataChanged -= value;
    }

    /// <summary>Occurs when the stylus points of the stroke change.</summary>
    public event EventHandler StylusPointsChanged
    {
        add => _stylusPointsChanged += value;
        remove => _stylusPointsChanged -= value;
    }

    /// <summary>Occurs when the stylus points of the stroke are replaced.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the StylusPointsReplacedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the StylusPointsReplacedEventHandler delegate identity.")]
    public event StylusPointsReplacedEventHandler StylusPointsReplaced
    {
        add => _stylusPointsReplaced += value;
        remove => _stylusPointsReplaced -= value;
    }

    /// <summary>Occurs when a property of the stroke changes.</summary>
    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    /// <summary>Gets or sets the drawing attributes of the stroke, which cannot be null.</summary>
    public DrawingAttributes DrawingAttributes
    {
        get => _drawingAttributes;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(value, _drawingAttributes))
            {
                return;
            }

            var previous = _drawingAttributes;
            previous.AttributeChanged -= OnDrawingAttributesAttributeChanged;
            _drawingAttributes = value;
            _drawingAttributes.AttributeChanged += OnDrawingAttributesAttributeChanged;
            OnDrawingAttributesReplaced(new(value, previous));
            OnInvalidated(EventArgs.Empty);
        }
    }

    /// <summary>Gets or sets the stylus points of the stroke, which must not be empty.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2305", Justification = "Preserves the WPF public setter of the stylus points.")]
    public StylusPointCollection StylusPoints
    {
        get => _stylusPoints;
        set
        {
            var points = StrokeAlgorithms.RequireStylusPoints(value);
            if (ReferenceEquals(points, _stylusPoints))
            {
                return;
            }

            var previous = _stylusPoints;
            previous.Changed -= OnStylusPointsCollectionChanged;
            _stylusPoints = points;
            _stylusPoints.Changed += OnStylusPointsCollectionChanged;
            OnStylusPointsReplaced(new(points, previous));
            OnInvalidated(EventArgs.Empty);
        }
    }

    /// <summary>Gets the custom property data of the stroke.</summary>
    internal ExtendedPropertyCollection ExtendedProperties => _properties;

    /// <summary>Adds custom property data to the stroke.</summary>
    /// <param name="propertyDataId">The identifier of the property data, which must not be empty.</param>
    /// <param name="propertyData">The property data, which must not be null.</param>
    public void AddPropertyData(Guid propertyDataId, object propertyData)
    {
        var previous = _properties.Set(propertyDataId, propertyData);
        OnPropertyDataChanged(new(propertyDataId, propertyData, previous));
    }

    /// <summary>Creates a copy of the stroke that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public virtual Stroke Clone()
    {
        var clone = new Stroke(_stylusPoints.Clone(), _drawingAttributes.Clone());
        clone._properties = _properties.Clone();
        return clone;
    }

    /// <summary>Reports whether the stroke has custom property data for an identifier.</summary>
    /// <param name="propertyDataId">The identifier to find.</param>
    /// <returns>Whether the property data exists.</returns>
    public bool ContainsPropertyData(Guid propertyDataId) => _properties.Contains(propertyDataId);

    /// <summary>Draws the stroke with its drawing attributes.</summary>
    /// <param name="context">The drawing context to draw into.</param>
    public void Draw(DrawingContext context) => Draw(context, _drawingAttributes);

    /// <summary>Draws the stroke with the drawing attributes provided.</summary>
    /// <param name="drawingContext">The drawing context to draw into.</param>
    /// <param name="drawingAttributes">The drawing attributes to draw with.</param>
    public void Draw(DrawingContext drawingContext, DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        ArgumentNullException.ThrowIfNull(drawingAttributes);
        if (drawingAttributes.IsHighlighter)
        {
            DrawHighlighter(drawingContext, false);
            return;
        }

        DrawCore(drawingContext, drawingAttributes);
    }

    /// <summary>Gets the Bezier control points that approximate the path of the stroke through its stylus points.</summary>
    /// <returns>The control points.</returns>
    public StylusPointCollection GetBezierStylusPoints() =>
        new(StrokeAlgorithms.BezierPoints(StrokeAlgorithms.Positions(_stylusPoints)));

    /// <summary>Gets the bounds that the stroke covers.</summary>
    /// <returns>The bounds, or <see cref="Rect.Empty"/> when the stroke has no points.</returns>
    public virtual Rect GetBounds() => StrokeAlgorithms.Bounds(_stylusPoints, _drawingAttributes);

    /// <summary>Gets the parts of the stroke that lie inside a lasso.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    /// <returns>The clipped strokes.</returns>
    public StrokeCollection GetClipResult(IEnumerable<Point> lassoPoints) =>
        SplitByPredicate(InsideLasso(StrokeAlgorithms.ToPolygon(lassoPoints)));

    /// <summary>Gets the parts of the stroke that lie inside bounds.</summary>
    /// <param name="bounds">The bounds to clip to.</param>
    /// <returns>The clipped strokes.</returns>
    public StrokeCollection GetClipResult(Rect bounds) => SplitByBounds(bounds, inside: true);

    /// <summary>Gets the parts of the stroke that remain after erasing the parts inside a lasso.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    /// <returns>The remaining strokes.</returns>
    public StrokeCollection GetEraseResult(IEnumerable<Point> lassoPoints)
    {
        var polygon = StrokeAlgorithms.ToPolygon(lassoPoints);
        return SplitByPredicate(index => !StrokeAlgorithms.InsidePolygon(polygon, _stylusPoints[index].X, _stylusPoints[index].Y));
    }

    /// <summary>Gets the parts of the stroke that remain after an eraser passes along a path.</summary>
    /// <param name="eraserPath">The path the eraser follows.</param>
    /// <param name="eraserShape">The shape of the eraser.</param>
    /// <returns>The remaining strokes.</returns>
    public StrokeCollection GetEraseResult(IEnumerable<Point> eraserPath, StylusShape eraserShape)
    {
        ArgumentNullException.ThrowIfNull(eraserShape);
        var path = StrokeAlgorithms.ToPositions(eraserPath);
        var reach = StrokeAlgorithms.TipRadius(_drawingAttributes) + StrokeAlgorithms.ShapeRadius(eraserShape);
        var positions = StrokeAlgorithms.Positions(_stylusPoints);
        return SplitByPredicate(index => !StrokeAlgorithms.IsWithin(positions[index], path, reach));
    }

    /// <summary>Gets the parts of the stroke that remain after erasing the parts inside bounds.</summary>
    /// <param name="bounds">The bounds to erase.</param>
    /// <returns>The remaining strokes.</returns>
    public StrokeCollection GetEraseResult(Rect bounds) => SplitByBounds(bounds, inside: false);

    /// <summary>Gets the geometry that the stroke covers, using its drawing attributes.</summary>
    /// <returns>The geometry.</returns>
    public Geometry GetGeometry() => GetGeometry(_drawingAttributes);

    /// <summary>Gets the geometry that the stroke covers, using the drawing attributes provided.</summary>
    /// <param name="drawingAttributes">The drawing attributes that give the stroke its shape.</param>
    /// <returns>The geometry.</returns>
    public Geometry GetGeometry(DrawingAttributes drawingAttributes)
    {
        ArgumentNullException.ThrowIfNull(drawingAttributes);
        return StrokeAlgorithms.Geometry(_stylusPoints, drawingAttributes);
    }

    /// <summary>Gets the identifiers of the custom property data, in the order they were added.</summary>
    /// <returns>The identifiers.</returns>
    public Guid[] GetPropertyDataIds() => _properties.Ids();

    /// <summary>Gets the custom property data for an identifier.</summary>
    /// <param name="propertyDataId">The identifier of the property data.</param>
    /// <returns>The property data.</returns>
    public object GetPropertyData(Guid propertyDataId) => _properties.Get(propertyDataId);

    /// <summary>Reports whether the stroke covers a lasso by at least a percentage of its points.</summary>
    /// <param name="lassoPoints">The vertices of the lasso, in order.</param>
    /// <param name="percentageWithinLasso">The percentage of the stroke that must be inside the lasso, from zero to 100.</param>
    /// <returns>Whether the stroke is hit.</returns>
    public bool HitTest(IEnumerable<Point> lassoPoints, int percentageWithinLasso)
    {
        StrokeAlgorithms.RequirePercentage(percentageWithinLasso);
        var polygon = StrokeAlgorithms.ToPolygon(lassoPoints);
        var inside = 0;
        for (var index = 0; index < _stylusPoints.Count; index++)
        {
            if (StrokeAlgorithms.InsidePolygon(polygon, _stylusPoints[index].X, _stylusPoints[index].Y))
            {
                inside++;
            }
        }

        return Percentage(inside) >= percentageWithinLasso;
    }

    /// <summary>Reports whether an eraser path with a shape passes over the stroke.</summary>
    /// <param name="path">The path of the eraser.</param>
    /// <param name="stylusShape">The shape of the eraser.</param>
    /// <returns>Whether the stroke is hit.</returns>
    public bool HitTest(IEnumerable<Point> path, StylusShape stylusShape)
    {
        ArgumentNullException.ThrowIfNull(stylusShape);
        var positions = StrokeAlgorithms.ToPositions(path);
        var reach = StrokeAlgorithms.TipRadius(_drawingAttributes) + StrokeAlgorithms.ShapeRadius(stylusShape);
        var strokePositions = StrokeAlgorithms.Positions(_stylusPoints);
        foreach (var position in positions)
        {
            if (StrokeAlgorithms.IsWithin(position, strokePositions, reach))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reports whether a point lies within the stroke.</summary>
    /// <param name="point">The point to test.</param>
    /// <returns>Whether the stroke is hit.</returns>
    public bool HitTest(Point point) => HitTest(point, 0);

    /// <summary>Reports whether a circle of a diameter around a point lies within the stroke.</summary>
    /// <param name="point">The centre of the circle.</param>
    /// <param name="diameter">The diameter of the circle.</param>
    /// <returns>Whether the stroke is hit.</returns>
    public bool HitTest(Point point, double diameter) =>
        StrokeAlgorithms.IsWithin(point, StrokeAlgorithms.Positions(_stylusPoints), StrokeAlgorithms.TipRadius(_drawingAttributes) + (diameter / HalfDivisor));

    /// <summary>Reports whether the stroke has at least a percentage of its points within bounds.</summary>
    /// <param name="bounds">The bounds to test.</param>
    /// <param name="percentageWithinBounds">The percentage of the stroke that must be within the bounds, from zero to 100.</param>
    /// <returns>Whether the stroke is hit.</returns>
    public bool HitTest(Rect bounds, int percentageWithinBounds)
    {
        StrokeAlgorithms.RequirePercentage(percentageWithinBounds);
        var inside = 0;
        for (var index = 0; index < _stylusPoints.Count; index++)
        {
            if (bounds.Contains(_stylusPoints[index].X, _stylusPoints[index].Y))
            {
                inside++;
            }
        }

        return Percentage(inside) >= percentageWithinBounds;
    }

    /// <summary>Transforms the stroke, and optionally its stylus tip.</summary>
    /// <param name="transformMatrix">The transform to apply.</param>
    /// <param name="applyToStylusTip">Whether the transform also applies to the stylus tip.</param>
    public virtual void Transform(Matrix transformMatrix, bool applyToStylusTip)
    {
        for (var index = 0; index < _stylusPoints.Count; index++)
        {
            var point = _stylusPoints[index];
            var moved = transformMatrix.Transform(new Point(point.X, point.Y));
            _stylusPoints[index] = new(moved.X, moved.Y, point.PressureFactor);
        }

        if (applyToStylusTip)
        {
            var linear = new Matrix(transformMatrix.M11, transformMatrix.M12, transformMatrix.M21, transformMatrix.M22, 0, 0);
            _drawingAttributes.StylusTipTransform = Matrix.Multiply(_drawingAttributes.StylusTipTransform, linear);
        }

        OnInvalidated(EventArgs.Empty);
    }

    /// <summary>Removes custom property data from the stroke.</summary>
    /// <param name="propertyDataId">The identifier of the property data to remove.</param>
    public void RemovePropertyData(Guid propertyDataId)
    {
        var previous = _properties.Remove(propertyDataId);
        OnPropertyDataChanged(new(propertyDataId, null, previous));
    }

    /// <summary>Draws the stroke into a drawing context with the drawing attributes provided.</summary>
    /// <param name="context">The drawing context to draw into.</param>
    /// <param name="drawingAttributes">The drawing attributes to draw with.</param>
    protected virtual void DrawCore(DrawingContext context, DrawingAttributes drawingAttributes)
    {
        if (_drawAsHollow)
        {
            DrawHollow(context, drawingAttributes);
            return;
        }

        context.DrawGeometry(new SolidColorBrush(drawingAttributes.Color), null, GetGeometry(drawingAttributes));
    }

    /// <summary>Raises the drawing attributes changed event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDrawingAttributesChanged(PropertyDataChangedEventArgs e)
    {
        _drawingAttributesChanged?.Invoke(this, e);
        OnInvalidated(EventArgs.Empty);
    }

    /// <summary>Raises the drawing attributes replaced event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDrawingAttributesReplaced(DrawingAttributesReplacedEventArgs e) => _drawingAttributesReplaced?.Invoke(this, e);

    /// <summary>Raises the invalidated event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnInvalidated(EventArgs e) => _invalidated?.Invoke(this, e);

    /// <summary>Raises the property changed event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e) => _propertyChanged?.Invoke(this, e);

    /// <summary>Raises the property data changed event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPropertyDataChanged(PropertyDataChangedEventArgs e) => _propertyDataChanged?.Invoke(this, e);

    /// <summary>Raises the stylus points changed event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusPointsChanged(EventArgs e)
    {
        _stylusPointsChanged?.Invoke(this, e);
        OnInvalidated(EventArgs.Empty);
    }

    /// <summary>Raises the stylus points replaced event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusPointsReplaced(StylusPointsReplacedEventArgs e) => _stylusPointsReplaced?.Invoke(this, e);

    /// <summary>Gets a predicate that reports whether the stylus point at an index lies inside a polygon.</summary>
    /// <param name="polygon">The polygon.</param>
    /// <returns>The predicate.</returns>
    private Func<int, bool> InsideLasso(List<Point> polygon) =>
        index => StrokeAlgorithms.InsidePolygon(polygon, _stylusPoints[index].X, _stylusPoints[index].Y);

    /// <summary>Converts a count of points into a percentage of the stroke.</summary>
    /// <param name="count">The count of points.</param>
    /// <returns>The percentage.</returns>
    private int Percentage(int count) => _stylusPoints.Count == 0 ? 0 : count * FullPercentage / _stylusPoints.Count;

    /// <summary>Splits the stroke into the runs of points inside or outside bounds.</summary>
    /// <param name="bounds">The bounds.</param>
    /// <param name="inside">Whether the runs are inside the bounds, or outside them.</param>
    /// <returns>The strokes of the runs.</returns>
    private StrokeCollection SplitByBounds(Rect bounds, bool inside) =>
        SplitByPredicate(index => bounds.Contains(_stylusPoints[index].X, _stylusPoints[index].Y) == inside);

    /// <summary>Splits the stroke into strokes of the runs of points that a predicate keeps.</summary>
    /// <param name="keep">Reports whether the point at an index is kept.</param>
    /// <returns>The strokes of the runs, each with a copy of the attributes of this stroke.</returns>
    private StrokeCollection SplitByPredicate(Func<int, bool> keep)
    {
        var result = new StrokeCollection();
        foreach (var run in StrokeAlgorithms.Runs(_stylusPoints, keep))
        {
            var stroke = new Stroke(new StylusPointCollection(run), _drawingAttributes.Clone());
            stroke._properties = _properties.Clone();
            result.Add(stroke);
        }

        return result;
    }

    /// <summary>Handles a change to a drawing attribute of the stroke by raising the drawing attributes changed event.</summary>
    /// <param name="sender">The drawing attributes that changed.</param>
    /// <param name="e">The event data.</param>
    private void OnDrawingAttributesAttributeChanged(object sender, PropertyDataChangedEventArgs e) => OnDrawingAttributesChanged(e);

    /// <summary>Handles a change to the stylus point collection by raising the stylus points changed event.</summary>
    /// <param name="sender">The stylus points that changed.</param>
    /// <param name="e">The event data.</param>
    private void OnStylusPointsCollectionChanged(object sender, EventArgs e) => OnStylusPointsChanged(e);
}

#nullable restore annotations

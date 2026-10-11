// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Represents a single stroke of ink: the stylus points it passes through and the attributes it is drawn with.</summary>
public partial class Stroke : INotifyPropertyChanged
{
    /// <summary>The message of the exception that reports a matrix that cannot be inverted.</summary>
    private const string MatrixNotInvertibleMessage = "The specified Matrix must be invertible.";

    /// <summary>The message of the exception that reports a matrix with a member that is not a number.</summary>
    private const string MatrixContainsNaNMessage = "NaN is not a valid value for Matrix member.";

    /// <summary>The message of the exception that reports a matrix with an infinite member.</summary>
    private const string MatrixContainsInfinityMessage = "Infinity member value is not valid in Matrix.";

    /// <summary>The name of the drawing attributes property.</summary>
    private const string DrawingAttributesName = "DrawingAttributes";

    /// <summary>The name of the stylus points property.</summary>
    private const string StylusPointsName = "StylusPoints";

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
            _drawingAttributes.AttributeChanged -= OnDrawingAttributesAttributeChanged;
            var previous = _drawingAttributes;
            _drawingAttributes = value;
            if (!DrawingAttributes.GeometricallyEqual(previous, value))
            {
                _cachedGeometry = null;
                _cachedBounds = Rect.Empty;
            }

            _drawingAttributes.AttributeChanged += OnDrawingAttributesAttributeChanged;
            OnDrawingAttributesReplaced(new(value, previous));
            OnInvalidated(EventArgs.Empty);
            OnPropertyChanged(new(DrawingAttributesName));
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
            _cachedGeometry = null;
            _cachedBounds = Rect.Empty;
            var previous = _stylusPoints;
            previous.Changed -= OnStylusPointsCollectionChanged;
            _stylusPoints = points;
            _stylusPoints.Changed += OnStylusPointsCollectionChanged;
            OnStylusPointsReplaced(new(points, previous));
            OnInvalidated(EventArgs.Empty);
            OnPropertyChanged(new(StylusPointsName));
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
        var clone = new Stroke(_cloneStylusPoints ? _stylusPoints.Clone() : _stylusPoints, _drawingAttributes.Clone());
        clone._properties = _properties.Clone();
        return clone;
    }

    /// <summary>Reports whether the stroke has custom property data for an identifier.</summary>
    /// <param name="propertyDataId">The identifier to find.</param>
    /// <returns>Whether the property data exists.</returns>
    public bool ContainsPropertyData(Guid propertyDataId) => _properties.Contains(propertyDataId);

    /// <summary>Draws the stroke with its drawing attributes.</summary>
    /// <param name="context">The drawing context to draw into.</param>
    public void Draw(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Draw(context, _drawingAttributes);
    }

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

    /// <summary>Gets the identifiers of the custom property data, in the order they were added.</summary>
    /// <returns>The identifiers.</returns>
    public Guid[] GetPropertyDataIds() => _properties.Ids();

    /// <summary>Gets the custom property data for an identifier.</summary>
    /// <param name="propertyDataId">The identifier of the property data.</param>
    /// <returns>The property data.</returns>
    public object GetPropertyData(Guid propertyDataId) => _properties.Get(propertyDataId);

    /// <summary>Transforms the stroke, and optionally its stylus tip.</summary>
    /// <param name="transformMatrix">The transform to apply.</param>
    /// <param name="applyToStylusTip">Whether the transform also applies to the stylus tip.</param>
    public virtual void Transform(Matrix transformMatrix, bool applyToStylusTip)
    {
        if (transformMatrix.IsIdentity)
        {
            return;
        }

        ValidateTransform(transformMatrix);
        _cachedGeometry = null;
        _cachedBounds = Rect.Empty;
        _delayRaiseInvalidated = applyToStylusTip;
        try
        {
            _stylusPoints.Transform(transformMatrix);
            if (applyToStylusTip)
            {
                ApplyTransformToStylusTip(transformMatrix);
            }

            if (_delayRaiseInvalidated)
            {
                OnInvalidated(EventArgs.Empty);
            }
        }
        finally
        {
            _delayRaiseInvalidated = false;
        }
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
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(drawingAttributes);
        if (_drawAsHollow)
        {
            DrawHollow(context, drawingAttributes);
            return;
        }

        var brush = new SolidColorBrush(drawingAttributes.Color);
        brush.Freeze();
        context.DrawGeometry(brush, null, GetGeometry(drawingAttributes));
    }

    /// <summary>Raises the drawing attributes changed event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDrawingAttributesChanged(PropertyDataChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _drawingAttributesChanged?.Invoke(this, e);
    }

    /// <summary>Raises the drawing attributes replaced event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDrawingAttributesReplaced(DrawingAttributesReplacedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _drawingAttributesReplaced?.Invoke(this, e);
    }

    /// <summary>Raises the invalidated event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnInvalidated(EventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _invalidated?.Invoke(this, e);
    }

    /// <summary>Raises the property changed event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e) => _propertyChanged?.Invoke(this, e);

    /// <summary>Raises the property data changed event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPropertyDataChanged(PropertyDataChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _propertyDataChanged?.Invoke(this, e);
    }

    /// <summary>Raises the stylus points changed event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusPointsChanged(EventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _stylusPointsChanged?.Invoke(this, e);
    }

    /// <summary>Raises the stylus points replaced event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStylusPointsReplaced(StylusPointsReplacedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        _stylusPointsReplaced?.Invoke(this, e);
    }

    /// <summary>Determines whether a matrix has a member that is not a number.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>Whether a member is NaN.</returns>
    private static bool ContainsNaN(Matrix matrix) =>
        double.IsNaN(matrix.M11) || double.IsNaN(matrix.M12) || double.IsNaN(matrix.M21)
        || double.IsNaN(matrix.M22) || double.IsNaN(matrix.OffsetX) || double.IsNaN(matrix.OffsetY);

    /// <summary>Determines whether a matrix has an infinite member.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>Whether a member is infinite.</returns>
    private static bool ContainsInfinity(Matrix matrix) =>
        double.IsInfinity(matrix.M11) || double.IsInfinity(matrix.M12) || double.IsInfinity(matrix.M21)
        || double.IsInfinity(matrix.M22) || double.IsInfinity(matrix.OffsetX) || double.IsInfinity(matrix.OffsetY);

    /// <summary>Checks that a transform can be applied to a stroke.</summary>
    /// <param name="matrix">The transform.</param>
    private static void ValidateTransform(Matrix matrix)
    {
        if (!matrix.HasInverse)
        {
            throw new ArgumentException(MatrixNotInvertibleMessage, nameof(matrix));
        }

        if (ContainsNaN(matrix))
        {
            throw new ArgumentException(MatrixContainsNaNMessage, nameof(matrix));
        }

        if (!ContainsInfinity(matrix))
        {
            return;
        }

        throw new ArgumentException(MatrixContainsInfinityMessage, nameof(matrix));
    }

    /// <summary>Applies the linear part of a transform to the stylus tip transform of the drawing attributes.</summary>
    /// <param name="transformMatrix">The transform that was applied to the points.</param>
    private void ApplyTransformToStylusTip(Matrix transformMatrix)
    {
        var tip = _drawingAttributes.StylusTipTransform;
        transformMatrix.OffsetX = 0;
        transformMatrix.OffsetY = 0;
        tip *= transformMatrix;
        if (!tip.HasInverse)
        {
            return;
        }

        _drawingAttributes.StylusTipTransform = tip;
    }

    /// <summary>Handles a change to a drawing attribute of the stroke by raising the drawing attributes changed event.</summary>
    /// <param name="sender">The drawing attributes that changed.</param>
    /// <param name="e">The event data.</param>
    private void OnDrawingAttributesAttributeChanged(object sender, PropertyDataChangedEventArgs e)
    {
        if (DrawingAttributes.IsGeometricalDaGuid(e.PropertyGuid))
        {
            _cachedGeometry = null;
            _cachedBounds = Rect.Empty;
        }

        OnDrawingAttributesChanged(e);
        if (_delayRaiseInvalidated)
        {
            return;
        }

        OnInvalidated(EventArgs.Empty);
    }

    /// <summary>Handles a change to the stylus point collection by raising the stylus points changed event.</summary>
    /// <param name="sender">The stylus points that changed.</param>
    /// <param name="e">The event data.</param>
    private void OnStylusPointsCollectionChanged(object sender, EventArgs e)
    {
        _cachedGeometry = null;
        _cachedBounds = Rect.Empty;
        OnStylusPointsChanged(EventArgs.Empty);
        if (_delayRaiseInvalidated)
        {
            return;
        }

        OnInvalidated(EventArgs.Empty);
    }
}

#nullable restore annotations

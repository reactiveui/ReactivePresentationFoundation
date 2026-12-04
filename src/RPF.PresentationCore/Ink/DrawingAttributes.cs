// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Ink.Serialization;
using System.Windows.Media;
using MS.Internal.Ink;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Describes how a stroke is drawn: its color, stylus tip, size, highlighting, and any custom property data.</summary>
public class DrawingAttributes : INotifyPropertyChanged
{
    /// <summary>The smallest width a stroke can have.</summary>
    public static readonly double MinWidth = 3.77952755905512E-05;

    /// <summary>The largest width a stroke can have.</summary>
    public static readonly double MaxWidth = 162329.461417323;

    /// <summary>The smallest height a stroke can have.</summary>
    public static readonly double MinHeight = 3.77952755905512E-05;

    /// <summary>The largest height a stroke can have.</summary>
    public static readonly double MaxHeight = 162329.461417323;

    /// <summary>The number of fraction steps per unit that the Ink Serialized Format keeps of a width or height.</summary>
    internal const float StylusPrecision = 1000.0F;

    /// <summary>The width that a new stroke has.</summary>
    internal const double DefaultWidth = DefaultSize;

    /// <summary>The height that a new stroke has.</summary>
    internal const double DefaultHeight = DefaultSize;

    /// <summary>The width and height a new stroke has.</summary>
    private const double DefaultSize = 2.0031496062992127;

    /// <summary>Stores the custom property data.</summary>
    private ExtendedPropertyCollection _properties = new();

    /// <summary>Stores the raster operation of the first version of the Ink Serialized Format.</summary>
    private uint _rasterOperation = DrawingAttributeSerializer.RasterOperationDefaultV1;

    /// <summary>Stores the curve fitting error, or null when it was not set.</summary>
    private int? _fittingError;

    /// <summary>Stores whether the height was set to the width to keep the look of a circular pen of the first version of the format.</summary>
    private bool _heightChangedForCompatabity;

    /// <summary>Stores the color.</summary>
    private Color _color = Colors.Black;

    /// <summary>Stores the drawing flags.</summary>
    private DrawingFlags _flags = DrawingFlags.AntiAliased;

    /// <summary>Stores the width.</summary>
    private double _width = DefaultSize;

    /// <summary>Stores the height.</summary>
    private double _height = DefaultSize;

    /// <summary>Stores whether the stroke is a highlighter.</summary>
    private bool _isHighlighter;

    /// <summary>Stores the stylus tip.</summary>
    private StylusTip _stylusTip = StylusTip.Ellipse;

    /// <summary>Stores the stylus tip transform.</summary>
    private Matrix _stylusTipTransform = Matrix.Identity;

    /// <summary>Stores the subscribers to the attribute change event.</summary>
    private PropertyDataChangedEventHandler _attributeChanged;

    /// <summary>Stores the subscribers to the property data change event.</summary>
    private PropertyDataChangedEventHandler _propertyDataChanged;

    /// <summary>Stores the subscribers to the property change event.</summary>
    private PropertyChangedEventHandler _propertyChanged;

    /// <summary>Occurs when a drawing attribute changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the PropertyDataChangedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the PropertyDataChangedEventHandler delegate identity.")]
    public event PropertyDataChangedEventHandler AttributeChanged
    {
        add => _attributeChanged += value;
        remove => _attributeChanged -= value;
    }

    /// <summary>Occurs when custom property data is added, replaced, or removed.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the PropertyDataChangedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the PropertyDataChangedEventHandler delegate identity.")]
    public event PropertyDataChangedEventHandler PropertyDataChanged
    {
        add => _propertyDataChanged += value;
        remove => _propertyDataChanged -= value;
    }

    /// <summary>Occurs when a drawing attribute property changes.</summary>
    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    /// <summary>Gets or sets the color of the stroke.</summary>
    public Color Color
    {
        get => _color;
        set
        {
            if (_color == value)
            {
                return;
            }

            var previous = _color;
            _color = value;
            OnPropertyChanged(new(nameof(Color)));
            OnAttributeChanged(new(DrawingAttributeIds.Color, value, previous));
        }
    }

    /// <summary>Gets or sets whether the stroke is fitted to a curve.</summary>
    public bool FitToCurve
    {
        get => (_flags & DrawingFlags.FitToCurve) != 0;
        set => SetFlag(DrawingFlags.FitToCurve, value, nameof(FitToCurve));
    }

    /// <summary>Gets or sets the height of the stroke.</summary>
    public double Height
    {
        get => _height;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, MinHeight, nameof(Height));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxHeight, nameof(Height));
            if (SameValue(_height, value))
            {
                return;
            }

            var previous = _height;
            _height = value;
            OnPropertyChanged(new(nameof(Height)));
            OnAttributeChanged(new(DrawingAttributeIds.StylusHeight, value, previous));
        }
    }

    /// <summary>Gets or sets whether stylus pressure is ignored.</summary>
    public bool IgnorePressure
    {
        get => (_flags & DrawingFlags.IgnorePressure) != 0;
        set => SetFlag(DrawingFlags.IgnorePressure, value, nameof(IgnorePressure));
    }

    /// <summary>Gets or sets whether the stroke is a highlighter.</summary>
    public bool IsHighlighter
    {
        get => _isHighlighter;
        set
        {
            _rasterOperation = value ? DrawingAttributeSerializer.RasterOperationMaskPen : DrawingAttributeSerializer.RasterOperationDefaultV1;
            if (_isHighlighter == value)
            {
                return;
            }

            var previous = _isHighlighter;
            _isHighlighter = value;
            OnPropertyChanged(new(nameof(IsHighlighter)));
            OnAttributeChanged(new(DrawingAttributeIds.IsHighlighter, value, previous));
        }
    }

    /// <summary>Gets or sets the shape of the stylus tip.</summary>
    public StylusTip StylusTip
    {
        get => _stylusTip;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new InvalidEnumArgumentException(nameof(value), (int)value, typeof(StylusTip));
            }

            if (_stylusTip == value)
            {
                return;
            }

            var previous = _stylusTip;
            _stylusTip = value;
            OnPropertyChanged(new(nameof(StylusTip)));
            OnAttributeChanged(new(DrawingAttributeIds.StylusTip, value, previous));
        }
    }

    /// <summary>Gets or sets the transform applied to the stylus tip, which must be invertible and must not translate.</summary>
    public Matrix StylusTipTransform
    {
        get => _stylusTipTransform;
        set
        {
            if (_stylusTipTransform == value)
            {
                return;
            }

            var error = TransformError(value);
            if (error is not null)
            {
                throw new ArgumentException(error, nameof(value));
            }

            var previous = _stylusTipTransform;
            _stylusTipTransform = value;
            OnPropertyChanged(new(nameof(StylusTipTransform)));
            OnAttributeChanged(new(DrawingAttributeIds.StylusTipTransform, value, previous));
        }
    }

    /// <summary>Gets or sets the width of the stroke.</summary>
    public double Width
    {
        get => _width;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, MinWidth, nameof(Width));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxWidth, nameof(Width));
            if (SameValue(_width, value))
            {
                return;
            }

            var previous = _width;
            _width = value;
            OnPropertyChanged(new(nameof(Width)));
            OnAttributeChanged(new(DrawingAttributeIds.StylusWidth, value, previous));
        }
    }

    /// <summary>Gets or sets the drawing flags, which the Ink Serialized Format stores as a whole.</summary>
    internal DrawingFlags DrawingFlags
    {
        get => _flags;
        set => _flags = value;
    }

    /// <summary>Gets the stylus shape that the width, height, tip and tip transform describe.</summary>
    internal StylusShape StylusShape
    {
        get
        {
            StylusShape shape = _stylusTip == StylusTip.Rectangle ? new RectangleStylusShape(_width, _height) : new EllipseStylusShape(_width, _height);
            shape.Transform = _stylusTipTransform;
            return shape;
        }
    }

    /// <summary>Gets or sets the curve fitting error, which is zero until it is set.</summary>
    internal int FittingError
    {
        get => _fittingError.GetValueOrDefault();
        set => _fittingError = value;
    }

    /// <summary>Gets a value indicating whether the curve fitting error was set.</summary>
    internal bool HasFittingError => _fittingError.HasValue;

    /// <summary>Gets or sets the raster operation of the first version of the Ink Serialized Format, which is 9 for a highlighter.</summary>
    internal uint RasterOperation
    {
        get => _rasterOperation;
        set => _rasterOperation = value;
    }

    /// <summary>Gets or sets a value indicating whether the height was set to the width when the attributes were read.</summary>
    internal bool HeightChangedForCompatabity
    {
        get => _heightChangedForCompatabity;
        set => _heightChangedForCompatabity = value;
    }

    /// <summary>Determines whether two attribute sets are equal.</summary>
    /// <param name="first">The first attributes.</param>
    /// <param name="second">The second attributes.</param>
    /// <returns>Whether both are null, the same instance or have equal values.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2464", Justification = "WPF declares value equality operators on this mutable class.")]
    public static bool operator ==(DrawingAttributes first, DrawingAttributes second)
    {
        if (ReferenceEquals(first, second))
        {
            return true;
        }

        return first is not null && second is not null && first.Equals(second);
    }

    /// <summary>Determines whether two attribute sets differ.</summary>
    /// <param name="first">The first attributes.</param>
    /// <param name="second">The second attributes.</param>
    /// <returns>Whether the attributes differ.</returns>
    public static bool operator !=(DrawingAttributes first, DrawingAttributes second) => !Equals(first, second);

    /// <summary>Creates a copy of these attributes, including their custom property data.</summary>
    /// <returns>The copy.</returns>
    public virtual DrawingAttributes Clone()
    {
        var clone = new DrawingAttributes
        {
            _color = _color,
            _flags = _flags,
            _width = _width,
            _height = _height,
            _isHighlighter = _isHighlighter,
            _stylusTip = _stylusTip,
            _stylusTipTransform = _stylusTipTransform,
            _rasterOperation = _rasterOperation,
            _fittingError = _fittingError,
            _heightChangedForCompatabity = _heightChangedForCompatabity,
        };
        clone._properties = _properties.Clone();
        return clone;
    }

    /// <summary>Adds or replaces custom property data.</summary>
    /// <param name="propertyDataId">The identifier of the property data, which must not be empty.</param>
    /// <param name="propertyData">The property data, which must not be null.</param>
    public void AddPropertyData(Guid propertyDataId, object propertyData)
    {
        var previous = _properties.Set(propertyDataId, propertyData);
        OnPropertyDataChanged(new(propertyDataId, propertyData, previous));
    }

    /// <summary>Removes custom property data.</summary>
    /// <param name="propertyDataId">The identifier of the property data to remove.</param>
    public void RemovePropertyData(Guid propertyDataId)
    {
        var previous = _properties.Remove(propertyDataId);
        OnPropertyDataChanged(new(propertyDataId, null, previous));
    }

    /// <summary>Reports whether custom property data exists for an identifier.</summary>
    /// <param name="propertyDataId">The identifier to find.</param>
    /// <returns>Whether the property data exists.</returns>
    public bool ContainsPropertyData(Guid propertyDataId) => _properties.Contains(propertyDataId);

    /// <summary>Gets the custom property data for an identifier.</summary>
    /// <param name="propertyDataId">The identifier of the property data.</param>
    /// <returns>The property data.</returns>
    public object GetPropertyData(Guid propertyDataId) => _properties.Get(propertyDataId);

    /// <summary>Gets the identifiers of the custom property data, in the order they were added.</summary>
    /// <returns>The identifiers.</returns>
    public Guid[] GetPropertyDataIds() => _properties.Ids();

    /// <summary>Reports whether these attributes equal another object, which holds equal attributes and property data.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>Whether the attributes are equal.</returns>
    public override bool Equals(object obj)
    {
        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        if (obj is not DrawingAttributes other)
        {
            return false;
        }

        return SameAppearance(other) && _fittingError == other._fittingError && _properties.ValueEquals(other._properties);
    }

    /// <summary>Gets a hash code for the attributes. They are mutable, so every instance shares one code, which agrees with <see cref="Equals(object)"/>.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => typeof(DrawingAttributes).GetHashCode();

    /// <summary>Reports whether two attribute sets lead to the same geometry for a stroke.</summary>
    /// <param name="left">The first attributes.</param>
    /// <param name="right">The second attributes.</param>
    /// <returns>Whether the stylus tip, tip transform, size and drawing flags agree.</returns>
    internal static bool GeometricallyEqual(DrawingAttributes left, DrawingAttributes right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        return left._stylusTip == right._stylusTip
            && left._stylusTipTransform == right._stylusTipTransform
            && DoubleUtil.AreClose(left._width, right._width)
            && DoubleUtil.AreClose(left._height, right._height)
            && left._flags == right._flags;
    }

    /// <summary>Reports whether a changed attribute identifier changes the geometry of a stroke.</summary>
    /// <param name="guid">The identifier of the attribute.</param>
    /// <returns>Whether the attribute affects the geometry.</returns>
    internal static bool IsGeometricalDaGuid(Guid guid) =>
        guid == DrawingAttributeIds.StylusHeight || guid == DrawingAttributeIds.StylusWidth || guid == DrawingAttributeIds.StylusTipTransform
        || guid == DrawingAttributeIds.StylusTip || guid == DrawingAttributeIds.DrawingFlags;

    /// <summary>Gets the property data that the Ink Serialized Format stores besides the color, size, flags and fitting error, in the order it is written.</summary>
    /// <returns>The stylus tip transform and the stylus tip when they differ from their defaults, whether the attributes are a highlighter, and the custom property data.</returns>
    internal ExtendedPropertyCollection GetPersistedProperties()
    {
        var persisted = new ExtendedPropertyCollection();
        if (_stylusTipTransform != Matrix.Identity)
        {
            _ = persisted.Set(DrawingAttributeIds.StylusTipTransform, _stylusTipTransform.ToString(CultureInfo.InvariantCulture));
        }

        if (_stylusTip != StylusTip.Ellipse)
        {
            _ = persisted.Set(DrawingAttributeIds.StylusTip, _stylusTip);
        }

        if (_isHighlighter)
        {
            _ = persisted.Set(DrawingAttributeIds.IsHighlighter, true);
        }

        for (var index = 0; index < _properties.Count; index++)
        {
            if (!IsDrawingAttributeId(_properties.IdAt(index)))
            {
                _ = persisted.Set(_properties.IdAt(index), _properties.ValueAt(index));
            }
        }

        return persisted;
    }

    /// <summary>Applies a property that was read from an Ink Serialized Format stream, which sets the attribute when the property is one of them.</summary>
    /// <param name="propertyDataId">The identifier of the property.</param>
    /// <param name="propertyData">The value of the property.</param>
    internal void SetDecodedPropertyData(Guid propertyDataId, object propertyData)
    {
        ExtendedPropertySerializer.Validate(propertyDataId, propertyData);
        if (propertyDataId == DrawingAttributeIds.IsHighlighter)
        {
            _isHighlighter = (bool)propertyData;
        }
        else if (propertyDataId == DrawingAttributeIds.StylusTip)
        {
            StylusTip = (StylusTip)Convert.ToInt32(propertyData, CultureInfo.InvariantCulture);
        }
        else
        {
            AddPropertyData(propertyDataId, propertyData);
        }
    }

    /// <summary>Raises the attribute change event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnAttributeChanged(PropertyDataChangedEventArgs e) => _attributeChanged?.Invoke(this, e);

    /// <summary>Raises the property change event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e) => _propertyChanged?.Invoke(this, e);

    /// <summary>Raises the property data change event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPropertyDataChanged(PropertyDataChangedEventArgs e) => _propertyDataChanged?.Invoke(this, e);

    /// <summary>Reports whether an identifier names one of the drawing attributes, which the Ink Serialized Format stores in its own way.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>Whether the identifier names a drawing attribute.</returns>
    private static bool IsDrawingAttributeId(Guid id) =>
        id == DrawingAttributeIds.Color || id == DrawingAttributeIds.DrawingFlags || id == DrawingAttributeIds.IsHighlighter
        || id == DrawingAttributeIds.StylusHeight || id == DrawingAttributeIds.StylusTip || id == DrawingAttributeIds.StylusTipTransform
        || id == DrawingAttributeIds.StylusWidth || id == KnownIds.Transparency || id == KnownIds.CurveFittingError;

    /// <summary>Gets why a stylus tip transform cannot be used, or null when it can.</summary>
    /// <param name="value">The transform to check.</param>
    /// <returns>The reason the transform is not valid, or null.</returns>
    private static string TransformError(Matrix value)
    {
        if (!value.HasInverse)
        {
            return "The specified Matrix must be invertible.";
        }

        return value.OffsetX != 0 || value.OffsetY != 0 ? "Translation is not valid." : null;
    }

    /// <summary>Reports whether two sizes hold exactly the same value.</summary>
    /// <param name="left">The first size.</param>
    /// <param name="right">The second size.</param>
    /// <returns>Whether the sizes are exactly equal.</returns>
    private static bool SameValue(double left, double right) =>
        BitConverter.DoubleToInt64Bits(left) == BitConverter.DoubleToInt64Bits(right);

    /// <summary>Reports whether other attributes have the same color, flags, size, tip and highlighter flag.</summary>
    /// <param name="other">The attributes to compare with.</param>
    /// <returns>Whether the values are equal.</returns>
    private bool SameAppearance(DrawingAttributes other) =>
        _color == other._color
        && _flags == other._flags
        && SameValue(_width, other._width)
        && SameValue(_height, other._height)
        && _isHighlighter == other._isHighlighter
        && _stylusTip == other._stylusTip
        && _stylusTipTransform == other._stylusTipTransform;

    /// <summary>Sets or clears a drawing flag, raising the change events only when the flags change.</summary>
    /// <param name="flag">The flag to set or clear.</param>
    /// <param name="value">Whether the flag is set.</param>
    /// <param name="propertyName">The name of the property that changes.</param>
    private void SetFlag(DrawingFlags flag, bool value, string propertyName)
    {
        var flags = value ? _flags | flag : _flags & ~flag;
        if (flags == _flags)
        {
            return;
        }

        var previous = _flags;
        _flags = flags;
        OnPropertyChanged(new(propertyName));
        OnAttributeChanged(new(DrawingAttributeIds.DrawingFlags, flags, previous));
    }
}

#nullable restore annotations

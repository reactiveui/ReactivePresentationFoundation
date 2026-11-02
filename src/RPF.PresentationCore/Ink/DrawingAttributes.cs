// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Media;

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

    /// <summary>The width and height a new stroke has.</summary>
    private const double DefaultSize = 2.0031496062992127;

    /// <summary>Stores the custom property data, in the order it was added.</summary>
    private readonly List<KeyValuePair<Guid, object>> _propertyData = [];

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
        };
        clone._propertyData.AddRange(_propertyData);
        return clone;
    }

    /// <summary>Adds or replaces custom property data.</summary>
    /// <param name="propertyDataId">The identifier of the property data, which must not be empty.</param>
    /// <param name="propertyData">The property data, which must not be null.</param>
    public void AddPropertyData(Guid propertyDataId, object propertyData)
    {
        if (propertyDataId == Guid.Empty)
        {
            throw new ArgumentException("GUID cannot be empty.", nameof(propertyDataId));
        }

        ArgumentNullException.ThrowIfNull(propertyData);
        var index = IndexOfPropertyData(propertyDataId);
        object previous = null;
        if (index < 0)
        {
            _propertyData.Add(new(propertyDataId, propertyData));
        }
        else
        {
            previous = _propertyData[index].Value;
            _propertyData[index] = new(propertyDataId, propertyData);
        }

        OnPropertyDataChanged(new(propertyDataId, propertyData, previous));
    }

    /// <summary>Removes custom property data.</summary>
    /// <param name="propertyDataId">The identifier of the property data to remove.</param>
    public void RemovePropertyData(Guid propertyDataId)
    {
        var index = IndexOfPropertyData(propertyDataId);
        if (index < 0)
        {
            throw new ArgumentException("The GUID is not part of the property data.", nameof(propertyDataId));
        }

        var previous = _propertyData[index].Value;
        _propertyData.RemoveAt(index);
        OnPropertyDataChanged(new(propertyDataId, null, previous));
    }

    /// <summary>Reports whether custom property data exists for an identifier.</summary>
    /// <param name="propertyDataId">The identifier to find.</param>
    /// <returns>Whether the property data exists.</returns>
    public bool ContainsPropertyData(Guid propertyDataId) => IndexOfPropertyData(propertyDataId) >= 0;

    /// <summary>Gets the custom property data for an identifier.</summary>
    /// <param name="propertyDataId">The identifier of the property data.</param>
    /// <returns>The property data.</returns>
    public object GetPropertyData(Guid propertyDataId)
    {
        var index = IndexOfPropertyData(propertyDataId);
        if (index < 0)
        {
            throw new ArgumentException("The GUID is not part of the property data.", nameof(propertyDataId));
        }

        return _propertyData[index].Value;
    }

    /// <summary>Gets the identifiers of the custom property data, in the order they were added.</summary>
    /// <returns>The identifiers.</returns>
    public Guid[] GetPropertyDataIds()
    {
        var ids = new Guid[_propertyData.Count];
        for (var index = 0; index < ids.Length; index++)
        {
            ids[index] = _propertyData[index].Key;
        }

        return ids;
    }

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

        return _color == other._color
            && _flags == other._flags
            && SameValue(_width, other._width)
            && SameValue(_height, other._height)
            && _isHighlighter == other._isHighlighter
            && _stylusTip == other._stylusTip
            && _stylusTipTransform == other._stylusTipTransform
            && HasEqualPropertyData(other);
    }

    /// <summary>Gets a hash code for the attributes. They are mutable, so every instance shares one code, which still agrees with <see cref="Equals(object)"/>.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => typeof(DrawingAttributes).GetHashCode();

    /// <summary>Raises the attribute change event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnAttributeChanged(PropertyDataChangedEventArgs e) => _attributeChanged?.Invoke(this, e);

    /// <summary>Raises the property change event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e) => _propertyChanged?.Invoke(this, e);

    /// <summary>Raises the property data change event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPropertyDataChanged(PropertyDataChangedEventArgs e) => _propertyDataChanged?.Invoke(this, e);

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

    /// <summary>Finds the position of custom property data by its identifier.</summary>
    /// <param name="propertyDataId">The identifier to find.</param>
    /// <returns>The position, or minus one when it is absent.</returns>
    private int IndexOfPropertyData(Guid propertyDataId)
    {
        for (var index = 0; index < _propertyData.Count; index++)
        {
            if (_propertyData[index].Key == propertyDataId)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Reports whether two attributes hold the same custom property data, regardless of its order.</summary>
    /// <param name="other">The attributes to compare with.</param>
    /// <returns>Whether the property data is equal.</returns>
    private bool HasEqualPropertyData(DrawingAttributes other)
    {
        if (_propertyData.Count != other._propertyData.Count)
        {
            return false;
        }

        foreach (var item in _propertyData)
        {
            var index = other.IndexOfPropertyData(item.Key);
            if (index < 0 || !object.Equals(other._propertyData[index].Value, item.Value))
            {
                return false;
            }
        }

        return true;
    }
}

#nullable restore annotations

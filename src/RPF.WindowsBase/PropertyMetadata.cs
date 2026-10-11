// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides property metadata behavior.</summary>
public class PropertyMetadata
{
    /// <inheritdoc/>
    public PropertyMetadata()
        : this(null, null)
    {
    }

    /// <inheritdoc/>
    /// <param name="defaultValue">The defaultValue value.</param>
    public PropertyMetadata(object? defaultValue)
        : this(defaultValue, null)
    {
    }

    /// <inheritdoc/>
    /// <param name="propertyChangedCallback">The propertyChangedCallback value.</param>
    public PropertyMetadata(PropertyChangedCallback? propertyChangedCallback)
        : this(null, propertyChangedCallback)
    {
    }

    /// <inheritdoc/>
    /// <param name="defaultValue">The defaultValue value.</param>
    /// <param name="propertyChangedCallback">The propertyChangedCallback value.</param>
    public PropertyMetadata(object? defaultValue, PropertyChangedCallback? propertyChangedCallback)
        : this(defaultValue, propertyChangedCallback, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The default value.</param>
    /// <param name="propertyChangedCallback">The change notification.</param>
    /// <param name="coerceValueCallback">The coercion callback.</param>
    public PropertyMetadata(object? defaultValue, PropertyChangedCallback? propertyChangedCallback, CoerceValueCallback? coerceValueCallback)
    {
        DefaultValue = defaultValue;
        PropertyChangedCallback = propertyChangedCallback;
        CoerceValueCallback = coerceValueCallback;
    }

    /// <summary>Gets the default value.</summary>
    public object? DefaultValue { get; }

    /// <summary>Gets or sets the property changed callback.</summary>
    public PropertyChangedCallback? PropertyChangedCallback { get; set; }

    /// <summary>Gets or sets the callback that constrains an effective value.</summary>
    public CoerceValueCallback? CoerceValueCallback { get; set; }
}

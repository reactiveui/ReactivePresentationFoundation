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
    {
        DefaultValue = defaultValue;
        PropertyChangedCallback = propertyChangedCallback;
    }

    /// <summary>Gets the default value.</summary>
    public object? DefaultValue { get; }

    /// <summary>Gets the property changed callback.</summary>
    public PropertyChangedCallback? PropertyChangedCallback { get; }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides core UI property metadata, including whether animation is permitted.</summary>
public class UIPropertyMetadata : PropertyMetadata
{
    /// <summary>Initializes a new instance of the <see cref="UIPropertyMetadata"/> class.</summary>
    public UIPropertyMetadata()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UIPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The explicit property default.</param>
#nullable disable annotations
    public UIPropertyMetadata(object defaultValue)
#nullable restore annotations
        : base(defaultValue)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UIPropertyMetadata"/> class.</summary>
    /// <param name="propertyChangedCallback">The effective-value callback.</param>
#nullable disable annotations
    public UIPropertyMetadata(PropertyChangedCallback propertyChangedCallback)
#nullable restore annotations
        : base(propertyChangedCallback)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UIPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The explicit property default.</param>
    /// <param name="propertyChangedCallback">The effective-value callback.</param>
#nullable disable annotations
    public UIPropertyMetadata(object defaultValue, PropertyChangedCallback propertyChangedCallback)
#nullable restore annotations
        : base(defaultValue, propertyChangedCallback)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UIPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The explicit property default.</param>
    /// <param name="propertyChangedCallback">The effective-value callback.</param>
    /// <param name="coerceValueCallback">The coercion callback.</param>
#nullable disable annotations
    public UIPropertyMetadata(object defaultValue, PropertyChangedCallback propertyChangedCallback, CoerceValueCallback coerceValueCallback)
#nullable restore annotations
        : base(defaultValue, propertyChangedCallback, coerceValueCallback)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UIPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The explicit property default.</param>
    /// <param name="propertyChangedCallback">The effective-value callback.</param>
    /// <param name="coerceValueCallback">The coercion callback.</param>
    /// <param name="isAnimationProhibited">Whether to reject animation application.</param>
#nullable disable annotations
    public UIPropertyMetadata(object defaultValue, PropertyChangedCallback propertyChangedCallback, CoerceValueCallback coerceValueCallback, bool isAnimationProhibited)
#nullable restore annotations
        : base(defaultValue, propertyChangedCallback, coerceValueCallback) => IsAnimationProhibited = isAnimationProhibited;

    /// <summary>Gets or sets whether the dependency property rejects animations.</summary>
    public bool IsAnimationProhibited
    {
        get;
        set
        {
            if (IsSealed)
            {
                throw new InvalidOperationException("The property metadata is already sealed.");
            }

            field = value;
        }
    }
}

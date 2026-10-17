// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Declares the target type for a property containing a style.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class StyleTypedPropertyAttribute : Attribute
{
    /// <summary>Stores the name of the style property.</summary>
    private string _property;

    /// <summary>Stores the target type of the property style.</summary>
    private Type _styleTargetType;

    /// <summary>Gets or sets the name of the style property.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical metadata without compiler-generated accessor attributes.")]
    public string Property
    {
        get => _property;
        set => _property = value;
    }

    /// <summary>Gets or sets the target type of the property style.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical metadata without compiler-generated accessor attributes.")]
    public Type StyleTargetType
    {
        get => _styleTargetType;
        set => _styleTargetType = value;
    }
}

#nullable restore annotations

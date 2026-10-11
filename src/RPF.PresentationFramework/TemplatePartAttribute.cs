// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Declares a named element expected by a control template.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class TemplatePartAttribute : Attribute
{
    /// <summary>Stores the expected template element name.</summary>
    private string _name;

    /// <summary>Stores the expected template element type.</summary>
    private Type _type;

    /// <summary>Gets or sets the expected template element name.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical metadata without compiler-generated accessor attributes.")]
    public string Name
    {
        get => _name;
        set => _name = value;
    }

    /// <summary>Gets or sets the expected template element type.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical metadata without compiler-generated accessor attributes.")]
    public Type Type
    {
        get => _type;
        set => _type = value;
    }
}

#nullable restore annotations

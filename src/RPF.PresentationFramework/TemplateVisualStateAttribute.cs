// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Declares a visual state expected by a control template.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class TemplateVisualStateAttribute : Attribute
{
    /// <summary>Stores the expected visual state name.</summary>
    private string _name;

    /// <summary>Stores the group containing the visual state.</summary>
    private string _groupName;

    /// <summary>Gets or sets the expected visual state name.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical metadata without compiler-generated accessor attributes.")]
    public string Name
    {
        get => _name;
        set => _name = value;
    }

    /// <summary>Gets or sets the group containing the visual state.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical metadata without compiler-generated accessor attributes.")]
    public string GroupName
    {
        get => _groupName;
        set => _groupName = value;
    }
}

#nullable restore annotations

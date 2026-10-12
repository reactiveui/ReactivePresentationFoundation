// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Assigns a dependency property through a style.</summary>
public sealed class Setter
{
    /// <summary>Initializes a new instance of the <see cref = "Setter"/> class.</summary>
    public Setter()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Setter"/> class.</summary>
    /// <param name = "property">The property value.</param>
    /// <param name = "value">The assigned property value.</param>
    public Setter(DependencyProperty property, object? value)
    {
        ArgumentNullException.ThrowIfNull(property);
        Property = property;
        Value = value;
    }

    /// <summary>Gets or sets the dependency property.</summary>
    public DependencyProperty? Property
    {
        get;
        set
        {
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets or sets the assigned value.</summary>
    public object? Value
    {
        get;
        set
        {
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets or sets the name of the template element to update.</summary>
    public string? TargetName
    {
        get;
        set
        {
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }
}

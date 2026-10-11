// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Identifies the property that provides a class's XAML name scope.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
#nullable disable annotations
public sealed class NameScopePropertyAttribute : Attribute
{
    /// <summary>Stores the name of the name scope property.</summary>
    private readonly string _name;

    /// <summary>Stores the type that declares the name scope property.</summary>
    private readonly Type _type;

    /// <summary>Initializes a new instance of the <see cref="NameScopePropertyAttribute"/> class.</summary>
    /// <param name="name">The name of the property that provides the name scope.</param>
    public NameScopePropertyAttribute(string name)
        : this(name, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="NameScopePropertyAttribute"/> class with a declaring type.</summary>
    /// <param name="name">The name of the property that provides the name scope.</param>
    /// <param name="type">The type that declares the property.</param>
    public NameScopePropertyAttribute(string name, Type type)
    {
        _name = name;
        _type = type;
    }

    /// <summary>Gets the name of the property that provides the name scope.</summary>
    public string Name => _name;

    /// <summary>Gets the type that declares the name scope property.</summary>
    public Type Type => _type;
}
#nullable restore annotations

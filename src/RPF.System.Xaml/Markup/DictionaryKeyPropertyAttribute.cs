// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Identifies the property that supplies an object's implicit dictionary key.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
#nullable disable annotations
public sealed class DictionaryKeyPropertyAttribute : Attribute
{
    /// <summary>The designated dictionary key property.</summary>
    private readonly string _name;

    /// <summary>Initializes a new instance of the <see cref="DictionaryKeyPropertyAttribute"/> class.</summary>
    /// <param name="name">The designated property name.</param>
    public DictionaryKeyPropertyAttribute(string name) => _name = name;

    /// <summary>Gets the designated property name.</summary>
    public string Name => _name;
}
#nullable restore annotations

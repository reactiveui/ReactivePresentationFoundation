// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Identifies another member on which the attributed member depends.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true)]
#nullable disable annotations
public sealed class DependsOnAttribute : Attribute
{
    /// <summary>The dependency member name.</summary>
    private readonly string _name;

    /// <summary>Initializes a new instance of the <see cref="DependsOnAttribute"/> class.</summary>
    /// <param name="name">The name of the member on which the attributed member depends.</param>
    public DependsOnAttribute(string name) => _name = name;

    /// <summary>Gets the name of the dependency member.</summary>
    public string Name => _name;

    /// <summary>Gets this attribute instance as its metadata identifier.</summary>
    public override object TypeId => this;
}
#nullable restore annotations

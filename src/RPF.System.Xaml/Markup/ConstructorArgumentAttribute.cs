// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Identifies the constructor parameter represented by a property during XAML serialization.</summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
#nullable disable annotations
public sealed class ConstructorArgumentAttribute : Attribute
{
    /// <summary>Retains the supplied constructor parameter name without normalization.</summary>
    private readonly string _argumentName;

    /// <summary>Initializes a new instance of the <see cref="ConstructorArgumentAttribute"/> class.</summary>
    /// <param name="argumentName">The name of the constructor parameter represented by the attributed property.</param>
    public ConstructorArgumentAttribute(string argumentName) => _argumentName = argumentName;

    /// <summary>Gets the supplied constructor parameter name.</summary>
    public string ArgumentName => _argumentName;
}
#nullable restore annotations

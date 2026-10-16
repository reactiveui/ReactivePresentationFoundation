// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Declares an assembly's root namespace for XAML namespace resolution.</summary>
[AttributeUsage(AttributeTargets.Assembly)]
#nullable disable annotations
public sealed class RootNamespaceAttribute : Attribute
{
    /// <summary>Stores the assembly's root namespace.</summary>
    private readonly string _namespace;

    /// <summary>Initializes a new instance of the <see cref="RootNamespaceAttribute"/> class.</summary>
    /// <param name="nameSpace">The assembly's root namespace.</param>
    public RootNamespaceAttribute(string nameSpace) => _namespace = nameSpace;

    /// <summary>Gets the assembly's root namespace.</summary>
    public string Namespace => _namespace;
}
#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Identifies the property that supplies the XML language value for a class.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
#nullable disable annotations
public sealed class XmlLangPropertyAttribute : Attribute
{
    /// <summary>The language property name.</summary>
    private readonly string _name;

    /// <summary>Initializes a new instance of the <see cref="XmlLangPropertyAttribute"/> class.</summary>
    /// <param name="name">The name of the language property.</param>
    public XmlLangPropertyAttribute(string name) => _name = name;

    /// <summary>Gets the name of the language property.</summary>
    public string Name => _name;
}
#nullable restore annotations

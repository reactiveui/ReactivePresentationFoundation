// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Identifies the handler for setting type converter values on a class.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
#nullable disable
public sealed class XamlSetTypeConverterAttribute : Attribute
{
    /// <summary>Retains the supplied handler name without normalization.</summary>
    private readonly string _xamlSetTypeConverterHandler;

    /// <summary>Initializes a new instance of the <see cref="XamlSetTypeConverterAttribute"/> class.</summary>
    /// <param name="xamlSetTypeConverterHandler">The name of the type converter handler.</param>
    public XamlSetTypeConverterAttribute(string xamlSetTypeConverterHandler) => _xamlSetTypeConverterHandler = xamlSetTypeConverterHandler;

    /// <summary>Gets the supplied type converter handler name.</summary>
    public string XamlSetTypeConverterHandler => _xamlSetTypeConverterHandler;
}
#nullable restore

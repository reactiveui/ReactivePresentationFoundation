// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Identifies the handler for setting markup extension values on a class.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
#nullable disable
public sealed class XamlSetMarkupExtensionAttribute : Attribute
{
    /// <summary>Retains the supplied handler name without normalization.</summary>
    private readonly string _xamlSetMarkupExtensionHandler;

    /// <summary>Initializes a new instance of the <see cref="XamlSetMarkupExtensionAttribute"/> class.</summary>
    /// <param name="xamlSetMarkupExtensionHandler">The name of the markup extension handler.</param>
    public XamlSetMarkupExtensionAttribute(string xamlSetMarkupExtensionHandler) => _xamlSetMarkupExtensionHandler = xamlSetMarkupExtensionHandler;

    /// <summary>Gets the supplied markup extension handler name.</summary>
    public string XamlSetMarkupExtensionHandler => _xamlSetMarkupExtensionHandler;
}
#nullable restore

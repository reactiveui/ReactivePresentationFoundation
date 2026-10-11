// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Specifies a preferred XML prefix for an XML namespace.</summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
#nullable disable annotations
public sealed class XmlnsPrefixAttribute : Attribute
{
    /// <summary>The XML namespace.</summary>
    private readonly string _xmlNamespace;

    /// <summary>The preferred XML prefix.</summary>
    private readonly string _prefix;

    /// <summary>Initializes a new instance of the <see cref="XmlnsPrefixAttribute"/> class.</summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <param name="prefix">The preferred XML prefix.</param>
    public XmlnsPrefixAttribute(string xmlNamespace, string prefix)
    {
        ArgumentNullException.ThrowIfNull(xmlNamespace);
        ArgumentNullException.ThrowIfNull(prefix);

        _xmlNamespace = xmlNamespace;
        _prefix = prefix;
    }

    /// <summary>Gets the preferred XML prefix.</summary>
    public string Prefix => _prefix;

    /// <summary>Gets the XML namespace.</summary>
    public string XmlNamespace => _xmlNamespace;
}
#nullable restore annotations

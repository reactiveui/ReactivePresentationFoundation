// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Associates an XML namespace with a CLR namespace.</summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
#nullable disable annotations
public sealed class XmlnsDefinitionAttribute : Attribute
{
    /// <summary>The XML namespace.</summary>
    private readonly string _xmlNamespace;

    /// <summary>The CLR namespace.</summary>
    private readonly string _clrNamespace;

    /// <summary>The optional target assembly name.</summary>
    private string _assemblyName;

    /// <summary>Initializes a new instance of the <see cref="XmlnsDefinitionAttribute"/> class.</summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <param name="clrNamespace">The CLR namespace.</param>
    public XmlnsDefinitionAttribute(string xmlNamespace, string clrNamespace)
    {
        ArgumentNullException.ThrowIfNull(xmlNamespace);
        ArgumentNullException.ThrowIfNull(clrNamespace);

        _xmlNamespace = xmlNamespace;
        _clrNamespace = clrNamespace;
    }

    /// <summary>Gets or sets the assembly containing the CLR namespace.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public string AssemblyName
    {
        get => _assemblyName;
        set => _assemblyName = value;
    }

    /// <summary>Gets the CLR namespace.</summary>
    public string ClrNamespace => _clrNamespace;

    /// <summary>Gets the XML namespace.</summary>
    public string XmlNamespace => _xmlNamespace;
}
#nullable restore annotations

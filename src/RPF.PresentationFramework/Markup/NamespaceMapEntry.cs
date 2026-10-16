// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Windows.Markup;

/// <summary>Associates an XML namespace with an assembly and a CLR namespace.</summary>
public class NamespaceMapEntry
{
    /// <summary>The first assigned XML namespace.</summary>
    private string _xmlNamespace;

    /// <summary>The first assigned assembly name.</summary>
    private string _assemblyName;

    /// <summary>The first assigned CLR namespace.</summary>
    private string _clrNamespace;

    /// <summary>Initializes a new instance of the <see cref="NamespaceMapEntry"/> class with unset names.</summary>
    public NamespaceMapEntry()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="NamespaceMapEntry"/> class with the specified names.</summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <param name="assemblyName">The assembly name.</param>
    /// <param name="clrNamespace">The CLR namespace.</param>
    public NamespaceMapEntry(string xmlNamespace, string assemblyName, string clrNamespace)
    {
        ArgumentNullException.ThrowIfNull(xmlNamespace);
        ArgumentNullException.ThrowIfNull(assemblyName);
        ArgumentNullException.ThrowIfNull(clrNamespace);
        _xmlNamespace = xmlNamespace;
        _assemblyName = assemblyName;
        _clrNamespace = clrNamespace;
    }

    /// <summary>Gets or sets the XML namespace. Only its first assignment is retained.</summary>
    public string XmlNamespace
    {
        get => _xmlNamespace;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _xmlNamespace ??= value;
        }
    }

    /// <summary>Gets or sets the assembly name. Only its first assignment is retained.</summary>
    public string AssemblyName
    {
        get => _assemblyName;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _assemblyName ??= value;
        }
    }

    /// <summary>Gets or sets the CLR namespace. Only its first assignment is retained.</summary>
    public string ClrNamespace
    {
        get => _clrNamespace;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _clrNamespace ??= value;
        }
    }
}

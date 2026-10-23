// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
using System.Diagnostics.CodeAnalysis;
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Maps XML namespace and local names to CLR types.</summary>
public partial class XamlTypeMapper
{
    /// <summary>The caller-owned assembly search list.</summary>
    private readonly string[] _assemblyNames;

    /// <summary>The caller-owned explicit namespace mappings.</summary>
    private readonly NamespaceMapEntry[] _namespaceMaps;

    /// <summary>Legacy lookup results, including misses.</summary>
    private readonly Dictionary<string, Type> _types = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Legacy namespace bindings, including empty results.</summary>
    private readonly Dictionary<string, NamespaceMapEntry[]> _bindings = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Processing instruction mappings.</summary>
    private readonly Dictionary<string, NamespaceMapEntry> _instructions = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Case insensitive assembly path registrations.</summary>
    private readonly Dictionary<string, string> _paths = [with(comparer: StringComparer.OrdinalIgnoreCase)];

    /// <summary>The current parser schema context.</summary>
    private XamlSchemaContext _schemaContext;

    /// <summary>Whether dependency retry has already loaded registered references.</summary>
    private bool _referencesLoaded;

    /// <summary>Initializes a new instance of the <see cref="XamlTypeMapper"/> class.</summary>
    /// <param name="assemblyNames">The assemblies used for namespace resolution.</param>
    public XamlTypeMapper(string[] assemblyNames)
        : this(assemblyNames, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlTypeMapper"/> class.</summary>
    /// <param name="assemblyNames">The assemblies used for namespace resolution.</param>
    /// <param name="namespaceMaps">The explicit namespace bindings.</param>
    public XamlTypeMapper(string[] assemblyNames, NamespaceMapEntry[] namespaceMaps)
    {
        ArgumentNullException.ThrowIfNull(assemblyNames);
        _assemblyNames = assemblyNames;
        _namespaceMaps = namespaceMaps;
    }

    /// <summary>Gets a fresh mapper with the presentation framework assembly defaults.</summary>
    public static XamlTypeMapper DefaultMapper => new(["WindowsBase", "PresentationCore", "PresentationFramework"], []);

    /// <summary>Gets the current mapper-aware parser schema context.</summary>
    internal XamlSchemaContext SchemaContext => _schemaContext ??= new MapperSchemaContext(this);

    /// <summary>Resolves a local name within an XML namespace.</summary>
    /// <param name="xmlNamespace">The XML namespace URI.</param>
    /// <param name="localName">The local type name.</param>
    /// <returns>The resolved type, or null when no mapping supplies it.</returns>
    [SuppressMessage("Performance", "PSH1115", Justification = "WPF caches misses but must not insert an entry when type resolution throws.")]
    public Type GetType(string xmlNamespace, string localName)
    {
        ArgumentNullException.ThrowIfNull(xmlNamespace);
        ArgumentNullException.ThrowIfNull(localName);
        string key = $"{xmlNamespace}:{localName}";
        if (!_types.TryGetValue(key, out Type type))
        {
            type = ResolveLegacyType(xmlNamespace, localName);
            _types[key] = type;
        }

        return type;
    }

    /// <summary>Registers a mapping processing instruction.</summary>
    /// <param name="xmlNamespace">The XML namespace URI.</param>
    /// <param name="clrNamespace">The CLR namespace.</param>
    /// <param name="assemblyName">The assembly identity.</param>
    public void AddMappingProcessingInstruction(string xmlNamespace, string clrNamespace, string assemblyName)
    {
        ArgumentNullException.ThrowIfNull(xmlNamespace);
        ArgumentNullException.ThrowIfNull(clrNamespace);
        ArgumentNullException.ThrowIfNull(assemblyName);
        _instructions[xmlNamespace] = new(xmlNamespace, assemblyName, clrNamespace);
    }

    /// <summary>Registers a path for loading an assembly.</summary>
    /// <param name="assemblyName">The assembly name.</param>
    /// <param name="assemblyPath">The assembly file path.</param>
    public void SetAssemblyPath(string assemblyName, string assemblyPath)
    {
        ArgumentNullException.ThrowIfNull(assemblyName);
        ArgumentNullException.ThrowIfNull(assemblyPath);
        if (assemblyPath.Length == 0)
        {
            throw new XamlParseException("The assembly path cannot be empty.");
        }

        if (assemblyName.Length == 0)
        {
            throw new XamlParseException("The assembly name cannot be empty.");
        }

        lock (_paths)
        {
            _paths[assemblyName] = assemblyPath;
        }

        if (!ResetAssembly(assemblyName))
        {
            return;
        }

        _schemaContext = null;
    }

    /// <summary>Creates and binds a fresh schema context for a parser mapper transition.</summary>
    /// <returns>The new mapper-aware schema context.</returns>
    internal XamlSchemaContext CreateSchemaContext() => _schemaContext = new MapperSchemaContext(this);

    /// <summary>Clears per-parse mappings and legacy lookup results.</summary>
    internal void Initialize()
    {
        _types.Clear();
        _bindings.Clear();
        _instructions.Clear();
        lock (_paths)
        {
            _paths.Clear();
        }

        _referencesLoaded = false;
    }

    /// <summary>Allows a derived mapper to admit an internal type.</summary>
    /// <param name="type">The internal type being resolved.</param>
    /// <returns>False unless a derived mapper permits the type.</returns>
    protected virtual bool AllowInternalType(Type type) => false;
}

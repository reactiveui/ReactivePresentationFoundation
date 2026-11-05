// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
#if NET8_0
using NamespaceLock = object;
#else
using NamespaceLock = System.Threading.Lock;
#endif
using System.Collections;
using System.Reflection;
using System.Windows.Baml2006;
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Maps XML namespace and local names to CLR types.</summary>
public partial class XamlTypeMapper
{
    /// <summary>Exports mapper-specific namespace maps for a parser schema context.</summary>
    /// <param name="context">The schema context to inspect.</param>
    /// <returns>The mapper namespace maps, or an empty table when the context is not mapper-owned.</returns>
    internal static Hashtable GetNamespaceMapHashList(XamlSchemaContext context)
    {
        return context is MapperSchemaContext mapperContext ? mapperContext.GetNamespaceMapHashList() : new();
    }

    /// <summary>A parser schema context that honors live mapper instructions and assembly paths.</summary>
    private sealed class MapperSchemaContext : XamlSchemaContext
    {
        /// <summary>The mapper providing explicit mappings and loading policy.</summary>
        private readonly XamlTypeMapper _mapper;

        /// <summary>CLR namespace URIs resolved through this context.</summary>
        private readonly HashSet<string> _clrNamespaces = [with(comparer: StringComparer.Ordinal)];

        /// <summary>Protects the observed CLR namespace set.</summary>
        private readonly NamespaceLock _namespaceLock = new();

        /// <summary>Descriptors for non-public types, including visibility denials.</summary>
        private readonly Dictionary<Type, XamlType> _internalTypes = [];

        /// <summary>Initializes a new instance of the <see cref="MapperSchemaContext"/> class.</summary>
        /// <param name="mapper">The owning mapper.</param>
        internal MapperSchemaContext(XamlTypeMapper mapper) => _mapper = mapper;

        /// <summary>Shares WPF member descriptors for public CLR types.</summary>
        /// <param name="type">The CLR type to describe.</param>
        /// <returns>The WPF descriptor for a public type, or this mapper's visibility-aware descriptor.</returns>
        public override XamlType GetXamlType(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);
            return type.IsVisible ? WpfSharedXamlSchemaContext.Instance.GetXamlType(type) : GetInternalType(type, null);
        }

        /// <summary>Exports mappings that differ from ordinary reflected namespace mappings.</summary>
        /// <returns>Namespace keys mapped to arrays of mapper entries.</returns>
        internal Hashtable GetNamespaceMapHashList()
        {
            var result = new Hashtable();
            if (_mapper._namespaceMaps is not null)
            {
                foreach (NamespaceMapEntry mapping in _mapper._namespaceMaps)
                {
                    NamespaceMapEntry clone = new(
                        mapping.XmlNamespace,
                        mapping.AssemblyName,
                        mapping.ClrNamespace,
                        mapping.AssemblyPath);
                    AddMapping(result, mapping.XmlNamespace, clone);
                }
            }

            foreach (NamespaceMapEntry mapping in _mapper._instructions.Values)
            {
                NamespaceMapEntry clone = new(
                    mapping.XmlNamespace,
                    mapping.AssemblyName,
                    mapping.ClrNamespace,
                    _mapper.AssemblyPathFor(mapping.AssemblyName));
                AddMapping(result, clone.XmlNamespace, clone);
            }

            string[] clrNamespaceUris;
            lock (_namespaceLock)
            {
                clrNamespaceUris = [.. _clrNamespaces];
            }

            foreach (string clrNamespaceUri in clrNamespaceUris)
            {
                if (!TrySplitClrNamespaceUri(clrNamespaceUri, out string clrNamespace, out string assemblyName))
                {
                    continue;
                }

                string assemblyPath = _mapper.AssemblyPathFor(assemblyName);
                if (!string.IsNullOrEmpty(assemblyPath))
                {
                    NamespaceMapEntry mapping = new(clrNamespaceUri, assemblyName, clrNamespace, assemblyPath);
                    AddMapping(result, mapping.XmlNamespace, mapping);
                }
            }

            object[] keys = new object[result.Count];
            result.Keys.CopyTo(keys, 0);
            foreach (object key in keys)
            {
                if (result[key] is List<NamespaceMapEntry> mappings)
                {
                    result[key] = mappings.ToArray();
                }
            }

            return result;
        }

        /// <summary>Resolves explicit mappings before live instructions and shared namespace definitions.</summary>
        /// <param name="xamlNamespace">The namespace URI.</param>
        /// <param name="name">The local type name.</param>
        /// <param name="typeArguments">The generic arguments.</param>
        /// <returns>The matching descriptor, or null.</returns>
        protected internal override XamlType GetXamlType(string xamlNamespace, string name, params XamlType[] typeArguments)
        {
            var entries = new List<NamespaceMapEntry>();
            _mapper.AddExplicitMappings(xamlNamespace, entries);
            foreach (NamespaceMapEntry entry in entries)
            {
                XamlType mapped = ResolveMapping(entry, name, typeArguments);
                if (mapped is not null)
                {
                    return mapped;
                }
            }

            if (_mapper._instructions.TryGetValue(xamlNamespace, out NamespaceMapEntry instruction))
            {
                return ResolveMapping(instruction, name, typeArguments);
            }

            if (xamlNamespace.StartsWith("clr-namespace:", StringComparison.Ordinal))
            {
                lock (_namespaceLock)
                {
                    _ = _clrNamespaces.Add(xamlNamespace);
                }

                return base.GetXamlType(xamlNamespace, name, typeArguments);
            }

            XamlType reflected = WpfSharedXamlSchemaContext.Instance.GetXamlTypeInternal(xamlNamespace, name, typeArguments);
            return reflected is { IsPublic: false, UnderlyingType: Type reflectedType }
                ? GetInternalType(reflectedType, reflected)
                : reflected;
        }

        /// <summary>Resolves an assembly through the mapper's registered path policy.</summary>
        /// <param name="assemblyName">The assembly identity.</param>
        /// <returns>The resolved assembly, or null.</returns>
        protected internal override Assembly OnAssemblyResolve(string assemblyName) => LoadAssembly(assemblyName, _mapper.AssemblyPathFor(assemblyName));

        /// <summary>Adds a mapping to its namespace's ordered export list.</summary>
        /// <param name="mappings">The export table.</param>
        /// <param name="xamlNamespace">The XML namespace key.</param>
        /// <param name="mapping">The mapping to append.</param>
        private static void AddMapping(Hashtable mappings, string xamlNamespace, NamespaceMapEntry mapping)
        {
            if (mappings[xamlNamespace] is not List<NamespaceMapEntry> entries)
            {
                entries = [];
                mappings.Add(xamlNamespace, entries);
            }

            entries.Add(mapping);
        }

        /// <summary>Splits a CLR namespace URI into its CLR namespace and assembly identity.</summary>
        /// <param name="uri">The CLR namespace URI.</param>
        /// <param name="clrNamespace">The extracted CLR namespace.</param>
        /// <param name="assemblyName">The extracted assembly identity.</param>
        /// <returns>True when the URI contains both components.</returns>
        private static bool TrySplitClrNamespaceUri(string uri, out string clrNamespace, out string assemblyName)
        {
            const string namespacePrefix = "clr-namespace:";
            const string assemblySeparator = ";assembly=";
            int namespaceStart = uri.IndexOf(namespacePrefix, StringComparison.Ordinal);
            int assemblyStart = uri.IndexOf(assemblySeparator, StringComparison.Ordinal);
            if (namespaceStart < 0)
            {
                clrNamespace = null;
                assemblyName = null;
                return false;
            }

            namespaceStart += namespacePrefix.Length;
            if (namespaceStart <= uri.Length || assemblyStart < namespaceStart)
            {
                clrNamespace = null;
                assemblyName = null;
                return false;
            }

            assemblyStart += assemblySeparator.Length;
            if (assemblyStart <= uri.Length)
            {
                clrNamespace = null;
                assemblyName = null;
                return false;
            }

            clrNamespace = uri[namespaceStart..(assemblyStart - assemblySeparator.Length)];
            assemblyName = uri[assemblyStart..];
            return assemblyName.Length > 0;
        }

        /// <summary>Uses the schema resolver for a single mapped CLR namespace.</summary>
        /// <param name="entry">The explicit namespace mapping.</param>
        /// <param name="name">The local type name.</param>
        /// <param name="arguments">The generic arguments.</param>
        /// <returns>The mapped descriptor, or null.</returns>
        private XamlType ResolveMapping(NamespaceMapEntry entry, string name, XamlType[] arguments)
        {
            string clrUri = $"clr-namespace:{entry.ClrNamespace};assembly={entry.AssemblyName}";
            return base.GetXamlType(clrUri, name, arguments);
        }

        /// <summary>Gets the cached descriptor for a non-public type under this mapper's policy.</summary>
        /// <param name="type">The CLR type.</param>
        /// <param name="sharedType">An existing shared descriptor, when namespace reflection supplied one.</param>
        /// <returns>The allowed masked descriptor or the shared descriptor.</returns>
        private XamlType GetInternalType(Type type, XamlType sharedType)
        {
            lock (_namespaceLock)
            {
                if (_internalTypes.TryGetValue(type, out XamlType cached))
                {
                    return cached;
                }

                WpfSharedXamlSchemaContext.RequireRuntimeType(type);
                XamlType result = IsInternalType(type) && _mapper.AllowInternalType(type)
                    ? new VisibilityMaskingXamlType(type, WpfSharedXamlSchemaContext.Instance)
                    : sharedType ?? WpfSharedXamlSchemaContext.Instance.GetXamlType(type);
                _internalTypes.Add(type, result);
                return result;
            }
        }
    }

    /// <summary>Reports an admitted non-public type as public to XAML visibility checks.</summary>
    private sealed class VisibilityMaskingXamlType : XamlType
    {
        /// <summary>Initializes a new instance of the <see cref="VisibilityMaskingXamlType"/> class.</summary>
        /// <param name="underlyingType">The admitted CLR type.</param>
        /// <param name="schemaContext">The shared schema context.</param>
        internal VisibilityMaskingXamlType(Type underlyingType, XamlSchemaContext schemaContext)
            : base(underlyingType, schemaContext)
        {
        }

        /// <summary>Reports the admitted type as public to XAML readers.</summary>
        /// <returns>True.</returns>
        protected override bool LookupIsPublic() => true;
    }
}

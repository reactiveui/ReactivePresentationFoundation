// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
using System.Reflection;
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Maps XML namespace and local names to CLR types.</summary>
public partial class XamlTypeMapper
{
    /// <summary>A parser schema context that honors live mapper instructions and assembly paths.</summary>
    private sealed class MapperSchemaContext : XamlSchemaContext
    {
        /// <summary>The mapper providing explicit mappings and loading policy.</summary>
        private readonly XamlTypeMapper _mapper;

        /// <summary>Initializes a new instance of the <see cref="MapperSchemaContext"/> class.</summary>
        /// <param name="mapper">The owning mapper.</param>
        internal MapperSchemaContext(XamlTypeMapper mapper) => _mapper = mapper;

        /// <summary>Resolves explicit mappings before live instructions and shared namespace definitions.</summary>
        /// <param name="xamlNamespace">The namespace URI.</param>
        /// <param name="name">The local type name.</param>
        /// <param name="typeArguments">The generic arguments.</param>
        /// <returns>The matching descriptor, or null.</returns>
        protected override XamlType GetXamlType(string xamlNamespace, string name, params XamlType[] typeArguments)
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

            return _mapper._instructions.TryGetValue(xamlNamespace, out NamespaceMapEntry instruction)
                ? ResolveMapping(instruction, name, typeArguments)
                : base.GetXamlType(xamlNamespace, name, typeArguments);
        }

        /// <summary>Resolves an assembly through the mapper's registered path policy.</summary>
        /// <param name="assemblyName">The assembly identity.</param>
        /// <returns>The resolved assembly, or null.</returns>
        protected override Assembly OnAssemblyResolve(string assemblyName) => LoadAssembly(assemblyName, _mapper.AssemblyPathFor(assemblyName));

        /// <summary>Uses the schema resolver for a single mapped CLR namespace.</summary>
        /// <param name="entry">The explicit namespace mapping.</param>
        /// <param name="name">The local type name.</param>
        /// <param name="arguments">The generic arguments.</param>
        /// <returns>The mapped descriptor, or null.</returns>
        private XamlType ResolveMapping(NamespaceMapEntry entry, string name, XamlType[] arguments)
        {
            string clrUri = $"clr-namespace:{entry.ClrNamespace};assembly={entry.AssemblyName}";
            XamlType result = base.GetXamlType(clrUri, name, arguments);
            if (result?.UnderlyingType is Type type)
            {
                _ = _mapper.ValidateVisibility(type);
            }

            return result;
        }
    }
}

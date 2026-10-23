// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
using System.Reflection;

namespace System.Windows.Markup;

/// <summary>Maps XML namespace and local names to CLR types.</summary>
public partial class XamlTypeMapper
{
    /// <summary>Builds and retains the legacy namespace binding array.</summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <returns>The ordered namespace mappings.</returns>
    internal NamespaceMapEntry[] GetNamespaceMapEntries(string xmlNamespace)
    {
        if (_bindings.TryGetValue(xmlNamespace, out NamespaceMapEntry[] cached))
        {
            return cached;
        }

        var entries = new List<NamespaceMapEntry>();
        AddExplicitMappings(xmlNamespace, entries);
        AddImplicitMappings(xmlNamespace, entries);
        NamespaceMapEntry[] result = entries.ToArray();
        _bindings.Add(xmlNamespace, result);
        return result;
    }

    /// <summary>Gets a path using a case insensitive full registration key.</summary>
    /// <param name="assemblyName">The assembly name.</param>
    /// <returns>The registered path, or null.</returns>
    internal string AssemblyPathFor(string assemblyName)
    {
        lock (_paths)
        {
            return assemblyName is not null && _paths.TryGetValue(assemblyName, out string path) ? path : null;
        }
    }

    /// <summary>Resolves known types across every mapping before performing reflection.</summary>
    /// <param name="xmlNamespace">The namespace URI.</param>
    /// <param name="localName">The type name.</param>
    /// <returns>The matching visible type, or null.</returns>
    private Type ResolveLegacyType(string xmlNamespace, string localName)
    {
        NamespaceMapEntry[] entries = GetNamespaceMapEntries(xmlNamespace);
        Type type = FindMappedType(entries, localName, true) ?? FindMappedType(entries, localName, false);
        return ValidateVisibility(type);
    }

    /// <summary>Checks whether a resolved type may be exposed.</summary>
    /// <param name="type">The resolved type.</param>
    /// <returns>The admitted type.</returns>
    private Type ValidateVisibility(Type type)
    {
        if (type?.IsVisible == false && !(IsInternalType(type) && AllowInternalType(type)))
        {
            throw new XamlParseException($"Type '{type.Name}' must be public.");
        }

        return type;
    }

    /// <summary>Finds the first matching type in an ordered binding list.</summary>
    /// <param name="entries">The mappings.</param>
    /// <param name="localName">The type name.</param>
    /// <param name="knownOnly">Whether to search the source known-type table.</param>
    /// <returns>The first matching type.</returns>
    private Type FindMappedType(NamespaceMapEntry[] entries, string localName, bool knownOnly)
    {
        foreach (NamespaceMapEntry entry in entries)
        {
            Type type = knownOnly ? FindKnownType(entry, localName) : ReflectType(entry, localName);
            if (type is not null)
            {
                return type;
            }
        }

        return null;
    }

    /// <summary>Appends the matching caller-owned explicit map entries.</summary>
    /// <param name="xmlNamespace">The requested XML namespace.</param>
    /// <param name="entries">The result list.</param>
    private void AddExplicitMappings(string xmlNamespace, List<NamespaceMapEntry> entries)
    {
        if (_namespaceMaps is null)
        {
            return;
        }

        foreach (NamespaceMapEntry entry in _namespaceMaps)
        {
            if (entry.XmlNamespace == xmlNamespace)
            {
                entries.Add(entry);
            }
        }
    }

    /// <summary>Appends processing instruction or reflected assembly namespace mappings.</summary>
    /// <param name="xmlNamespace">The requested XML namespace.</param>
    /// <param name="entries">The result list.</param>
    private void AddImplicitMappings(string xmlNamespace, List<NamespaceMapEntry> entries)
    {
        if (_instructions.TryGetValue(xmlNamespace, out NamespaceMapEntry instruction))
        {
            AddInstruction(instruction, entries);
            return;
        }

        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            foreach (XmlnsDefinitionAttribute definition in assembly.GetCustomAttributes<XmlnsDefinitionAttribute>())
            {
                if (definition.XmlNamespace == xmlNamespace)
                {
                    AddInstruction(new(xmlNamespace, assembly.FullName, definition.ClrNamespace), entries);
                }
            }
        }
    }

    /// <summary>Expands a processing instruction over the caller's assembly search list.</summary>
    /// <param name="instruction">The processing instruction.</param>
    /// <param name="entries">The ordered result list.</param>
    private void AddInstruction(NamespaceMapEntry instruction, List<NamespaceMapEntry> entries)
    {
        if (string.IsNullOrEmpty(instruction.ClrNamespace))
        {
            return;
        }

        if (!string.IsNullOrEmpty(instruction.AssemblyName))
        {
            entries.Add(new(instruction.XmlNamespace, instruction.AssemblyName, instruction.ClrNamespace, AssemblyPathFor(instruction.AssemblyName)));
        }

        foreach (string assemblyName in _assemblyNames)
        {
            int slash = assemblyName.LastIndexOf('\\');
            if (instruction.AssemblyName.Length == 0 || (slash > 0 && assemblyName[(slash + 1)..] == instruction.AssemblyName))
            {
                entries.Add(new(instruction.XmlNamespace, assemblyName, instruction.ClrNamespace, AssemblyPathFor(instruction.AssemblyName)));
            }
        }
    }

    /// <summary>Reflects a mapped type, retrying once after loading registered references.</summary>
    /// <param name="entry">The mapping entry.</param>
    /// <param name="localName">The type name.</param>
    /// <returns>The matching type, or null.</returns>
    private Type ReflectType(NamespaceMapEntry entry, string localName)
    {
        Assembly assembly = entry.GetAssembly();
        if (assembly is null)
        {
            return null;
        }

        string fullName = $"{entry.ClrNamespace}.{localName}";
        try
        {
            return assembly.GetType(fullName);
        }
        catch (Exception exception) when (!IsCritical(exception))
        {
            return RetryType(assembly, fullName);
        }
    }

    /// <summary>Loads dependency references once before retrying a failed type load.</summary>
    /// <param name="assembly">The owning assembly.</param>
    /// <param name="fullName">The CLR type name.</param>
    /// <returns>The resolved type, or null.</returns>
    private Type RetryType(Assembly assembly, string fullName)
    {
        if (_referencesLoaded)
        {
            return null;
        }

        _referencesLoaded = true;
        lock (_paths)
        {
            foreach (KeyValuePair<string, string> path in _paths)
            {
                _ = LoadAssembly(path.Key, path.Value);
            }
        }

        try
        {
            return assembly.GetType(fullName);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}

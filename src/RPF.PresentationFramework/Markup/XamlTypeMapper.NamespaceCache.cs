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
    /// <summary>Synchronizes access to the process-wide implicit namespace caches.</summary>
    private static readonly object _implicitNamespaceMappingsLock = new();

    /// <summary>Implicit namespace mappings cached by XML namespace URI.</summary>
    private static readonly Dictionary<string, NamespaceMapEntry[]> _implicitNamespaceMappings = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Compatible XML namespace mappings keyed by their old namespace URI.</summary>
    private static readonly Dictionary<string, string> _xmlnsCompatibilityMappings = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Gets the process-wide implicit mappings for an XML namespace.</summary>
    /// <param name="xmlNamespace">The XML namespace URI.</param>
    /// <returns>The cached mappings, or an empty array when no assembly declares the namespace.</returns>
    private static NamespaceMapEntry[] GetImplicitNamespaceMappings(string xmlNamespace)
    {
        lock (_implicitNamespaceMappingsLock)
        {
            if (_implicitNamespaceMappings.TryGetValue(xmlNamespace, out NamespaceMapEntry[] cached))
            {
                return cached;
            }

            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            var entries = new List<NamespaceMapEntry>();
            AddXmlnsDefinitionMappings(assemblies, xmlNamespace, entries);

            NamespaceMapEntry[] result = entries.ToArray();
            _implicitNamespaceMappings.Add(xmlNamespace, result);
            ProcessXmlnsCompatibleWithAttributes(assemblies);
            return result;
        }
    }

    /// <summary>Adds mappings declared by the supplied assemblies for one XML namespace.</summary>
    /// <param name="assemblies">The assembly snapshot to inspect.</param>
    /// <param name="xmlNamespace">The requested XML namespace URI.</param>
    /// <param name="entries">The ordered mappings being built.</param>
    private static void AddXmlnsDefinitionMappings(Assembly[] assemblies, string xmlNamespace, List<NamespaceMapEntry> entries)
    {
        foreach (Assembly assembly in assemblies)
        {
            foreach (XmlnsDefinitionAttribute definition in assembly.GetCustomAttributes<XmlnsDefinitionAttribute>())
            {
                if (string.IsNullOrEmpty(definition.XmlNamespace) || string.IsNullOrEmpty(definition.ClrNamespace))
                {
                    throw new ArgumentException("The XmlnsDefinitionAttribute must specify non-empty XML and CLR namespaces.");
                }

                if (string.Equals(xmlNamespace, definition.XmlNamespace, StringComparison.Ordinal))
                {
                    entries.Add(new(xmlNamespace, assembly.FullName, definition.ClrNamespace));
                }
            }
        }
    }

    /// <summary>Processes compatibility declarations from the same assembly snapshot as the mappings.</summary>
    /// <param name="assemblies">The assembly snapshot to inspect.</param>
    private static void ProcessXmlnsCompatibleWithAttributes(Assembly[] assemblies)
    {
        foreach (Assembly assembly in assemblies)
        {
            foreach (XmlnsCompatibleWithAttribute compatibility in assembly.GetCustomAttributes<XmlnsCompatibleWithAttribute>())
            {
                AddXmlnsCompatibilityMapping(compatibility);
            }
        }
    }

    /// <summary>Adds one compatibility declaration, rejecting empty or conflicting mappings.</summary>
    /// <param name="compatibility">The compatibility declaration.</param>
    private static void AddXmlnsCompatibilityMapping(XmlnsCompatibleWithAttribute compatibility)
    {
        string oldNamespace = compatibility.OldNamespace;
        string newNamespace = compatibility.NewNamespace;
        if (string.IsNullOrEmpty(oldNamespace) || string.IsNullOrEmpty(newNamespace))
        {
            throw new ArgumentException("The XmlnsCompatibleWithAttribute must specify non-empty old and new namespaces.");
        }

        if (_xmlnsCompatibilityMappings.TryGetValue(oldNamespace, out string existingNamespace) && existingNamespace != newNamespace)
        {
            throw new InvalidOperationException($"XML namespace '{oldNamespace}' is already compatible with '{existingNamespace}'.");
        }

        _xmlnsCompatibilityMappings[oldNamespace] = newNamespace;
    }
}
